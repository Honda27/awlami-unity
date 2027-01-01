// PATH: Assets/_Project/Scripts/Net/ReconnectManager.cs
// بيتحقق منه: اللاعب اللي الشبكة قطعت عنه بيرجع بنفس المكان ونفس الصحة ونفس الرصيد خلال ٩٠ ثانية، وبعدها بيشال.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

/// <summary>حالة بتتحفظ عن اللاعب عشان ترجع زي ما هي.</summary>
public struct ReconnectSnapshot
{
    public Vector3 Position;
    public Quaternion Rotation;
    public int Health;
    public int ArmorPlates;
    public int TeamId;
    public int Balance;      // للعرض بس — الرصيد الحقيقي على ناكاما
}

/// <summary>أي مكوّن على اللاعب عايز يسترجع حالته بعد الرجوع يطبّق الواجهة دي.</summary>
public interface IReconnectRestore
{
    void RestoreState(ReconnectSnapshot snap);
}

/// <summary>
/// مدير إعادة الاتصال — سيرفر بس. بياخد صورة من حالة كل لاعب كل ثانية،
/// ولما الاتصال يقطع بيسيبها ٩٠ ثانية، ولو رجع بنفس التوكن بيرجّعله حالته.
/// سطور التحقق: RECONNECT_READY · RECONNECT_OK · RECONNECT_NEW · RECONNECT_EXPIRED · RECONNECT_REJECTED
/// </summary>
public class ReconnectManager : NetworkBehaviour
{
    /// <summary>مهلة الرجوع بالثواني. بعدها اللاعب بيتشال من الماتش.</summary>
    public const float GraceSeconds = 90f;

    public static ReconnectManager Instance { get; private set; }

    private class Session
    {
        public string Token;
        public ReconnectSnapshot Snap;
        public double ExpiresAt;
        public bool Alive;          // اللاعب لسه متصل
        public int ConnId;
    }

    private readonly Dictionary<string, Session> _sessions = new Dictionary<string, Session>();
    private readonly Dictionary<int, ReconnectSnapshot> _live = new Dictionary<int, ReconnectSnapshot>();
    private float _nextScan;

    private void Awake() { Instance = this; }

    public override void OnStartServer()
    {
        Debug.Log($"RECONNECT_READY grace={GraceSeconds:F0}s");
    }

    public override void OnStopServer()
    {
        _sessions.Clear();
        _live.Clear();
    }

    [ServerCallback]
    private void Update()
    {
        if (Time.time < _nextScan) return;
        _nextScan = Time.time + 1f;

        SnapshotLivePlayers();
        DetectDrops();
        ExpireSessions();
    }

    // ── ١) صورة دورية من كل لاعب متصل ────────────────────────────────
    private void SnapshotLivePlayers()
    {
        foreach (var kv in NetworkServer.connections)
        {
            var conn = kv.Value;
            if (conn == null || conn.identity == null) continue;
            _live[conn.connectionId] = Capture(conn.identity.gameObject);
        }
    }

    private ReconnectSnapshot Capture(GameObject player)
    {
        var snap = new ReconnectSnapshot
        {
            Position = player.transform.position,
            Rotation = player.transform.rotation,
            Health = 100,
            ArmorPlates = 0,
            TeamId = -1,
            Balance = 0
        };

        var psm = player.GetComponentInChildren<PlayerStateMachine>();
        if (psm != null) { snap.Health = psm.CurrentHP; }

        var armor = player.GetComponentInChildren<ArmorSystem>();
        if (armor != null) { snap.ArmorPlates = armor.Plates; }

        return snap;
    }

    // ── ٢) كشف الاتصالات اللي قطعت ──────────────────────────────────
    private void DetectDrops()
    {
        foreach (var kv in _sessions)
        {
            var s = kv.Value;
            if (!s.Alive) continue;

            bool stillHere = NetworkServer.connections.ContainsKey(s.ConnId);
            if (stillHere) continue;

            s.Alive = false;
            s.ExpiresAt = NetworkTime.time + GraceSeconds;
            if (_live.TryGetValue(s.ConnId, out var last)) s.Snap = last;
            Debug.Log($"RECONNECT_DROPPED token={s.Token} grace={GraceSeconds:F0}s");
        }
    }

    // ── ٣) شيل اللي عدّت مهلته ──────────────────────────────────────
    private void ExpireSessions()
    {
        List<string> dead = null;
        foreach (var kv in _sessions)
        {
            if (kv.Value.Alive) continue;
            if (NetworkTime.time < kv.Value.ExpiresAt) continue;
            (dead ??= new List<string>()).Add(kv.Key);
        }
        if (dead == null) return;

        foreach (var token in dead)
        {
            _sessions.Remove(token);
            Debug.Log($"RECONNECT_EXPIRED token={token}");
        }
    }

    // ── ٤) اللاعب رجع ───────────────────────────────────────────────
    /// <summary>بتتنادى من ReconnectClient على السيرفر لما اللاعب الجديد يدخل.</summary>
    [Server]
    public void ServerHello(string token, NetworkConnectionToClient conn, GameObject player)
    {
        if (string.IsNullOrEmpty(token)) { Debug.Log("RECONNECT_REJECTED reason=no_token"); return; }
        if (player == null) { Debug.Log("RECONNECT_REJECTED reason=no_player"); return; }

        if (_sessions.TryGetValue(token, out var s) && !s.Alive && NetworkTime.time < s.ExpiresAt)
        {
            s.Alive = true;
            s.ConnId = conn.connectionId;

            player.transform.position = s.Snap.Position;
            player.transform.rotation = s.Snap.Rotation;

            foreach (var mb in player.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IReconnectRestore r) r.RestoreState(s.Snap);

            Debug.Log($"RECONNECT_OK token={token} netId={player.GetComponent<NetworkIdentity>()?.netId} " +
                      $"pos={s.Snap.Position.x:F1},{s.Snap.Position.z:F1} hp={s.Snap.Health} armor={s.Snap.ArmorPlates}");
            return;
        }

        if (_sessions.TryGetValue(token, out var old) && !old.Alive)
        {
            Debug.Log($"RECONNECT_REJECTED reason=expired token={token}");
            _sessions.Remove(token);
        }

        _sessions[token] = new Session
        {
            Token = token,
            ConnId = conn.connectionId,
            Alive = true,
            Snap = Capture(player),
            ExpiresAt = double.MaxValue
        };
        Debug.Log($"RECONNECT_NEW token={token} netId={player.GetComponent<NetworkIdentity>()?.netId}");
    }
}

// PATH: Assets/_Project/Scripts/Feel/PingSystem.cs  (v2 — إصلاح)
//
// التغييرات عن النسخة اللي في الريبو:
//   ١. العيب الأمني: كان [ClientRpc] من غير فلترة → العدو بيشوف بينجك.
//      بقى [TargetRpc] لكل عضو في فريقك بس. السيرفر هو اللي بيقرر مين يوصله.
//   ٢. الأنواع: ٤ → ٧، وكلهم بنفس أسماء عجلة المرجع.
//   ٣. البينج العادي بقى بيتحوّل تلقائيًا حسب اللي بتشاور عليه (ContextFor).
//   ٤. الماركر بقى على كل اللاعبين اللي في الفريق، ومفيش نسخة بتتبعت لغيرهم.
//
// سطور التحقق: PING_SENT · PING_SHOWN · PING_REJECT · PING_CONTEXT

using System.Collections.Generic;
using Mirror;
using UnityEngine;
using Awlamy.BattleRoyale.Teams;

public class PingSystem : NetworkBehaviour
{
    // عجلة المرجع السبعة — بنفس الترتيب
    public enum PingKind
    {
        Enemy = 0,          // Enemy Here
        Loot = 1,           // Looting Here
        Attacking = 2,      // Attacking Here
        Going = 3,          // Going Here
        Defending = 4,      // Defending Here
        Watching = 5,       // Watching Here
        SomeoneHere = 6     // Someone's Been Here
    }

    [Header("الإعدادات")]
    [SerializeField] private float _cooldown = 1.5f;
    [SerializeField] private float _maxDistance = 150f;
    [SerializeField] private float _markerSeconds = 6f;
    [SerializeField] private float _markerSize = 0.6f;

    [Tooltip("أقصى مسافة لراي البينج العادي (اللي بيتحوّل حسب الهدف)")]
    [SerializeField] private float _rayDistance = 40f;

    private double _lastPingAt = -99;
    private static readonly List<GameObject> _markers = new List<GameObject>();

    public bool CanPing => NetworkTime.time - _lastPingAt >= _cooldown;
    public float CooldownLeft => Mathf.Max(0f, _cooldown - (float)(NetworkTime.time - _lastPingAt));

    // ── البينج العادي: بيتحوّل حسب اللي قدامك ─────────────────────────────
    private PingKind ContextFor(Vector3 point)
    {
        if (Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out var hit, 4f))
        {
            string n = hit.collider.name.ToLowerInvariant();
            if (n.Contains("deathbox") || n.Contains("loot")) return PingKind.SomeoneHere;
            if (n.Contains("beacon") || n.Contains("respawn")) return PingKind.Going;
            if (n.Contains("door") || n.Contains("gate")) return PingKind.Watching;
        }
        return PingKind.Going;
    }

    // ── الواجهة ───────────────────────────────────────────────────────────
    public void Ping(Vector3 worldPoint, PingKind kind) => Ping(worldPoint, (int)kind);

    /// <summary>البينج العادي — النوع بيتحدد من اللي بتشاور عليه.</summary>
    public void PingContextual(Vector3 worldPoint)
    {
        var kind = ContextFor(worldPoint);
        Debug.Log($"PING_CONTEXT kind={kind} pos={worldPoint.x:F1},{worldPoint.z:F1}");
        Ping(worldPoint, kind);
    }

    public void Ping(Vector3 worldPoint, int kind)
    {
        if (!isLocalPlayer) return;
        if (!CanPing) { Debug.Log($"PING_REJECT reason=cooldown left={CooldownLeft:F2}"); return; }

        float d = Vector3.Distance(transform.position, worldPoint);
        if (d > _maxDistance)
        {
            Debug.Log($"PING_REJECT reason=range dist={d:F1} max={_maxDistance}");
            return;
        }

        _lastPingAt = NetworkTime.time;
        CmdPing(worldPoint, kind);
    }

    // ── السيرفر ───────────────────────────────────────────────────────────
    [Command]
    private void CmdPing(Vector3 point, int kind)
    {
        if (Vector3.Distance(transform.position, point) > _maxDistance * 1.2f)
        {
            Debug.Log($"PING_REJECT reason=server_range netId={netId}");
            return;
        }

        string myTeam = TeamOf(connectionToClient);
        int sent = 0;

        // لو مفيش فريق: البينج بيرجع لصاحبه بس. مش لكل اللاعبين.
        if (string.IsNullOrEmpty(myTeam))
        {
            TargetShowPing(connectionToClient, point, kind);
            sent = 1;
        }
        else
        {
            foreach (var conn in NetworkServer.connections.Values)
            {
                if (conn == null || conn.identity == null) continue;
                if (TeamOf(conn) != myTeam) continue;
                TargetShowPing(conn, point, kind);
                sent++;
            }
        }

        Debug.Log($"PING_SENT netId={netId} kind={(PingKind)kind} team={myTeam ?? "solo"} recipients={sent} pos={point.x:F1},{point.z:F1}");
    }

    private static string TeamOf(NetworkConnectionToClient conn)
    {
        if (conn == null || conn.identity == null) return null;
        var member = conn.identity.GetComponent<MirrorTeamMember>();
        return member != null ? member.TeamId : null;
    }

    // ── العميل ────────────────────────────────────────────────────────────
    [TargetRpc]
    private void TargetShowPing(NetworkConnectionToClient target, Vector3 point, int kind)
    {
        Debug.Log($"PING_SHOWN kind={(PingKind)kind} pos={point.x:F1},{point.z:F1}");
        SpawnMarker(point, (PingKind)kind);
    }

    private void SpawnMarker(Vector3 point, PingKind kind)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = $"PingMarker_{kind}";
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.position = point + Vector3.up * 1.6f;
        go.transform.localScale = Vector3.one * _markerSize;

        var mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = ColorFor(kind);
        go.GetComponent<MeshRenderer>().material = mat;

        var m = go.AddComponent<PingMarker>();
        m.Init(_markerSeconds, _markerSize);
        _markers.Add(go);
        if (_markers.Count > 24)
        {
            var old = _markers[0];
            _markers.RemoveAt(0);
            if (old != null) Destroy(old);
        }
    }

    /// <summary>ألوان السبعة. العدو أحمر دايمًا — هو الوحيد اللي بيتقفل عليه.</summary>
    public static Color ColorFor(PingKind kind)
    {
        switch (kind)
        {
            case PingKind.Enemy: return new Color(1f, 0.20f, 0.20f, 0.95f);
            case PingKind.Loot: return new Color(0.30f, 1f, 0.40f, 0.90f);
            case PingKind.Attacking: return new Color(1f, 0.45f, 0.10f, 0.90f);
            case PingKind.Going: return new Color(0.30f, 0.75f, 1f, 0.90f);
            case PingKind.Defending: return new Color(0.45f, 0.55f, 1f, 0.90f);
            case PingKind.Watching: return new Color(1f, 0.90f, 0.25f, 0.90f);
            case PingKind.SomeoneHere: return new Color(0.75f, 0.45f, 1f, 0.90f);
            default: return new Color(1f, 1f, 1f, 0.90f);
        }
    }

    /// <summary>اسم النوع بالعربي — للعجلة.</summary>
    public static string LabelFor(PingKind kind)
    {
        switch (kind)
        {
            case PingKind.Enemy: return "عدو هنا";
            case PingKind.Loot: return "لوت هنا";
            case PingKind.Attacking: return "بنهجم هنا";
            case PingKind.Going: return "رايح هنا";
            case PingKind.Defending: return "بندافع هنا";
            case PingKind.Watching: return "مراقبين";
            case PingKind.SomeoneHere: return "حد كان هنا";
            default: return kind.ToString();
        }
    }
}

public class PingMarker : MonoBehaviour
{
    private float _life = 6f;
    private float _size = 0.6f;
    private float _born;
    private Material _mat;
    private Color _base;

    public void Init(float seconds, float size)
    {
        _life = seconds;
        _size = size;
        _born = Time.time;
        _mat = GetComponent<MeshRenderer>()?.material;
        if (_mat != null) _base = _mat.color;
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

        float t = (Time.time - _born) / Mathf.Max(0.01f, _life);
        if (t >= 1f) { Destroy(gameObject); return; }

        if (_mat != null)
        {
            var c = _base;
            c.a = Mathf.Lerp(_base.a, 0f, t * t);
            _mat.color = c;
        }

        float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.06f;
        transform.localScale = Vector3.one * _size * pulse;
    }
}

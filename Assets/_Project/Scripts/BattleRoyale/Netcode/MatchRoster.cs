// MatchRoster.cs — الموجة ٠: طبقة السلطة اللي بتوصّل TryStartMatch و AssignTeam.
//
// ليه الملف ده موجود: في ١ يناير ٢٠٢٧ بوابة التوصيل (u_wiring) طلعت
// TryStartMatch و AssignTeam بصفر مستدعي — يعني الماتش ما بيبدأش ومفيش فريق
// بيتوزّع. الملف ده بيضيف المستدعي، ومش بيعدّل أي ملف موجود ومش بيحذف حاجة.
//
// السطور اللي بتتحقق في اللوج:
//   ROSTER_TICK players=n assigned=n
//   ROSTER_ASSIGN conn=<id> team=<name>
//   ROSTER_START map=<scene> players=<n>
//   ROSTER_FAIL reason=<...>
//
// كل اللي تحت جوه #if !UNITY_EDITOR مش محتاج: الملف ده مالوش أي استخدام
// لـUnityEditor — وده مقصود، لأنه ملف وقت تشغيل وبيتبني على أندرويد.

using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Awlamy.BattleRoyale.Netcode
{
    /// <summary>
    /// بيراقب اتصالات السيرفر، بيوزّع فريق لكل لاعب جديد، وبيبدأ الماتش لما
    /// العدد يوصل للحد. كل الشغل على السيرفر، والعدد بيتزامن للكلاينتات.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchRoster : NetworkBehaviour
    {
        [Header("التوقيت")]
        [Tooltip("كل كام ثانية يفحص الاتصالات. ثانية واحدة كفاية ومش بتعمل حمل.")]
        [SerializeField] float _tickSeconds = 1f;

        [Header("البداية")]
        [Tooltip("العدد اللي لما يوصله يبدأ الماتش. ١ = سولو/هوست.")]
        [SerializeField] int _startAtPlayers = 1;

        [Tooltip("اسم مشهد الخريطة اللي بيتمرر لـTryStartMatch.")]
        [SerializeField] string _mapScene = "Arena_01";

        [Tooltip("أقصى وقت انتظار قبل ما يبدأ بالعدد اللي عنده. صفر = استنى للأبد.")]
        [SerializeField] float _maxWaitSeconds = 0f;

        [SyncVar(hook = nameof(OnPlayerCountChanged))]
        int _serverPlayerCount;

        /// <summary>عدد اللاعبين على السيرفر — متزامن، فبيبان صح على الكلاينت كمان.</summary>
        public int ServerPlayerCount => _serverPlayerCount;

        /// <summary>عدد اللي اتوزّعتلهم فرق.</summary>
        public int AssignedCount => _assigned.Count;

        readonly HashSet<int> _assigned = new HashSet<int>();
        float _nextTick;
        float _startedAt;

        void Awake()
        {
            _startedAt = Time.time;
        }

        void Update()
        {
            // كل الشغل على السيرفر. على الكلاينت مفيش أي حاجة تتعمل.
            if (!NetworkServer.active) return;
            if (Time.time < _nextTick) return;
            _nextTick = Time.time + Mathf.Max(0.25f, _tickSeconds);
            Tick();
        }

        void Tick()
        {
            var manager = MirrorMatchManager.Instance;
            if (manager == null)
            {
                Debug.Log("ROSTER_FAIL reason=no_match_manager");
                return;
            }

            var connections = NetworkServer.connections;
            _serverPlayerCount = connections.Count;

            // ١) وزّع فريق لكل اتصال جديد
            foreach (var kv in connections)
            {
                int connectionId = kv.Key;
                if (_assigned.Contains(connectionId)) continue;

                var conn = kv.Value;
                if (conn == null) continue;

                string team = manager.AssignTeam(conn);
                if (team == null)
                {
                    Debug.Log("ROSTER_FAIL reason=assign_refused conn=" + connectionId);
                    continue;
                }
                _assigned.Add(connectionId);
                Debug.Log("ROSTER_ASSIGN conn=" + connectionId + " team=" + team);
            }

            // ١.٥) الفريق اللي اتحسب قبل ما اللاعب يتعمل — بيتكتب دلوقتي
            manager.ServerReapplyTeams();

            // ٢) نضّف اللي مشي (المدير مش بينضّف لوحده — ده اللي بيسرّب الـdictionary)
            if (_assigned.Count > 0)
            {
                var gone = new List<int>();
                foreach (int id in _assigned)
                    if (!connections.ContainsKey(id)) gone.Add(id);
                foreach (int id in gone) _assigned.Remove(id);
            }

            Debug.Log("ROSTER_TICK players=" + _serverPlayerCount + " assigned=" + _assigned.Count);

            // ٣) ابدأ الماتش
            if (manager.MatchStarted) return;

            bool enough = _serverPlayerCount >= Mathf.Max(1, _startAtPlayers);
            bool timedOut = _maxWaitSeconds > 0f && (Time.time - _startedAt) >= _maxWaitSeconds;
            if (!enough && !timedOut) return;
            if (_serverPlayerCount == 0) return;

            if (manager.TryStartMatch(_mapScene))
                Debug.Log("ROSTER_START map=" + _mapScene + " players=" + _serverPlayerCount);
            else
                Debug.Log("ROSTER_FAIL reason=start_refused map=" + _mapScene);
        }

        void OnPlayerCountChanged(int oldValue, int newValue)
        {
            // هوك الـSyncVar — بيتنادى على الكلاينت لما العدد يتغيّر.
            if (isClient && !isServer)
                Debug.Log("ROSTER_COUNT players=" + newValue);
        }
    }
}

// MissionHooks.cs — بيغذّي المهام من أحداث اللعبة الموجودة. مابيلمسش أي ملف.
// ملف جديد. بيتحط على نفس GameObject اللي عليه MissionService.
//
// بيسمع:
//   PlayerHealth.OnAnyDeath → قتل (+1 للقاتل) وماتش (+1 للاعب المحلي)
//   PlayerHealth.OnAnyDamage → ضرر (+الرقم)
// وبيحسب المسافة من حركة اللاعب المحلي.
//
// الغنيمة والراس: مالهمش أحداث في الريبو — بيتنادوا من برّه:
//   MissionHooks.ReportLoot() · MissionHooks.ReportHeadshot() · MissionHooks.ReportWin()
//
// سطور التحقق: MISSION_HOOK *

using UnityEngine;
using Awlamy.BattleRoyale.Missions;

namespace Awlamy.Feel
{
    public sealed class MissionHooks : MonoBehaviour
    {
        [Header("المسافة")]
        [SerializeField] float _minDistanceStep = 1f;   // بيجمّع المسافة ويرسلها كل متر

        Vector3 _lastPos;
        bool _hasLast;
        float _accumulated;

        void Awake()
        {
            PlayerHealth.OnAnyDeath += OnDeath;
            PlayerHealth.OnAnyDamage += OnDamage;
            Debug.Log("MISSION_HOOK ready");
        }

        void OnDestroy()
        {
            PlayerHealth.OnAnyDeath -= OnDeath;
            PlayerHealth.OnAnyDamage -= OnDamage;
        }

        static bool IsLocal(string id)
        {
            var p = Mirror.NetworkClient.localPlayer;
            return p != null && !string.IsNullOrEmpty(id) && p.name == id;
        }

        void OnDeath(string victimId, string killerId)
        {
            var svc = MissionService.Instance;
            if (svc == null) return;
            if (IsLocal(killerId))
            {
                svc.Report(MissionService.Metric.Kills, 1);
                Debug.Log("MISSION_HOOK event=kill");
            }
            else if (IsLocal(victimId))
            {
                svc.Report(MissionService.Metric.Matches, 1);
                Debug.Log("MISSION_HOOK event=match_end");
            }
        }

        void OnDamage(string victimId, string attackerId, float amount, bool isZone)
        {
            var svc = MissionService.Instance;
            if (svc == null || isZone) return;
            if (!IsLocal(attackerId)) return;
            svc.Report(MissionService.Metric.Damage, Mathf.RoundToInt(amount));
            Debug.Log($"MISSION_HOOK event=damage amount={Mathf.RoundToInt(amount)}");
        }

        void Update()
        {
            var p = Mirror.NetworkClient.localPlayer;
            if (p == null) { _hasLast = false; return; }

            var pos = p.transform.position;
            if (!_hasLast) { _lastPos = pos; _hasLast = true; return; }

            _accumulated += Vector3.Distance(_lastPos, pos);
            _lastPos = pos;

            if (_accumulated >= _minDistanceStep)
            {
                int meters = Mathf.FloorToInt(_accumulated);
                _accumulated -= meters;
                MissionService.Instance?.Report(MissionService.Metric.DistanceMeters, meters);
            }
        }

        public static void ReportLoot()
        {
            MissionService.Instance?.Report(MissionService.Metric.LootPicked, 1);
            Debug.Log("MISSION_HOOK event=loot");
        }

        public static void ReportHeadshot()
        {
            MissionService.Instance?.Report(MissionService.Metric.Headshots, 1);
            Debug.Log("MISSION_HOOK event=headshot");
        }

        public static void ReportWin()
        {
            MissionService.Instance?.Report(MissionService.Metric.Wins, 1);
            Debug.Log("MISSION_HOOK event=win");
        }

        public static void ReportSurvival(int seconds)
        {
            MissionService.Instance?.Report(MissionService.Metric.SurvivalSeconds, seconds);
            Debug.Log($"MISSION_HOOK event=survival seconds={seconds}");
        }
    }
}

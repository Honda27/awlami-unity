// MissionHooks.cs — تغذية المهام من أحداث اللاعب المحلي. النسخة ٢.
// التغيير: بيسمع LocalPlayerWatcher بدل أحداث PlayerHealth (سيرفر بس)،
// والمسافة بقت من الواتشر بدل حساب محلي مكرر.
//
// ضرر · ماتش · مسافة تلقائي. والقتل/الغنيمة/الراس/الفوز بيتنادوا من برّه.
// سطور التحقق: MISSION_HOOK *

using UnityEngine;
using Awlamy.BattleRoyale.Missions;

namespace Awlamy.Feel
{
    public sealed class MissionHooks : MonoBehaviour
    {
        LocalPlayerWatcher _watcher;

        void Start()
        {
            _watcher = LocalPlayerWatcher.Instance;
            if (_watcher == null) { Debug.LogWarning("MISSION_HOOK no_watcher"); return; }
            _watcher.Damaged += OnDamaged;
            _watcher.Died += OnDied;
            _watcher.DistanceStep += OnDistance;
            Debug.Log("MISSION_HOOK ready");
        }

        void OnDestroy()
        {
            if (_watcher == null) return;
            _watcher.Damaged -= OnDamaged;
            _watcher.Died -= OnDied;
            _watcher.DistanceStep -= OnDistance;
        }

        void OnDamaged(float amount, float before, float after)
        {
            MissionService.Instance?.Report(MissionService.Metric.Damage, Mathf.RoundToInt(amount));
            Debug.Log($"MISSION_HOOK event=damage amount={Mathf.RoundToInt(amount)}");
        }

        void OnDied()
        {
            MissionService.Instance?.Report(MissionService.Metric.Matches, 1);
            Debug.Log("MISSION_HOOK event=match_end");
        }

        void OnDistance(int meters)
        {
            MissionService.Instance?.Report(MissionService.Metric.DistanceMeters, meters);
        }

        public static void ReportKill()
        {
            MissionService.Instance?.Report(MissionService.Metric.Kills, 1);
            Debug.Log("MISSION_HOOK event=kill");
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

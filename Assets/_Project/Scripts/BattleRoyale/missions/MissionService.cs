// MissionService.cs — المهام اليومية والأسبوعية.
// ملف جديد. مابيلمسش أي ملف موجود ومابيعتمدش على أي نظام تاني.
//
// ٥ مهام يومية + ٧ أسبوعية. التقدّم بيتسجل من الأحداث، والمكافأة بتتستلم تلقائي.
// إعادة الضبط: اليومي كل يوم جديد (بتوقيت الجهاز)، والأسبوعي كل يوم اثنين.
//
// الحفظ: {persistentDataPath}/missions.json
//
// سطور التحقق: MISSION_READY · MISSION_PROGRESS · MISSION_DONE · MISSION_RESET

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Awlamy.BattleRoyale.Missions
{
    public sealed class MissionService : MonoBehaviour
    {
        public enum Metric
        {
            Kills, Damage, Headshots, Matches, Wins, SurvivalSeconds, LootPicked, DistanceMeters
        }

        public enum Period { Daily, Weekly }

        [Serializable]
        public sealed class Mission
        {
            public string id;
            public string title;
            public int metric;          // (int)Metric
            public int target;
            public int progress;
            public int rewardXp;
            public int rewardCoins;
            public int period;          // (int)Period
            public bool claimed;
        }

        [Serializable]
        sealed class SaveFile
        {
            public string dailyKey = "";
            public string weeklyKey = "";
            public List<Mission> missions = new List<Mission>();
        }

        public static MissionService Instance { get; private set; }

        public event Action<Mission> OnProgress;
        public event Action<Mission> OnCompleted;

        SaveFile _save = new SaveFile();
        string _path;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _path = Path.Combine(Application.persistentDataPath, "missions.json");
            Load();
            CheckResets(force: true);
            Debug.Log($"MISSION_READY daily={CountPeriod(Period.Daily)} weekly={CountPeriod(Period.Weekly)} path={_path}");
        }

        // ---------- التوليد ----------

        void Generate(Period period)
        {
            _save.missions.RemoveAll(m => m.period == (int)period);
            if (period == Period.Daily)
            {
                Add(period, "d_kills", "اقتل ٥ لاعبين", Metric.Kills, 5, 120, 50);
                Add(period, "d_damage", "اعمل ٦٠٠ ضرر", Metric.Damage, 600, 100, 40);
                Add(period, "d_matches", "العب ٣ ماتشات", Metric.Matches, 3, 150, 60);
                Add(period, "d_loot", "التقط ٨ حاجات", Metric.LootPicked, 8, 90, 30);
                Add(period, "d_survive", "اعِش ١٥ دقيقة", Metric.SurvivalSeconds, 900, 110, 40);
            }
            else
            {
                Add(period, "w_kills", "اقتل ٣٠ لاعب", Metric.Kills, 30, 600, 250);
                Add(period, "w_wins", "افوز ٣ مرات", Metric.Wins, 3, 800, 400);
                Add(period, "w_damage", "اعمل ٥٬٠٠٠ ضرر", Metric.Damage, 5000, 500, 200);
                Add(period, "w_matches", "العب ٢٠ ماتش", Metric.Matches, 20, 550, 220);
                Add(period, "w_heads", "١٠ إصابات في الراس", Metric.Headshots, 10, 450, 180);
                Add(period, "w_distance", "امشي ٥٬٠٠٠ متر", Metric.DistanceMeters, 5000, 400, 160);
                Add(period, "w_loot", "التقط ٦٠ حاجة", Metric.LootPicked, 60, 420, 170);
            }
        }

        void Add(Period period, string id, string title, Metric metric, int target, int xp, int coins)
        {
            _save.missions.Add(new Mission
            {
                id = id,
                title = title,
                metric = (int)metric,
                target = target,
                progress = 0,
                rewardXp = xp,
                rewardCoins = coins,
                period = (int)period,
                claimed = false
            });
        }

        // ---------- إعادة الضبط ----------

        void CheckResets(bool force)
        {
            // وقت السيرفر مش وقت الجهاز — اللاعب يقدر يغيّر ساعة تليفونه
            if (!ServerClock.IsSynced) { Debug.Log("MISSION_CLOCK_WAIT"); return; }
            var now = ServerClock.UtcNow;
            string dailyKey = ServerClock.DailyKey(now);
            string weeklyKey = ServerClock.WeeklyKey(now);

            bool changed = false;
            if (force || _save.dailyKey != dailyKey)
            {
                Generate(Period.Daily);
                Debug.Log($"MISSION_RESET period=daily key={dailyKey} count=5");
                _save.dailyKey = dailyKey;
                changed = true;
            }
            if (force || _save.weeklyKey != weeklyKey)
            {
                Generate(Period.Weekly);
                Debug.Log($"MISSION_RESET period=weekly key={weeklyKey} count=7");
                _save.weeklyKey = weeklyKey;
                changed = true;
            }
            if (changed) Save();
        }

        static int ISOWeek(DateTime d)
        {
            var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
            return cal.GetWeekOfYear(d, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        }

        // ---------- الحفظ ----------

        void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var loaded = JsonUtility.FromJson<SaveFile>(File.ReadAllText(_path));
                if (loaded != null) _save = loaded;
            }
            catch (Exception e) { Debug.LogWarning($"MISSION_LOAD_FAIL {e.Message}"); }
        }

        void Save()
        {
            try { File.WriteAllText(_path, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"MISSION_SAVE_FAIL {e.Message}"); }
        }

        // ---------- التقدّم ----------

        /// <summary>بتتنادى من الأحداث. amount بالوحدات الطبيعية (ثانية للمدة، متر للمسافة).</summary>
        public void Report(Metric metric, int amount)
        {
            if (amount <= 0) return;
            CheckResets(force: false);

            bool changed = false;
            foreach (var m in _save.missions)
            {
                if (m.metric != (int)metric || m.claimed) continue;
                if (m.progress >= m.target) continue;

                m.progress = Mathf.Min(m.target, m.progress + amount);
                changed = true;
                Debug.Log($"MISSION_PROGRESS id={m.id} metric={metric} progress={m.progress}/{m.target}");

                if (m.progress >= m.target)
                {
                    m.claimed = true;
                    Grant(m);
                    Debug.Log($"MISSION_DONE id={m.id} xp={m.rewardXp} coins={m.rewardCoins} via=auto");
                    OnCompleted?.Invoke(m);
                }
                OnProgress?.Invoke(m);
            }
            if (changed) Save();
        }

        void Grant(Mission m)
        {
            var prog = Progression.ProgressionService.Instance;
            if (prog == null) return;
            if (m.rewardXp > 0) prog.AddXp(m.rewardXp, "mission:" + m.id);
            if (m.rewardCoins > 0) prog.AddCoins(m.rewardCoins, "mission:" + m.id);
        }

        // ---------- القراءة ----------

        int CountPeriod(Period p)
        {
            int n = 0;
            foreach (var m in _save.missions) if (m.period == (int)p) n++;
            return n;
        }

        public List<Mission> List(Period p)
        {
            var list = new List<Mission>();
            foreach (var m in _save.missions) if (m.period == (int)p) list.Add(m);
            return list;
        }

        public int CompletedCount(Period p)
        {
            int n = 0;
            foreach (var m in _save.missions) if (m.period == (int)p && m.progress >= m.target) n++;
            return n;
        }

        public string Summary()
        {
            var s = $"daily={CompletedCount(Period.Daily)}/{CountPeriod(Period.Daily)} weekly={CompletedCount(Period.Weekly)}/{CountPeriod(Period.Weekly)}";
            Debug.Log($"MISSION_STATE {s}");
            return s;
        }
    }
}

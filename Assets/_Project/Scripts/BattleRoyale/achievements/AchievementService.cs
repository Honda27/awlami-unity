// AchievementService.cs — ١٢ إنجاز، عدّادات دائمة، وفتح تلقائي بمكافأة.
// ملف جديد. مابيلمسش أي ملف موجود، وبيسمع لأحداث موجودة بنفسه.
//
// الحفظ: {persistentDataPath}/achievements.json
//
// الإنجازات:
//   1  أول دم         قتلة ١
//   2  قاتل           قتلات ١٠
//   3  سفّاح          قتلات ١٠٠
//   4  أول فوز        فوز ١
//   5  بطل            فوز ١٠
//   6  قنّاص          إصابات راس ٢٥
//   7  محارب قديم     ماتشات ٥٠
//   8  عدّاء          ١٠٬٠٠٠ متر
//   9  مدمّر          ١٠٬٠٠٠ ضرر
//  10  جامع          ١٠٠ غنيمة
//  11  مستوى ١٠      مستوى ١٠
//  12  مستوى ٢٥      مستوى ٢٥
//
// سطور التحقق: ACH_READY · ACH_PROGRESS · ACH_UNLOCKED

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Awlamy.Feel;

namespace Awlamy.BattleRoyale.Achievements
{
    public sealed class AchievementService : MonoBehaviour
    {
        [Serializable]
        public sealed class Ach
        {
            public string id;
            public string title;
            public string counter;     // اسم العدّاد اللي بيتقاس
            public int target;
            public int rewardXp;
            public bool unlocked;
        }

        [Serializable]
        sealed class SaveFile
        {
            public Dictionary<string, int> counters = new Dictionary<string, int>();
            public List<Ach> list = new List<Ach>();
        }

        public static AchievementService Instance { get; private set; }

        public event Action<Ach> OnUnlocked;

        SaveFile _save = new SaveFile();
        string _path;
        Vector3 _lastPos;
        bool _hasLast;
        float _distanceBuffer;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _path = Path.Combine(Application.persistentDataPath, "achievements.json");
            Load();
            if (_save.list.Count == 0) Build();
            Debug.Log($"ACH_READY total={_save.list.Count} unlocked={UnlockedCount()}");
        }

        void OnEnable()
        {
            var w = LocalPlayerWatcher.Instance;
            if (w == null) { Debug.LogWarning("ACH no_watcher"); return; }
            w.Damaged += OnDamaged;
            w.Died += OnDied;
            w.DistanceStep += OnDistance;
        }

        void OnDisable()
        {
            var w = LocalPlayerWatcher.Instance;
            if (w == null) return;
            w.Damaged -= OnDamaged;
            w.Died -= OnDied;
            w.DistanceStep -= OnDistance;
        }

        void Build()
        {
            _save.list.Clear();
            Add("first_blood", "أول دم", "kills", 1, 50);
            Add("killer_10", "قاتل", "kills", 10, 150);
            Add("killer_100", "سفّاح", "kills", 100, 600);
            Add("winner_1", "أول فوز", "wins", 1, 200);
            Add("winner_10", "بطل", "wins", 10, 800);
            Add("marksman_25", "قنّاص", "headshots", 25, 300);
            Add("veteran_50", "محارب قديم", "matches", 50, 400);
            Add("marathon_10k", "عدّاء", "meters", 10000, 350);
            Add("damage_10k", "مدمّر", "damage", 10000, 450);
            Add("looter_100", "جامع", "loot", 100, 300);
            Add("level_10", "مستوى ١٠", "level", 10, 250);
            Add("level_25", "مستوى ٢٥", "level", 25, 700);
        }

        void Add(string id, string title, string counter, int target, int xp)
        {
            _save.list.Add(new Ach { id = id, title = title, counter = counter, target = target, rewardXp = xp, unlocked = false });
        }

        void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var loaded = JsonUtility.FromJson<SaveFile>(File.ReadAllText(_path));
                if (loaded != null) _save = loaded;
            }
            catch (Exception e) { Debug.LogWarning($"ACH_LOAD_FAIL {e.Message}"); }
        }

        void Save()
        {
            try { File.WriteAllText(_path, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"ACH_SAVE_FAIL {e.Message}"); }
        }

        // ---------- العدّادات ----------

        public void Bump(string counter, int amount)
        {
            if (amount <= 0) return;
            _save.counters.TryGetValue(counter, out var current);
            current += amount;
            _save.counters[counter] = current;

            foreach (var a in _save.list)
            {
                if (a.unlocked || a.counter != counter) continue;
                int value = counter == "level"
                    ? (Progression.ProgressionService.Instance?.Level ?? 1)
                    : current;
                if (value >= a.target)
                {
                    a.unlocked = true;
                    var prog = Progression.ProgressionService.Instance;
                    if (prog != null && a.rewardXp > 0) prog.AddXp(a.rewardXp, "ach:" + a.id);
                    Debug.Log($"ACH_UNLOCKED id={a.id} title={a.title} value={value}/{a.target} xp={a.rewardXp}");
                    OnUnlocked?.Invoke(a);
                    Hud.NotificationToast.Show(Hud.NotificationToast.Kind.Achievement, a.title);
                }
                else
                {
                    Debug.Log($"ACH_PROGRESS id={a.id} counter={counter} value={value}/{a.target}");
                }
            }
            Save();
        }

        public void SetLevel(int level) => Bump("level", 0 + (level - (_save.counters.TryGetValue("level", out var v) ? v : 0)));

        // ---------- الأحداث (من الواتشر) ----------

        void OnDamaged(float amount, float before, float after)
        {
            Bump("damage", Mathf.RoundToInt(amount));
        }

        void OnDied()
        {
            Bump("matches", 1);
        }

        void OnDistance(int meters)
        {
            Bump("meters", meters);
        }

        // ---------- من برّه ----------

        public void ReportKill() => Bump("kills", 1);

        public void ReportWin() => Bump("wins", 1);
        public void ReportHeadshot() => Bump("headshots", 1);
        public void ReportLoot() => Bump("loot", 1);

        // ---------- القراءة ----------

        public int UnlockedCount()
        {
            int n = 0;
            foreach (var a in _save.list) if (a.unlocked) n++;
            return n;
        }

        public List<Ach> All() => _save.list;

        public string Summary()
        {
            var s = $"unlocked={UnlockedCount()}/{_save.list.Count}";
            Debug.Log($"ACH_STATE {s}");
            return s;
        }
    }
}

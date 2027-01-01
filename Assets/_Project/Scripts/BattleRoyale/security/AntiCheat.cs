// AntiCheat.cs — تحقق من جهة السيرفر على الحركة ومعدل الإطلاق والضرر.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// بيشتغل على السيرفر بس (NetworkServer.active). على العميل بيسكت.
//
// ثلاث طبقات، وكلها من غير أي تعديل في ملف تاني:
//   ١) الحركة: بيعيّن مكان كل لاعب كل فريم ويحسب السرعة من الفرق ÷ الوقت.
//   ٢) الإطلاق: بيقرأ عدّاد NetworkWeaponFire.ShotsFired لكل لاعب ويقيس الفاصل بين الطلقات.
//   ٣) الضرر: بيسمع PlayerStateMachine.OnAnyDamage ويقارن بالسلاح اللي في إيد الضارب.
//
// حدود السلاح مابتتألفش — بتتقرأ من WeaponBase بتاع اللاعب نفسه (Damage · Range · FireRate).
//
// سطور التحقق: ANTICHEAT_READY · CHEAT_REJECT · ANTICHEAT_CALIB · ANTICHEAT_STATS

using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.BattleRoyale.Security
{
    public sealed class AntiCheat : MonoBehaviour
    {
        [Header("الحركة")]
        [Tooltip("أقصى سرعة مسموحة م/ث. شغّل وضع المعايرة الأول وخد الرقم الحقيقي من اللوج.")]
        [SerializeField] float _maxSpeedMps = 9f;
        [SerializeField] float _speedToleranceMps = 1.5f;
        [SerializeField] float _dtEpsilon = 0.0001f;

        [Header("الإطلاق")]
        [Tooltip("سماحية الشبكة بالمللي ثانية — بتقلل الفاصل المسموح بس مابتلغيهوش")]
        [SerializeField] float _fireGraceMs = 20f;
        [Tooltip("أقل فاصل مسموح كنسبة من فاصل السلاح الأصلي")]
        [SerializeField] float _minGapRatio = 0.5f;

        [Header("وضع المعايرة")]
        [Tooltip("شغّله على الجهاز: بيسجّل أعلى سرعة وأسرع فاصل من غير ما يرفض حاجة")]
        [SerializeField] bool _calibration = true;

        [Header("التسجيل")]
        [SerializeField] bool _logToFile = true;
        [SerializeField] string _logPath = "anticheat_rejects.log";

        public int Rejects { get; private set; }
        public int Accepts { get; private set; }
        public float MaxObservedSpeed { get; private set; }
        public float MinObservedGapMs { get; private set; } = float.MaxValue;

        readonly Dictionary<string, Vector3> _lastPos = new Dictionary<string, Vector3>();
        readonly Dictionary<string, float> _lastTime = new Dictionary<string, float>();
        readonly Dictionary<string, int> _lastShots = new Dictionary<string, int>();
        readonly Dictionary<string, float> _lastShotTime = new Dictionary<string, float>();

        string _fullLogPath;
        bool _isServer;
        float _nextStats;
        float _nextRefresh;
        PlayerStateMachine[] _players = new PlayerStateMachine[0];
        NetworkWeaponFire[] _shooters = new NetworkWeaponFire[0];

        void Awake()
        {
            _fullLogPath = System.IO.Path.Combine(Application.persistentDataPath, _logPath);
            Debug.Log($"ANTICHEAT_READY calibration={_calibration} max_speed={_maxSpeedMps} tol={_speedToleranceMps} log={_fullLogPath}");
        }

        void OnEnable()
        {
            PlayerStateMachine.OnAnyDamage += OnAnyDamage;
        }

        void OnDisable()
        {
            PlayerStateMachine.OnAnyDamage -= OnAnyDamage;
        }

        void Update()
        {
            _isServer = Mirror.NetworkServer.active;
            if (!_isServer) return;

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.5f;   // مش كل فريم — FindObjectsOfType غالية على الموبايل
                _players = FindObjectsOfType<PlayerStateMachine>();
                _shooters = FindObjectsOfType<NetworkWeaponFire>();
            }

            SampleMovement();
            SampleFire();

            if (Time.unscaledTime >= _nextStats)
            {
                _nextStats = Time.unscaledTime + 10f;
                if (_calibration)
                    Debug.Log($"ANTICHEAT_CALIB max_speed_seen={MaxObservedSpeed:F2} min_gap_ms={(MinObservedGapMs == float.MaxValue ? -1f : MinObservedGapMs):F0} players={_lastPos.Count}");
            }
        }

        // ---------- ١) الحركة ----------

        void SampleMovement()
        {
            var players = _players;
            float now = Time.unscaledTime;

            foreach (var p in players)
            {
                if (p == null) continue;
                string id = p.gameObject.name;
                var pos = p.transform.position;

                if (_lastPos.TryGetValue(id, out var prev) && _lastTime.TryGetValue(id, out var prevT))
                {
                    float dt = Mathf.Max(now - prevT, _dtEpsilon);
                    float speed = Vector3.Distance(prev, pos) / dt;
                    if (speed > MaxObservedSpeed) MaxObservedSpeed = speed;

                    if (!_calibration && speed > _maxSpeedMps + _speedToleranceMps)
                        Reject("speed", id, $"speed={speed:F2} max={_maxSpeedMps + _speedToleranceMps:F2}");
                    else
                        Accepts++;
                }

                _lastPos[id] = pos;
                _lastTime[id] = now;
            }
        }

        // ---------- ٢) الإطلاق ----------

        void SampleFire()
        {
            var shooters = _shooters;
            float now = Time.unscaledTime;

            foreach (var s in shooters)
            {
                if (s == null) continue;
                string id = s.gameObject.name;
                int shots = s.ShotsFired;

                if (_lastShots.TryGetValue(id, out var prevShots) && shots > prevShots)
                {
                    int newShots = shots - prevShots;
                    var weapon = s.GetComponentInChildren<WeaponBase>(true);
                    if (weapon != null && weapon.FireRate > 0.01f)
                    {
                        float intervalMs = 1000f / weapon.FireRate;
                        float minGap = Mathf.Max(intervalMs - _fireGraceMs, intervalMs * _minGapRatio);

                        if (_lastShotTime.TryGetValue(id, out var lastT))
                        {
                            float gapMs = (now - lastT) * 1000f / Mathf.Max(1, newShots);
                            if (gapMs < MinObservedGapMs) MinObservedGapMs = gapMs;

                            if (!_calibration && gapMs < minGap)
                                Reject("fire_rate", id, $"gap_ms={gapMs:F0} min_ms={minGap:F0} weapon={weapon.name}");
                            else
                                Accepts++;
                        }
                    }
                    _lastShotTime[id] = now;
                }

                _lastShots[id] = shots;
            }
        }

        // ---------- ٣) الضرر ----------

        void OnAnyDamage(string victimId, string attackerId, float amount, bool isZone)
        {
            if (!_isServer || isZone) return;
            if (string.IsNullOrEmpty(attackerId)) return;

            var attacker = FindAttacker(attackerId);
            if (attacker == null) return;

            var weapon = attacker.GetComponentInChildren<WeaponBase>(true);
            if (weapon == null) return;

            if (amount > weapon.Damage + 0.01f)
            {
                Reject("damage", attackerId, $"damage={amount:F1} max={weapon.Damage} weapon={weapon.name}");
                return;
            }

            var victim = FindVictim(victimId);
            if (victim != null)
            {
                float dist = Vector3.Distance(attacker.transform.position, victim.transform.position);
                if (dist > weapon.Range + 1f)
                {
                    Reject("range", attackerId, $"distance={dist:F1} range={weapon.Range:F1} weapon={weapon.name}");
                    return;
                }
            }

            Accepts++;
        }

        static PlayerStateMachine FindAttacker(string id)
        {
            foreach (var p in FindObjectsOfType<PlayerStateMachine>())
                if (p != null && p.gameObject.name == id) return p;
            return null;
        }
        static PlayerStateMachine FindVictim(string id) => FindAttacker(id);

        // ---------- الرفض ----------

        bool Reject(string reason, string playerId, string detail)
        {
            Rejects++;
            string line = $"CHEAT_REJECT reason={reason} player={playerId} {detail}";
            Debug.LogWarning(line);
            if (_logToFile) AppendLog(line);
            return false;
        }

        void AppendLog(string line)
        {
            try
            {
                System.IO.File.AppendAllText(_fullLogPath,
                    $"{System.DateTime.UtcNow:O} {line}{System.Environment.NewLine}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"ANTICHEAT_LOG_FAIL {e.Message}");
            }
        }

        public string Stats()
        {
            var s = $"accepts={Accepts} rejects={Rejects} max_speed={MaxObservedSpeed:F2} min_gap_ms={(MinObservedGapMs == float.MaxValue ? -1f : MinObservedGapMs):F0}";
            Debug.Log($"ANTICHEAT_STATS {s}");
            return s;
        }
    }
}

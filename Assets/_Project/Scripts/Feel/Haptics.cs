// Haptics.cs — هزّة اللمس. ملف جديد، مالوش أي اعتماد على مشهد أو بريفاب.
// بيشتغل لوحده: بيتولد مرة عند تشغيل اللعبة، وبيسمع لأحداث الضرر والقتل الموجودة أصلاً.
// مفيش أي تعديل مطلوب في ملف تاني — التبديل بيتشاف من حالة السلاح كل فريم.
//
// نطاقات الهزّة (بالميلي ثانية والشدّة 0-255):
//   إصابة خفيفة  (<=15 ضرر)  18ms × 90
//   إصابة متوسطة (16-34)      28ms × 150
//   إصابة قوية   (>=35)       40ms × 220
//   قتل                       35ms×255 ثم 25ms×255 بعد 60ms
//   تبديل سلاح                12ms × 70
//
// كل هزّة بتطبع سطر HAPTIC عشان تتحقق على الجهاز من اللوج مش من الإحساس.

using System.Collections;
using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class Haptics : MonoBehaviour
    {
        public static Haptics Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("Haptics");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Haptics>();
        }

        AndroidJavaObject _vibrator;
        bool _android;
        bool _enabled = true;
        string _lastWeapon = "";

        public bool Enabled
        {
            get => _enabled;
            set { _enabled = value; Debug.Log($"HAPTIC enabled={_enabled}"); }
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _android = Application.platform == RuntimePlatform.Android;
            if (_android)
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                {
                    _vibrator = context.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }
            PlayerHealth.OnAnyDamage += OnDamage;
            PlayerHealth.OnAnyDeath += OnDeath;
            Debug.Log($"HAPTIC_READY android={_android} vibrator={(_vibrator != null)}");
        }

        void OnDestroy()
        {
            PlayerHealth.OnAnyDamage -= OnDamage;
            PlayerHealth.OnAnyDeath -= OnDeath;
            if (_vibrator != null) { _vibrator.Dispose(); _vibrator = null; }
        }

        void OnDamage(string victimId, string attackerId, float amount, bool isZone)
        {
            // بس اللي بيتضرب هو اللاعب المحلي — مش كل لاعب في الماتش.
            if (!IsLocal(victimId)) return;
            if (isZone) { Buzz(20, 120, "zone"); return; }
            if (amount >= 35f) Buzz(40, 220, "hit_heavy");
            else if (amount >= 16f) Buzz(28, 150, "hit_medium");
            else Buzz(18, 90, "hit_light");
        }

        void OnDeath(string victimId, string killerId)
        {
            if (IsLocal(killerId)) { StartCoroutine(KillDouble()); }
            else if (IsLocal(victimId)) { Buzz(60, 255, "self_death"); }
        }

        IEnumerator KillDouble()
        {
            Buzz(35, 255, "kill_1");
            yield return new WaitForSecondsRealtime(0.06f);
            Buzz(25, 255, "kill_2");
        }

        static bool IsLocal(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var net = Mirror.NetworkClient.localPlayer;
            if (net == null) return false;
            // الـPlayerHealth بيبعت netId كنص (netId.ToString())، مش اسم الجيم أوبجكت
            return net.netId.ToString() == id;
        }

        void Update()
        {
            // تبديل السلاح: بيتشاف من غير ما نلمس كود الأسلحة.
            var w = CurrentWeaponName();
            if (w == null || w == _lastWeapon) return;
            bool first = _lastWeapon.Length == 0;
            _lastWeapon = w;
            if (!first) Buzz(12, 70, "weapon_switch");
        }

        static string CurrentWeaponName()
        {
            var local = Mirror.NetworkClient.localPlayer;
            if (local == null) return null;
            var w = local.GetComponentInChildren<WeaponBase>(true);
            if (w == null) return null;
            return w.gameObject.activeInHierarchy ? w.gameObject.name : null;
        }

        public void Buzz(int ms, int amplitude, string tag)
        {
            if (!_enabled) return;
            if (_android && _vibrator != null)
            {
                // API 26+ (minSdk بتاعنا 26): VibrationEffect
                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amplitude))
                {
                    _vibrator.Call("vibrate", effect);
                }
            }
            else
            {
                Handheld.Vibrate();
            }
            Debug.Log($"HAPTIC tag={tag} ms={ms} amp={amplitude} android={_android}");
        }
    }
}

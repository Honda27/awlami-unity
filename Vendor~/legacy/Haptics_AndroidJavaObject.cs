// Haptics.cs — هزّة اللمس. النسخة ٢.
// التغيير: بقت بتسمع LocalPlayerWatcher بدل أحداث PlayerHealth، لأن الأحداث دي بتتنادى
// على السيرفر بس — يعني الهزّة كانت هتشتغل على الهوست بس ومش على أي لاعب تاني.
//
// الأنماط: إصابة ١٨/٢٨/٤٠ms · موت ٦٠ms · تبديل سلاح ١٢ms
// سطور التحقق: HAPTIC_READY · HAPTIC tag=… ms=… amp=…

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
        LocalPlayerWatcher _watcher;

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
            Debug.Log($"HAPTIC_READY android={_android} vibrator={(_vibrator != null)}");
        }

        void Start()
        {
            _watcher = LocalPlayerWatcher.Instance;
            if (_watcher == null) { Debug.LogWarning("HAPTIC no_watcher"); return; }
            _watcher.Damaged += OnDamaged;
            _watcher.Died += OnDied;
            _watcher.WeaponChanged += OnWeapon;
        }

        void OnDestroy()
        {
            if (_watcher != null)
            {
                _watcher.Damaged -= OnDamaged;
                _watcher.Died -= OnDied;
                _watcher.WeaponChanged -= OnWeapon;
            }
            if (_vibrator != null) { _vibrator.Dispose(); _vibrator = null; }
        }

        void OnDamaged(float amount, float before, float after)
        {
            if (amount >= 35f) Buzz(40, 220, "hit_heavy");
            else if (amount >= 16f) Buzz(28, 150, "hit_medium");
            else Buzz(18, 90, "hit_light");
        }

        void OnDied() => Buzz(60, 255, "self_death");

        void OnWeapon(string name) => Buzz(12, 70, "weapon_switch");

        /// <summary>هزّة القتل — بتتنادى من مكان بيعرف إن اللاعب المحلي قتل.</summary>
        public static void KillBuzz()
        {
            if (Instance == null) return;
            Instance.StartCoroutine(Instance.KillDouble());
        }

        IEnumerator KillDouble()
        {
            Buzz(35, 255, "kill_1");
            yield return new WaitForSecondsRealtime(0.06f);
            Buzz(25, 255, "kill_2");
        }

        public void Buzz(int ms, int amplitude, string tag)
        {
            if (!_enabled) return;
            if (_android && _vibrator != null)
            {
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

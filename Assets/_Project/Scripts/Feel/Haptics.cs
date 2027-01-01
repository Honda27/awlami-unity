// Haptics.cs — هزّة اللمس على الموبايل.
// النسخة ٣: بقت بتستخدم BenoitFreslon/Vibration (Apache-2.0) بدل AndroidJavaObject المكتوب بإيدنا.
// القديم اتنقل لـVendor~/legacy/Haptics_AndroidJavaObject.cs (مش محذوف).
//
// النداء بالـreflection: لو الحزمة مش موجودة لأي سبب، الكلاس بيرجع للمسار القديم
// (AndroidJavaObject) أو Handheld.Vibrate — يعني البناء ما يقعش والهزّة تفضل شغالة.
//
// نفس الـAPI القديم بالحرف: Haptics.Instance · Buzz(ms, amp, tag) · KillBuzz()
// سطور التحقق: HAPTIC_READY · HAPTIC tag=… ms=… amp=… via=…

using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class Haptics : MonoBehaviour
    {
        public static Haptics Instance { get; private set; }

        static MethodInfo _vibLong;      // Vibration.VibrateAndroid(long)
        static MethodInfo _vibPattern;   // Vibration.VibrateAndroid(long[], int)
        static bool _probed;

        AndroidJavaObject _vibrator;
        bool _android, _enabled = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("Haptics");
            Instance = go.AddComponent<Haptics>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            if (Instance == null) Instance = this;
            _android = Application.platform == RuntimePlatform.Android;
            if (_android)
            {
                try
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                catch (System.Exception e) { Debug.Log("HAPTIC_FAIL vibrator " + e.GetType().Name); }
            }
            Probe();
            Debug.Log($"HAPTIC_READY android={_android} plugin={(_vibLong != null)}");
        }

        static void Probe()
        {
            if (_probed) return;
            _probed = true;
            var t = typeof(Haptics).Assembly.GetType("Vibration");
            if (t == null) { Debug.Log("HAPTIC_NOPLUGIN"); return; }
            _vibLong = t.GetMethod("VibrateAndroid", new[] { typeof(long) });
            _vibPattern = t.GetMethod("VibrateAndroid", new[] { typeof(long[]), typeof(int) });
        }

        public void Buzz(int ms, int amplitude, string tag)
        {
            if (!_enabled) return;
            string via = "none";

            Probe();
            if (_vibLong != null)
            {
                try { _vibLong.Invoke(null, new object[] { (long)ms }); via = "plugin"; }
                catch (System.Exception) { via = "plugin_failed"; }
            }

            if (via != "plugin")
            {
                if (_android && _vibrator != null)
                {
                    try
                    {
                        using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amplitude))
                            _vibrator.Call("vibrate", effect);
                        via = "androidjavaobject";
                    }
                    catch (System.Exception) { via = "fallback_handheld"; Handheld.Vibrate(); }
                }
                else { via = "handheld"; Handheld.Vibrate(); }
            }

            Debug.Log($"HAPTIC tag={tag} ms={ms} amp={amplitude} via={via}");
        }

        /// <summary>نمط مخصص: [سكون، هزّة، سكون، هزّة …] — بيستخدم VibrateAndroid(long[], repeat).</summary>
        public void Pattern(long[] pattern, int repeat, string tag)
        {
            Probe();
            if (_vibPattern != null)
            {
                try { _vibPattern.Invoke(null, new object[] { pattern, repeat }); Debug.Log($"HAPTIC tag={tag} pattern=1 via=plugin"); return; }
                catch (System.Exception) { }
            }
            Buzz(30, 200, tag);
        }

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
    }
}

// DeviceFps.cs — عدّاد FPS على الجهاز نفسه (مش المحرر).
// ليه ملف جديد ومش رجعنا القديم: القديم كان مربوط بمشهد وبيقيس بالمعدل اللحظي.
// ده بيقيس المتوسط والأسوأ على نافذة ٥ ثواني وبيطبع سطر في اللوج نقدر نقراه من تليفونه.
//
// سطور التحقق: FPS_READY · FPS_REPORT avg=… min=… max=… frames=…
// بيترسم بـOnGUI: صفر أصول، صفر كانفس، وبيشتغل على أي مشهد.

using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class DeviceFps : MonoBehaviour
    {
        [SerializeField] float _reportEverySeconds = 5f;
        [SerializeField] int _fontSize = 26;
        [SerializeField] bool _show = true;

        float _windowStart, _acc, _frames, _min = 999f, _max;
        float _smoothed = 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindObjectOfType<DeviceFps>() != null) return;
            var go = new GameObject("DeviceFps");
            go.AddComponent<DeviceFps>();
            DontDestroyOnLoad(go);
            Debug.Log("FPS_READY");
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            float fps = 1f / dt;
            _smoothed = Mathf.Lerp(_smoothed, fps, 0.1f);
            _acc += dt; _frames++;
            if (fps < _min) _min = fps;
            if (fps > _max) _max = fps;

            if (Time.unscaledTime - _windowStart >= _reportEverySeconds)
            {
                float avg = _frames > 0 ? (_frames / Mathf.Max(0.0001f, _acc)) : 0f;
                Debug.Log($"FPS_REPORT avg={avg:F1} min={_min:F1} max={_max:F1} frames={_frames} device={Application.platform}");
                _windowStart = Time.unscaledTime; _acc = 0f; _frames = 0; _min = 999f; _max = 0f;
            }
        }

        void OnGUI()
        {
            if (!_show) return;
            var st = new GUIStyle(GUI.skin.label);
            st.fontSize = _fontSize;
            st.normal.textColor = _smoothed < 30f ? Color.red : (_smoothed < 50f ? Color.yellow : Color.green);
            GUI.Label(new Rect(16, 16, 320, 48), $"{_smoothed:F0} FPS", st);
        }
    }
}

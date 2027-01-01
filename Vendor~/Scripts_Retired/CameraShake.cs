// CameraShake.cs — اهتزاز الكاميرا + ميلان الرؤية.
// بيشتغل على أي كاميرا: Shake(قوة, مدة, تردد). وبيسمع انفجار القنبلة والضرر.
// سطور التحقق: SHAKE_READY · SHAKE_BURST

using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Header("افتراضي")]
        [SerializeField] float _defaultAmplitude = 0.12f;
        [SerializeField] float _defaultSeconds = 0.25f;
        [SerializeField] float _defaultFrequency = 18f;

        [Header("ميلان")]
        [SerializeField] float _maxRollDegrees = 2.5f;

        float _amp, _seconds, _freq, _t;
        Vector3 _baseLocalPos;
        bool _hasBase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var cam = Camera.main;
            if (cam == null) { Debug.Log("SHAKE_SKIP no_camera"); return; }
            var cs = cam.GetComponent<CameraShake>();
            if (cs == null) cs = cam.gameObject.AddComponent<CameraShake>();
            Debug.Log("SHAKE_READY camera=" + cam.name);
        }

        void Awake()
        {
            Instance = this;
            _baseLocalPos = transform.localPosition;
            _hasBase = true;
        }

        public void Shake(float amplitude, float seconds, float frequency)
        {
            _amp = Mathf.Max(_amp, amplitude);
            _seconds = Mathf.Max(_seconds, seconds);
            _freq = Mathf.Max(1f, frequency);
            _t = 0f;
        }

        public void Shake() => Shake(_defaultAmplitude, _defaultSeconds, _defaultFrequency);

        /// <summary>رد فعل انفجار: قوة حسب القرب.</summary>
        public void Explosion(Vector3 at, float radius)
        {
            float d = Vector3.Distance(transform.position, at);
            float k = Mathf.Clamp01(1f - d / Mathf.Max(0.01f, radius));
            if (k <= 0.02f) return;
            Shake(0.35f * k + 0.05f, 0.45f * k + 0.12f, 22f);
            Roll(6f * k);
            if (Haptics.Instance != null) Haptics.Instance.Buzz(Mathf.RoundToInt(40f * k) + 15, Mathf.RoundToInt(180f * k), "explosion");
            Debug.Log($"SHAKE_BURST at={at} k={k:F2}");
        }

        float _roll, _rollTarget;

        public void Roll(float degrees) => _rollTarget = Mathf.Clamp(degrees, -_maxRollDegrees * 3f, _maxRollDegrees * 3f);

        void LateUpdate()
        {
            if (!_hasBase) { _baseLocalPos = transform.localPosition; _hasBase = true; }

            _roll = Mathf.Lerp(_roll, 0f, Time.deltaTime * 4f);

            if (_t < _seconds)
            {
                _t += Time.deltaTime;
                float fall = 1f - Mathf.Clamp01(_t / Mathf.Max(0.01f, _seconds));
                float a = _amp * fall;
                float s = Mathf.Sin(Time.time * _freq);
                float c = Mathf.Cos(Time.time * _freq * 0.73f);
                transform.localPosition = _baseLocalPos + new Vector3(c * a, s * a, 0f);
                var e = transform.localEulerAngles;
                e.z = _roll;
                transform.localEulerAngles = e;
            }
            else if (transform.localPosition != _baseLocalPos)
            {
                transform.localPosition = _baseLocalPos;
                var e = transform.localEulerAngles;
                e.z = _roll;
                transform.localEulerAngles = e;
            }
        }
    }
}

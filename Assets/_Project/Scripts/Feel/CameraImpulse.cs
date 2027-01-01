// CameraImpulse.cs — اهتزاز الكاميرا بمصدر يونتي الرسمي: Cinemachine Impulse.
// الحزمة موجودة في المشروع أصلاً (com.unity.cinemachine 2.10.7) وماكانتش مستخدمة.
//
// الاستدعاء المطلق بيتنادى بالـreflection مع بديل، عشان لو توقيع الدالة اتغيّر بين
// إصدارات Cinemachine البناء ما يقعش. لو الحزمة مش موجودة، الكلاس بيشتغل بلا اهتزاز ويسجل SHAKE_NO_CINEMACHINE.
//
// سطور التحقق: IMPULSE_READY · IMPULSE_FIRE · IMPULSE_BURST

using System.Reflection;
using DG.Tweening;
using UnityEngine;

namespace Awlamy.Feel
{
    [DefaultExecutionOrder(1000)]   // بعد ThirdPersonCamera عشان الميلان يتحسب في الآخر
    public sealed class CameraImpulse : MonoBehaviour
    {
        public static CameraImpulse Instance { get; private set; }

        [Header("القوة")]
        [SerializeField] float _shotForce = 0.35f;
        [SerializeField] float _explosionForce = 1.4f;

        [Header("الميلان")]
        [SerializeField] float _maxRoll = 7f;
        [SerializeField] float _rollReturn = 4f;

        Component _source;                       // CinemachineImpulseSource
        bool _hasBrain;                          // CinemachineBrain على الكاميرا؟
        Vector3 _basePos; float _fbAmp, _fbT;
        MethodInfo _genFloat;
        MethodInfo _genNone;
        float _roll, _rollTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var cam = Camera.main;
            if (cam == null) { Debug.Log("IMPULSE_SKIP no_camera"); return; }
            var ci = cam.GetComponent<CameraImpulse>();
            if (ci == null) ci = cam.gameObject.AddComponent<CameraImpulse>();
            Instance = ci;
        }

        void Awake()
        {
            Instance = this;
            TrySetupSource();
        }

        void TrySetupSource()
        {
            var t = System.Type.GetType("Cinemachine.CinemachineImpulseSource, Cinemachine");
            if (t == null) { Debug.Log("SHAKE_NO_CINEMACHINE"); return; }
            _source = GetComponent(t);
            if (_source == null) _source = gameObject.AddComponent(t);
            _genFloat = t.GetMethod("GenerateImpulse", new[] { typeof(float) });
            _genNone = t.GetMethod("GenerateImpulse", System.Type.EmptyTypes);
            // Impulse بيأثر بس على كاميرا وراها CinemachineBrain. لو مفيش brain،
            // بنهزّ المكان بنفسنا عشان الإحساس يشتغل من غير ما نغيّر كاميرا اللعب.
            var brainT = System.Type.GetType("Cinemachine.CinemachineBrain, Cinemachine");
            _hasBrain = brainT != null && GetComponent(brainT) != null;
            _basePos = transform.localPosition;
            Debug.Log($"IMPULSE_READY cinemachine=1 float_overload={(_genFloat != null)} noarg={(_genNone != null)} brain={_hasBrain} fallback={(!_hasBrain)}");
        }

        public void Fire(float force)
        {
            if (!_hasBrain) { _fbAmp = Mathf.Max(_fbAmp, Mathf.Clamp(force, 0.02f, 0.6f)); _fbT = 0.22f; }
            if (_source == null) { TrySetupSource(); if (_source == null) return; }
            try
            {
                if (_genFloat != null) _genFloat.Invoke(_source, new object[] { force });
                else if (_genNone != null) _genNone.Invoke(_source, null);
                Debug.Log($"IMPULSE_FIRE force={force:F2}");
            }
            catch (System.Exception e) { Debug.Log("IMPULSE_FAIL " + e.GetType().Name); }
        }

        public void Shot() => Fire(_shotForce);

        public void Shake(float amplitude, float seconds, float frequency) => Fire(Mathf.Clamp(amplitude * 3f, 0.05f, 2f));

        public void Explosion(Vector3 at, float radius)
        {
            float d = Vector3.Distance(transform.position, at);
            float k = Mathf.Clamp01(1f - d / Mathf.Max(0.01f, radius));
            if (k <= 0.02f) return;
            Fire(_explosionForce * k);
            Roll(6f * k);
            if (Haptics.Instance != null)
                Haptics.Instance.Buzz(Mathf.RoundToInt(40f * k) + 15, Mathf.RoundToInt(180f * k), "explosion");
            Debug.Log($"IMPULSE_BURST at={at} k={k:F2}");
        }

        // الميلان بـDOTween: بيروح للزاوية وبيرجع لصفر لوحده
        public void Roll(float degrees)
        {
            float target = Mathf.Clamp(degrees, -_maxRoll, _maxRoll);
            DOTween.Kill(this);
            DOTween.To(() => _roll, v => _roll = v, target, 0.12f).SetEase(Ease.OutQuad).SetId(this)
                   .OnComplete(() => DOTween.To(() => _roll, v => _roll = v, 0f, 0.35f).SetEase(Ease.OutQuad).SetId(this));
        }

        void FallbackShake()
        {
            if (_hasBrain) return;
            if (_fbT > 0f)
            {
                _fbT -= Time.deltaTime;
                float a = _fbAmp * Mathf.Clamp01(_fbT / 0.22f);
                transform.localPosition = _basePos + new Vector3(
                    Mathf.Sin(Time.time * 47f) * a, Mathf.Cos(Time.time * 39f) * a, 0f);
                if (_fbT <= 0f) { transform.localPosition = _basePos; _fbAmp = 0f; }
            }
        }

        void LateUpdate()
        {
            FallbackShake();
            float total = _roll;
            if (Mathf.Abs(total) < 0.01f) return;
            var e = transform.localEulerAngles;
            e.z = total;
            transform.localEulerAngles = e;
        }
    }
}

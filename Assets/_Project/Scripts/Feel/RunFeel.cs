// RunFeel.cs — منحنى الجري: زمن تسريع وزمن توقف + ميلان الكاميرا مع الجري.
// بيلفّ حوالين أي CharacterController موجود على نفس الكائن.
// سطور التحقق: RUNFEEL_READY · RUNFEEL speed=…

using DG.Tweening;
using UnityEngine;
using Awlamy.Core;

namespace Awlamy.Feel
{
    public sealed class RunFeel : MonoBehaviour
    {
        [Header("المنحنى")]
        [SerializeField] float _walkSpeed = 3.2f;
        [SerializeField] float _runSpeed = 6.4f;
        [SerializeField] float _accelSeconds = 0.45f;   // زمن التسريع
        [SerializeField] float _stopSeconds = 0.30f;    // زمن التوقف

        [Header("الميلان")]
        [SerializeField] float _maxTilt = 2.2f;
        [SerializeField] float _tiltSpeed = 3f;

        float _current;         // السرعة الحالية
        float _tilt;
        CharacterController _cc;

        void Awake()
        {
            // مصدر واحد للحركة (R24.7): القيم تجي من MovementTuning مش من الحقول المحفوظة
            _walkSpeed = Awlamy.Player.MovementTuning.WalkSpeed;
            _runSpeed = Awlamy.Player.MovementTuning.SprintSpeed;
            _cc = GetComponent<CharacterController>();
<<<<<<< HEAD
            Mark.Line("RUNFEEL_READY cc=" + (_cc != null) + " walk=" + _walkSpeed.ToString("F2") + " run=" + _runSpeed.ToString("F2"));
=======
            Mark.I("RUNFEEL_READY cc=" + (_cc != null) + " walk=" + _walkSpeed.ToString("F2") + " run=" + _runSpeed.ToString("F2"));
>>>>>>> feat/ui-rule-landscape
        }

        public float CurrentSpeed => _current;

        void Update()
        {
            var input = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) input.z += 1f;
            if (Input.GetKey(KeyCode.S)) input.z -= 1f;
            if (Input.GetKey(KeyCode.A)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D)) input.x += 1f;
            float mag = Mathf.Clamp01(input.magnitude);

            bool run = Input.GetKey(KeyCode.LeftShift);
            float target = mag * (run ? _runSpeed : _walkSpeed);

            float rate = target > _current
                ? Time.deltaTime / Mathf.Max(0.01f, _accelSeconds)     // تسريع
                : Time.deltaTime / Mathf.Max(0.01f, _stopSeconds);     // توقف

            _current = Mathf.MoveTowards(_current, target, rate * _runSpeed);

            if (_cc != null && mag > 0.01f)
                _cc.SimpleMove(transform.forward * _current);

            // الميلان مع السرعة
            float wantTilt = mag > 0.01f ? -_maxTilt * Mathf.Clamp01(_current / Mathf.Max(0.01f, _runSpeed)) : 0f;
            // الميلان بيتتبّع بـDOTween بدل lerp يدوي
            DOTween.Kill("runTilt");
            DOTween.To(() => _tilt, v => _tilt = v, wantTilt, 1f / Mathf.Max(0.01f, _tiltSpeed))
                   .SetEase(Ease.OutQuad).SetId("runTilt");
            if (CameraImpulse.Instance != null) CameraImpulse.Instance.Roll(_tilt);

            if (mag > 0.01f && _current > 0.5f && Time.frameCount % 22 == 0)
            {
                if (CombatAudio.Instance != null) CombatAudio.Instance.Step();
            }
        }
    }
}

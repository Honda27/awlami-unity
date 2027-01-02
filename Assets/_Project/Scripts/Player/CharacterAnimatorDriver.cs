// PATH: Assets/_Project/Scripts/Player/CharacterAnimatorDriver.cs
// الجسر CharacterAnimatorBridge بيفهم خمس قيم (delta · speed · stance · pitch · dead) بس محدش كان
// بينادي عليه: صفر استدعاء لـAnimate في الريبو كله. النتيجة إن Speed بيفضل صفر والأنيميشن واقف
// على الحالة الافتراضية حتى لو الكنترولر سليم.
//
// الملف ده هو المستدعي: بيقرا القيم من اللي بيملكها فعلًا ويبعتهم للجسر كل فريم.
//   speed  ← StanceController.SpeedNow (ولو مش موجود: سرعة CharacterController الأفقية)
//   stance ← StanceController.Current
//   pitch  ← ميل كاميرا اللاعب بالسالبان (والجسر بيقصّه ±1.3 راديان)
//   dead   ← PlayerStateMachine.IsDead
//
// سطور التحقق: ANIM_DRIVER_READY · ANIM_DRIVER (كل ثانية، بالقيم الفعلية)

using UnityEngine;
using Awlamy.Player;

[DefaultExecutionOrder(50)]
public class CharacterAnimatorDriver : MonoBehaviour
{
    [SerializeField] private CharacterAnimatorBridge _bridge;
    [SerializeField] private StanceController _stance;
    [SerializeField] private PlayerStateMachine _psm;
    [SerializeField] private Transform _cameraTarget;
    [SerializeField] private CharacterController _cc;

    [Tooltip("كل قد إيه يطبع سطر ANIM_DRIVER بالقيم — ثانية واحدة كفاية لقراءة الرن")]
    [SerializeField] private float _logEvery = 1f;

    private float _nextLog;

    private void Awake()
    {
        if (_bridge == null) _bridge = GetComponentInChildren<CharacterAnimatorBridge>(true);
        if (_bridge == null) _bridge = GetComponentInParent<CharacterAnimatorBridge>();
        if (_stance == null) _stance = GetComponentInParent<StanceController>();
        if (_psm == null) _psm = GetComponentInParent<PlayerStateMachine>();
        if (_cc == null) _cc = GetComponentInParent<CharacterController>();

        Debug.Log("ANIM_DRIVER_READY bridge=" + (_bridge != null ? 1 : 0)
                  + " stance=" + (_stance != null ? 1 : 0)
                  + " psm=" + (_psm != null ? 1 : 0)
                  + " camera_target=" + (_cameraTarget != null ? 1 : 0)
                  + " cc=" + (_cc != null ? 1 : 0));
    }

    private void LateUpdate()
    {
        if (_bridge == null) return;

        float dt = Time.deltaTime;
        float speed = ReadSpeed();
        int stance = _stance != null ? (int)_stance.Current : 0;
        float pitch = ReadPitch();
        bool dead = _psm != null && _psm.IsDead;

        _bridge.Animate(dt, speed, stance, pitch, dead);

        if (Time.unscaledTime >= _nextLog)
        {
            _nextLog = Time.unscaledTime + Mathf.Max(0.25f, _logEvery);
            Debug.Log("ANIM_DRIVER speed=" + speed.ToString("0.00")
                      + " stance=" + stance
                      + " pitch=" + pitch.ToString("0.00")
                      + " dead=" + (dead ? 1 : 0));
        }
    }

    private float ReadSpeed()
    {
        if (_stance != null) return _stance.SpeedNow;
        if (_cc != null)
        {
            Vector3 v = _cc.velocity;
            v.y = 0f;
            return v.magnitude;
        }
        return 0f;
    }

    private float ReadPitch()
    {
        // مفيش كائن كاميرا مربوط؟ بناخد كاميرا اللاعب نفسها
        Transform target = _cameraTarget;
        if (target == null && Camera.main != null) target = Camera.main.transform;
        if (target == null) return 0f;

        float x = target.eulerAngles.x;
        if (x > 180f) x -= 360f;
        return x * Mathf.Deg2Rad;
    }
}

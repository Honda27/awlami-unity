// PATH: Assets/_Project/Scripts/Player/CharacterAnimatorBridge.cs
// بيتحقق منه: الواجهة الخمسة (delta · speed · stance · pitch · dead) بتتحوّل لباراميترات Animator،
// والـpitch مقصوص ±1.3 راديان، والأنيميشن بيتوقف بعد ٤٥ متر.
using UnityEngine;

/// <summary>
/// جسر الريج — Animator + Humanoid بدل طبقة التحكم اللي في المصدر (٣٬٢٣٥ سطر rig.gd).
/// كل رقم هنا منقول بسطر مصدره:
///   pitch clamp ±1.3 راديان      → player.gd:525 و765
///   مسافة إطفاء الأنيميشن ٤٥م     → character.gd:142
///   الإنبطاح دوران −٩٠° وتعادل الذراعين +٩٠° → rig.gd:1736 و1747
///   ارتفاعات الوضعيات 1.8 / 1.25 / 0.65 → character.gd:36
/// سطور التحقق: ANIM_BRIDGE_READY · ANIM_CULL · ANIM_STANCE · ANIM_PITCH_CLAMP
/// </summary>
public class CharacterAnimatorBridge : MonoBehaviour
{
    public enum Stance { Stand = 0, Crouch = 1, Prone = 2 }

    [Header("الأنيميشن")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _armsRoot;        // جذر الذراعين — للإنبطاح
    [SerializeField] private Transform _bodyRoot;        // الجسم — لدوران الإنبطاح

    [Header("أرقام المصدر")]
    [Tooltip("player.gd:525 — pitch مقصوص ±1.3 راديان (±74.48°)")]
    [SerializeField] private float _pitchLimitRad = 1.3f;

    [Tooltip("character.gd:142 — الأنيميشن بيتوقف بعد 45 متر من اللاعب المحلي")]
    [SerializeField] private float _animCullMeters = 45f;

    [Tooltip("character.gd:36 — HEIGHTS = [1.8, 1.25, 0.65]")]
    [SerializeField] private float[] _stanceHeights = { 1.8f, 1.25f, 0.65f };

    [Header("باراميترات الأنيميتور")]
    [SerializeField] private string _speedParam = "Speed";
    [SerializeField] private string _stanceParam = "Stance";
    [SerializeField] private string _pitchParam = "Pitch";
    [SerializeField] private string _deadParam = "Dead";

    private int _speedId, _stanceId, _pitchId, _deadId;
    private Transform _localPlayer;
    private bool _culled;
    private float _lastLoggedPitch = 99f;

    private void Awake()
    {
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        _speedId = Animator.StringToHash(_speedParam);
        _stanceId = Animator.StringToHash(_stanceParam);
        _pitchId = Animator.StringToHash(_pitchParam);
        _deadId = Animator.StringToHash(_deadParam);
        Debug.Log($"ANIM_BRIDGE_READY animator={(_animator != null)} pitchLimit={_pitchLimitRad:F2}rad cull={_animCullMeters:F0}m");
    }

    /// <summary>الواجهة الخمسة — نفس ترتيب المصدر: delta · speed · stance · pitch · dead.</summary>
    public void Animate(float delta, float speed, int stance, float pitch, bool dead)
    {
        if (_animator == null) return;

        // ١) إطفاء الأنيميشن بالمسافة — character.gd:142
        bool shouldCull = IsFarFromLocalPlayer();
        if (shouldCull != _culled)
        {
            _culled = shouldCull;
            _animator.enabled = !_culled;
            Debug.Log($"ANIM_CULL culled={_culled} dist={(DistanceToLocal()):F0}m limit={_animCullMeters:F0}m");
        }
        if (_culled) return;

        // ٢) الـpitch مقصوص — player.gd:525 و765
        float clamped = Mathf.Clamp(pitch, -_pitchLimitRad, _pitchLimitRad);
        if (Mathf.Abs(pitch) > _pitchLimitRad && Mathf.Abs(_lastLoggedPitch - clamped) > 0.01f)
        {
            _lastLoggedPitch = clamped;
            Debug.Log($"ANIM_PITCH_CLAMP raw={pitch:F3} clamped={clamped:F3} limit={_pitchLimitRad:F2}");
        }

        // ٣) الباراميترات
        _animator.SetFloat(_speedId, speed, 0.1f, delta);
        _animator.SetInteger(_stanceId, Mathf.Clamp(stance, 0, 2));
        _animator.SetFloat(_pitchId, clamped / _pitchLimitRad);   // −1..1
        _animator.SetBool(_deadId, dead);

        // ٤) الإنبطاح — rig.gd:1736 و1747
        if (_bodyRoot != null)
        {
            float tilt = stance == (int)Stance.Prone ? -90f : 0f;
            _bodyRoot.localRotation = Quaternion.Euler(tilt, 0f, 0f);
        }
        if (_armsRoot != null)
        {
            float comp = stance == (int)Stance.Prone ? 90f : 0f;
            _armsRoot.localRotation = Quaternion.Euler(comp, 0f, 0f);
        }
    }

    /// <summary>ارتفاع الكبسولة حسب الوضعية — character.gd:36 و278.</summary>
    public float CapsuleHeight(int stance)
    {
        int i = Mathf.Clamp(stance, 0, _stanceHeights.Length - 1);
        return _stanceHeights[i];
    }

    private bool IsFarFromLocalPlayer() => DistanceToLocal() > _animCullMeters;

    private float DistanceToLocal()
    {
        if (_localPlayer == null)
        {
            var ph = FindObjectOfType<PhotonPlayerSetup>();
            if (ph != null) _localPlayer = ph.transform;
        }
        if (_localPlayer == null) return 0f;
        return Vector3.Distance(transform.position, _localPlayer.position);
    }

    private void OnEnable()
    {
        if (_animator != null) _animator.enabled = true;
    }
}

using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;

    // ١-١: الكاميرا كانت مربوطة بالجسم ومفيش طريقة تغيّر الهدف — الشبح محتاجها
    public Transform Target
    {
        get => _target;
        set => _target = value;
    }

    /// <summary>بيغيّر هدف الكاميرا (المراقب بعد الموت) — نفس المسافة والارتفاع عشان نفس إحساس اللعب.</summary>
    public void SetTarget(Transform t, float distance = 5f, float height = 2f)
    {
        _target = t;
        _distance = distance;
        _height = height;
        Debug.Log($"[ThirdPersonCamera] target={(t != null ? t.name : "null")} dist={distance} height={height}");
    }
    [SerializeField] private float _distance = 5f;
    [SerializeField] private float _height = 2f;

    private float _yaw;
    private float _pitch;

    void Awake()
    {
        // لو الكاميرا عليها CinemachineBrain، سينماشين هي اللي بتحرّكها — الكاميرا المكتوبة بإيدنا بديل بس
        var brain = GetComponent<Cinemachine.CinemachineBrain>();
        if (brain != null)
        {
            Debug.Log("TPCAM_OFF cinemachine_brain_present");
            enabled = false;
        }
    }

    void LateUpdate()
    {
        if (_target == null) return;

        // camera yaw follows player rotation
        _yaw = _target.eulerAngles.y;

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0);
        Vector3 offset = rotation * new Vector3(0, 0, -_distance);

        transform.position = _target.position + Vector3.up * _height + offset;
        transform.LookAt(_target.position + Vector3.up * 2f);
    }

    public void RotateHorizontal(float delta)
    {
        _yaw += delta;
    }

    public void RotateVertical(float delta)
    {
        _pitch -= delta;
        _pitch = Mathf.Clamp(_pitch, -20f, 40f);
    }
}
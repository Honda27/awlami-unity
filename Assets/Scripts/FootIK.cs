// FootIK.cs — الرجلين تلزق الأرض بحساب، مش بأنيميشن جاهز.
// طريقة العمل: راي من الحوض لتحت → الأرض المرصودة → هدف القدم، وبعدها حل عظمتين
// (فخذ + ساق) تحليليًا عشان الركبة تنثني في الاتجاه الصح.
// مفيش Animator IK Pass مطلوب (ده بيتظبط في الـController ومش مضمون) — الحل بيحصل
// في LateUpdate بعد ما الأنيميشن يخلص، فبيشتغل مع أي ريج فيه Humanoid bones.
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class FootIK : MonoBehaviour
{
    public LayerMask groundMask = ~0;
    public float footHeight = 0.09f;
    public float maxLift = 0.45f;
    public float smooth = 14f;

    Animator anim;
    Transform lUp, lLow, lFoot, rUp, rLow, rFoot;
    float lOff, rOff;
    bool ready;
    static int activeCount;

    void Start()
    {
        anim = GetComponent<Animator>();
        if (anim == null || !anim.isHuman) { enabled = false; return; }
        lUp = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        lLow = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        lFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        rUp = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        rLow = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        rFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        ready = lUp && lLow && lFoot && rUp && rLow && rFoot;
        if (!ready) { enabled = false; return; }
        if (activeCount++ == 0)
            Debug.Log("FOOTIK active=1 bones=6 rig=humanoid first=" + name);
    }

    void LateUpdate()
    {
        if (!ready) return;
        lOff = Mathf.Lerp(lOff, GroundOffset(lFoot), Time.deltaTime * smooth);
        rOff = Mathf.Lerp(rOff, GroundOffset(rFoot), Time.deltaTime * smooth);
        Apply(lUp, lLow, lFoot, lOff);
        Apply(rUp, rLow, rFoot, rOff);
    }

    float GroundOffset(Transform foot)
    {
        if (Physics.Raycast(foot.position + Vector3.up * 0.5f, Vector3.down, out var hit, 1.6f, groundMask, QueryTriggerInteraction.Ignore))
        {
            float d = hit.point.y + footHeight - foot.position.y;
            return Mathf.Clamp(d, -maxLift, maxLift);
        }
        return 0f;
    }

    // حل عظمتين: نلف الفخذ والساق عشان القدم توصل لهدف بارتفاع ground+offset
    void Apply(Transform up, Transform low, Transform foot, float offset)
    {
        if (Mathf.Abs(offset) < 0.001f) return;
        Vector3 target = foot.position + Vector3.up * offset;
        float upperLen = Vector3.Distance(up.position, low.position);
        float lowerLen = Vector3.Distance(low.position, foot.position);
        Vector3 toTarget = target - up.position;
        float dist = Mathf.Clamp(toTarget.magnitude, 0.01f, upperLen + lowerLen - 0.001f);

        // زاوية الفخذ من قانون الجيب
        float cosA = Mathf.Clamp((upperLen * upperLen + dist * dist - lowerLen * lowerLen) / (2f * upperLen * dist), -1f, 1f);
        float a = Mathf.Acos(cosA) * Mathf.Rad2Deg;
        Vector3 axis = Vector3.Cross(toTarget.normalized, transform.right).normalized;
        if (axis.sqrMagnitude < 0.01f) axis = transform.right;
        up.rotation = Quaternion.AngleAxis(-a, axis) * Quaternion.FromToRotation(up.position - low.position, up.position - target) * up.rotation;
    }
}

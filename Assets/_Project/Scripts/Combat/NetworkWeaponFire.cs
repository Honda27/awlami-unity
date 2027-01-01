// NetworkWeaponFire.cs — مسار الطلقة السيرفر-سلطة:
//   العميل: CmdFire(origin, dir)  →  السيرفر: Raycast + HitboxRouter + IDamageable.ApplyDamage
//   →  ClientRpc RpcOnHit للدم والصوت بس.
// مفيش عميل بيكتب صحة حد. مفيش عميل بيقرر إصابة.
using Mirror;
using UnityEngine;

[RequireComponent(typeof(NetworkIdentity))]
public class NetworkWeaponFire : NetworkBehaviour
{
    [SerializeField] private LayerMask _hitMask;
    [SerializeField] private bool _debugRays = true;

    // ── التحقق على السيرفر (مافيش ثقة في العميل) ─────────────────────
    [Header("سيرفر-سلطة")]
    [SerializeField] private float _maxRange = 150f;       // ١٥٠م سقف المدى
    [SerializeField] private float _maxDamage = 25f;       // أعلى ضرر لطلقة واحدة في المشروع (Pistol)
    [SerializeField] private float _fireRate = 8f;         // ٨ طلقات/ث = 0.125 ث أقل فاصل
    [SerializeField] private float _maxOriginOffset = 3f;  // الأصل لازم يبقى قريب من اللاعب

    private double _lastShotAt;

    public int ShotsFired { get; private set; }
    public int ServerHits { get; private set; }

    private void Awake()
    {
        if (_hitMask == 0)
            _hitMask = LayerMask.GetMask("Player", "Bot", "Default");
    }

    /// <summary>بتتنادى من السلاح على العميل. مفيش ضرر هنا — كله رايح للسيرفر.</summary>
    public void Fire(Vector3 origin, Vector3 direction, float range, float amount, string weaponId, string attackerId)
    {
        ShotsFired++;
        if (isServer) { ServerResolve(origin, direction, range, amount, weaponId, attackerId); return; }
        CmdFire(origin, direction, range, amount, weaponId, attackerId);
    }

    [Command]
    private void CmdFire(Vector3 origin, Vector3 direction, float range, float amount, string weaponId, string attackerId)
    {
        if (!isServer) return;

        // ١) معدل النار: أي طلقة أسرع من 0.125 ث بترفض على السيرفر
        double now = NetworkTime.time;
        double minInterval = 1.0 / Mathf.Max(1f, _fireRate);
        if (_lastShotAt > 0 && now - _lastShotAt < minInterval * 0.9)
        {
            Debug.Log($"[NetFire] REJECT rate netId={netId} dt={(now - _lastShotAt):F3}s min={minInterval:F3}s");
            return;
        }
        _lastShotAt = now;

        // ٢) الأصل: لازم يبقى جنب اللاعب على السيرفر، مش في نص الخريطة
        Vector3 serverPos = transform.position;
        if ((origin - serverPos).sqrMagnitude > _maxOriginOffset * _maxOriginOffset)
        {
            Debug.Log($"[NetFire] REJECT origin netId={netId} dist={(origin - serverPos).magnitude:F1}m max={_maxOriginOffset}m");
            return;
        }

        // ٣) المدى والضرر: السيرفر بيقصّهم على قيمه هو، مش على اللي العميل بعته
        float safeRange = Mathf.Clamp(range, 0f, _maxRange);
        float safeAmount = Mathf.Clamp(amount, 0f, _maxDamage);

        ServerResolve(origin, direction, safeRange, safeAmount, weaponId, attackerId);
    }

    // السيرفر: هنا وبس بيتحسب الضرر
    private void ServerResolve(Vector3 origin, Vector3 direction, float range, float amount, string weaponId, string attackerId)
    {
        if (!isServer) return;
        if (_debugRays) Debug.DrawRay(origin, direction * range, Color.red, 0.5f);

        if (!Physics.Raycast(origin, direction, out RaycastHit hit, range, _hitMask))
        {
            RpcOnMiss(origin, origin + direction * range);
            return;
        }

        // مايضربش نفسه
        if (hit.collider.transform.IsChildOf(transform.root)) return;

        var router = HitboxRouter.Find(hit.collider);
        var info = new DamageInfo(amount, string.IsNullOrEmpty(attackerId) ? netId.ToString() : attackerId,
                                  weaponId, hit.point, hit.normal, router != null && router.IsHead(hit.collider));

        bool applied = false;
        if (router != null) applied = router.ApplyOnServer(info, hit.collider);
        else
        {
            var direct = hit.collider.GetComponentInParent<IDamageable>();
            if (direct != null && direct.IsAlive) { direct.ApplyDamage(info); applied = true; }
        }

        if (applied) ServerHits++;
        RpcOnHit(hit.point, hit.normal, applied);
        Debug.Log($"[NetFire] server hit={hit.collider.gameObject.name} applied={applied} amount={info.Amount} head={info.Headshot}");
    }

    [ClientRpc]
    private void RpcOnHit(Vector3 point, Vector3 normal, bool damaged)
    {
        // الدم والصوت على العميل بس — مفيش أرقام صحة هنا
        EventBus.WeaponFired(damaged ? "hit" : "surface");
    }

    [ClientRpc]
    private void RpcOnMiss(Vector3 from, Vector3 to)
    {
        if (_debugRays) Debug.DrawLine(from, to, Color.gray, 0.3f);
    }
}

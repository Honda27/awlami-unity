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
        ServerResolve(origin, direction, range, amount, weaponId, attackerId);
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

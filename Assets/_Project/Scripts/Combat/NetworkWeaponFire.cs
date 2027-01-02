// PATH: Assets/_Project/Scripts/Combat/NetworkWeaponFire.cs
// NetworkWeaponFire.cs — مسار الطلقة السيرفر-سلطة:
// العميل: CmdFire(origin, dir) → السيرفر: Raycast + HitboxRouter + IDamageable.ApplyDamage
// → ClientRpc RpcOnHit للدم والصوت بس.
// مفيش عميل بيكتب صحة حد. مفيش عميل بيقرر إصابة.
//
// إصلاح ٢ يناير:
//   • الضرر بقى بيتحسب من **المسافة** على السيرفر عن طريق `WeaponCatalog.DamageAt(spec, hit.distance)`.
//     قبل كده كان بياخد رقم جاهز من العميل، فتناقص الضرر كان مكتوب ومش شغال.
//   • `projectilesPerShot` بقى بيتقرا: الشوزن بيرمي ٨ طلقات في الضغطة.
//   • الانتشار (`spread`) بقى بيتطبّق على السيرفر كمان، مش على العميل بس.
//
// سطور التحقق: NFIRE_HIT · NFIRE_MISS · NFIRE_FALLOFF · NFIRE_PELLETS · NFIRE_REJECT

using Mirror;
using UnityEngine;

[RequireComponent(typeof(NetworkIdentity))]
public class NetworkWeaponFire : NetworkBehaviour
{
    [SerializeField] private LayerMask _hitMask;
    [SerializeField] private bool _debugRays = true;

    [Header("سيرفر-سلطة")]
    [SerializeField] private float _maxRange = 500f;
    [SerializeField] private float _maxDamage = 150f;
    [SerializeField] private float _fireRate = 8f;
    [SerializeField] private float _maxOriginOffset = 3f;
    [SerializeField] private int _maxProjectilesPerShot = 12;

    private double _lastShotAt;

    public int ShotsFired { get; private set; }
    public int ServerHits { get; private set; }

    // ── ذخيرة السيرفر (٢ يناير): السلاح MonoBehaviour فمفيش SyncVar فيه، فالعدد الرسمي هنا ──
    [Header("ذخيرة السيرفر")]
    [SyncVar(hook = nameof(OnServerAmmoChanged))] private int _serverAmmo = -1;   // ‎-1 = مش متظبط → السلوك القديم

    // ── المرفقات (٢ يناير): الحالة الرسمية هنا لأن WeaponBase مونوبيهيفيور ──
    [Header("المرفقات")]
    [SyncVar(hook = nameof(OnAttachmentsChanged))] private string _attachments = "";

    /// <summary>«slot:id;slot:id» — فاضي = مفيش مرفقات.</summary>
    public string Attachments => _attachments;

    [Server]
    public void ServerEquipAttachment(AttachmentSlot slot, string id, float recoilMul = 1f, float spreadMul = 1f, int magAdd = 0, float aimFov = 0f)
    {
        var spec = new AttachmentSpec { Slot = slot, Id = id, RecoilMul = recoilMul, SpreadMul = spreadMul, MagAdd = magAdd, AimFovSet = aimFov };
        ApplyAttachment(spec);
        _attachments = BuildCsv();
        Debug.Log($"ATTACH_SERVER netId={netId} slot={slot} id={id} csv={_attachments}");
    }

    [Server]
    public void ServerClearAttachment(AttachmentSlot slot)
    {
        var wa = GetComponent<WeaponAttachment>();
        if (wa != null) wa.Unmount(slot);
        _attachments = BuildCsv();
    }

    private string BuildCsv()
    {
        var wa = GetComponent<WeaponAttachment>();
        return wa != null ? wa.ToCsv() : _attachments;
    }

    private void ApplyAttachment(AttachmentSpec spec)
    {
        var wa = GetComponent<WeaponAttachment>();
        if (wa == null) { Debug.LogWarning($"ATTACH_SOCKET_MISS slot={spec.Slot} id={spec.Id} reason=no_component netId={netId}"); return; }
        if (!wa.Mount(spec)) return;          // السوكِت الغايب بيطبع سطره جوه Mount
    }

    private void OnAttachmentsChanged(string oldValue, string newValue)
    {
        if (isServer) return;
        Debug.Log($"ATTACH_SYNC netId={netId} csv={newValue}");
    }

    /// <summary>عدد الطلقات الرسمي. ‎-1 يعني السلاح ما بلّغش السيرفر لسه.</summary>
    public int ServerAmmo => _serverAmmo;
    public bool HasServerAmmo => _serverAmmo >= 0;

    [Server]
    public void ServerSetMag(int mag) => _serverAmmo = Mathf.Max(0, mag);

    /// <summary>سحب طلقة على السيرفر. لو العدد مش متظبط بيرجع true عشان السلوك القديم ما يتغيّرش.</summary>
    [Server]
    public bool ServerConsumeRound()
    {
        if (_serverAmmo < 0) return true;
        if (_serverAmmo <= 0) return false;
        _serverAmmo--;
        return true;
    }

    private void OnServerAmmoChanged(int oldValue, int newValue)
    {
        if (isServer) return;
        var w = GetComponent<WeaponBase>();
        if (w != null) w.SyncAmmoFromServer(newValue);
    }

    private void Awake()
    {
        if (_hitMask == 0) _hitMask = LayerMask.GetMask("Player", "Bot", "Default");
    }

    /// <summary>بتتنادى من السلاح. مفيش ضرر هنا — كله رايح للسيرفر.</summary>
    public void Fire(Vector3 origin, Vector3 direction, float range, float amount,
                     string weaponId, string attackerId, int projectiles = 1, float spread = 0f)
    {
        ShotsFired++;
        if (isServer)
        {
            if (!ServerConsumeRound()) { RpcAmmoEmpty(); return; }
            ServerResolve(origin, direction, range, amount, weaponId, attackerId, projectiles, spread);
            return;
        }
        CmdFire(origin, direction, range, amount, weaponId, attackerId, projectiles, spread);
    }

    [Command]
    private void CmdFire(Vector3 origin, Vector3 direction, float range, float amount,
                         string weaponId, string attackerId, int projectiles, float spread)
    {
        if (!isServer) return;

        // 2027-01-02: فحصين قبل التنفيذ — معدل النار والضرر. اللي يفشل بيترفض قبل أي أثر.
        if (!ServerValidation.ValidateFireRate(connectionToClient, weaponId)) return;
        if (!ServerValidation.ValidateDamage(connectionToClient, weaponId, amount)) return;
        if (!ServerValidation.ValidateAmmo(connectionToClient, weaponId)) return;
        if (!ServerConsumeRound()) { RpcAmmoEmpty(); return; }

        double now = NetworkTime.time;
        double minInterval = 1.0 / Mathf.Max(1f, _fireRate);
        if (_lastShotAt > 0 && now - _lastShotAt < minInterval * 0.9)
        {
            Debug.Log($"NFIRE_REJECT reason=rate netId={netId} dt={(now - _lastShotAt):F3}s");
            return;
        }
        _lastShotAt = now;

        Vector3 serverPos = transform.position;
        if ((origin - serverPos).sqrMagnitude > _maxOriginOffset * _maxOriginOffset)
        {
            Debug.Log($"NFIRE_REJECT reason=origin netId={netId} dist={(origin - serverPos).magnitude:F1}m");
            return;
        }

        float safeRange = Mathf.Clamp(range, 0f, _maxRange);
        float safeAmount = Mathf.Clamp(amount, 0f, _maxDamage);
        int safePellets = Mathf.Clamp(projectiles, 1, _maxProjectilesPerShot);
        float safeSpread = Mathf.Clamp(spread, 0f, 30f);

        ServerResolve(origin, direction, safeRange, safeAmount, weaponId, attackerId, safePellets, safeSpread);
    }

    // السيرفر: هنا وبس بيتحسب الضرر
    private void ServerResolve(Vector3 origin, Vector3 direction, float range, float amount,
                               string weaponId, string attackerId, int projectiles, float spread)
    {
        if (!isServer) return;

        var spec = WeaponCatalog.Get(weaponId);
        int hits = 0;
        int applied = 0;

        for (int p = 0; p < Mathf.Max(1, projectiles); p++)
        {
            Vector3 dir = ApplySpread(direction, spread);

            if (_debugRays) Debug.DrawRay(origin, dir * range, Color.red, 0.5f);

            if (!Physics.Raycast(origin, dir, out RaycastHit hit, range, _hitMask))
            {
                RpcOnMiss(origin, origin + dir * range);
                continue;
            }

            if (hit.collider.transform.IsChildOf(transform.root)) continue;
            hits++;

            // الضرر من المسافة — مش رقم جاهز من العميل
            float dealt = amount;
            if (spec != null)
            {
                dealt = WeaponCatalog.DamageAt(spec, hit.distance);
                if (p == 0)
                    Debug.Log($"NFIRE_FALLOFF weapon={weaponId} at={hit.distance:F1}m dmg={dealt:F1} base={spec.Damage:F0}");
            }

            var router = HitboxRouter.Find(hit.collider);
            var info = new DamageInfo(dealt, string.IsNullOrEmpty(attackerId) ? netId.ToString() : attackerId,
                weaponId, hit.point, hit.normal, router != null && router.IsHead(hit.collider));

            bool ok = false;
            if (router != null) ok = router.ApplyOnServer(info, hit.collider);
            else
            {
                var direct = hit.collider.GetComponentInParent<IDamageable>();
                if (direct != null && direct.IsAlive) { direct.ApplyDamage(info); ok = true; }
            }

            if (ok) applied++;
            RpcOnHit(hit.point, hit.normal, ok);
            Debug.Log($"NFIRE_HIT weapon={weaponId} pellet={p} target={hit.collider.gameObject.name} " +
                      $"dmg={dealt:F1} head={info.Headshot} applied={ok} dist={hit.distance:F1}m");
        }

        if (projectiles > 1)
            Debug.Log($"NFIRE_PELLETS weapon={weaponId} fired={projectiles} rays_hit={hits} applied={applied}");
        if (hits == 0) RpcOnMiss(origin, origin + direction * range);

        ServerHits += applied;
    }

    static Vector3 ApplySpread(Vector3 direction, float spreadDegrees)
    {
        if (spreadDegrees <= 0.01f) return direction;
        float half = spreadDegrees * 0.5f;
        float yaw = Random.Range(-half, half);
        float pitch = Random.Range(-half, half);
        return Quaternion.Euler(pitch, yaw, 0f) * direction;
    }

    [ClientRpc]
    private void RpcAmmoEmpty() { }

    [ClientRpc]
    private void RpcOnHit(Vector3 point, Vector3 normal, bool damaged)
    {
        Awlamy.Feel.ImpactFx.Spawn(point, normal, damaged);   // 2027-01-02
        EventBus.WeaponFired(damaged ? "hit" : "surface");
    }

    [ClientRpc]
    private void RpcOnMiss(Vector3 from, Vector3 to)
    {
        if (_debugRays) Debug.DrawLine(from, to, Color.gray, 0.3f);
    }
}

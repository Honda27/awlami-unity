// PATH: Assets/_Project/Scripts/Weapons/WeaponBase.cs
// أساس كل سلاح. إصلاح ٢ يناير: الحقول السبعة اللي كانت بتتحسب في الكتالوج ومحدش بيقراها بقت هنا،
// وعدد الطلقات في الضغطة بقى حقل، وتناقص الضرر بيتبعت بالمسافة مش برقم جاهز.
//
// اللي اتضاف:
//   Spread · RecoilKick · Automatic · AimFov · BarrelLength · PrimeMeters · EndMeters · ProjectilesPerShot
// وكلهم بيتطبّقوا من WeaponCatalog.Apply (شوف WEAPON-CATALOG-APPLY.md).
//
// سطور التحقق: WEAPON_CATALOG_APPLY · WEAPON_CATALOG_MISS · WEAPON_STATS_APPLIED

using UnityEngine;
using Mirror;

public abstract class WeaponBase : MonoBehaviour
{
    [Header("Stats")]
    public int Damage = 25;
    public float FireRate = 2f;
    public int MagSize = 12;
    public float ReloadTime = 1.5f;
    public float Range = 100f;

    [Header("Stats — كانت بتتحسب في الكتالوج ومحدش بيقراها")]
    [Tooltip("انتشار الطلقة بالدرجات. ٠ = دقيق تمامًا")]
    public float Spread = 0f;

    [Tooltip("ارتداد الكاميرا لكل طلقة")]
    public float RecoilKick = 0f;

    [Tooltip("يضرب لوحده طول ما الزرار ماسك")]
    public bool Automatic = false;

    [Tooltip("زاوية النظر وقت التصويب — ٠ = مفيش تصويب")]
    public float AimFov = 0f;

    [Tooltip("طول الماسورة — بيحدد مكان الطلقة من الجسم")]
    public float BarrelLength = 1f;

    [Tooltip("ضرر كامل لحد المسافة دي")]
    public float PrimeMeters = 0f;

    [Tooltip("أقل ضرر عند المسافة دي. ٠ = من غير تناقص")]
    public float EndMeters = 0f;

    [Tooltip("عدد الطلقات في الضغطة الواحدة — الشوزن ٨، الرصاصة العادية ١")]
    public int ProjectilesPerShot = 1;

    [Tooltip("معرّف السلاح في WeaponCatalog (akm · m416 · sniper …). سيب فاضي = أرقام مكتوبة بالإيد.")]
    public string catalogId = "";

    // ── أساس الإحصاءات (٢ يناير): المرفقات بتعدّل فوق الأساس ده مش فوق نفسه ──
    // BaseX = القيمة اللي اتظبطت في Init/الكتالوج. المرفق بيحسب من هنا كل مرة،
    // فتركيب مرفقين ورا بعض ما يضاعفش التأثير تراكميًا.
    [HideInInspector] public float BaseRecoilKick;
    [HideInInspector] public float BaseSpread;
    [HideInInspector] public int BaseMagSize = 1;

    [Tooltip("معرّف الذخيرة في ItemCatalog (ammo_556 · ammo_762 · ammo_9mm …). فاضي = إعادة التعبئة بلا خصم.")]
    public string AmmoId = "";

    [Header("References")]
    [SerializeField] protected Transform _firePoint;
    [SerializeField] protected ParticleSystem _muzzleFlash;

    protected NetworkWeaponFire _netFire;

    protected int _currentAmmo;
    protected float _nextFireTime;
    protected bool _isReloading;

    /// <summary>الرقم الرسمي من السيرفر لو موجود، وإلا المحلي.</summary>
    public int CurrentAmmo => (_netFire != null && _netFire.HasServerAmmo) ? _netFire.ServerAmmo : _currentAmmo;

    /// <summary>بيتنادى من SyncVar في NetworkWeaponFire على العميل.</summary>
    public void SyncAmmoFromServer(int serverAmmo)
    {
        if (serverAmmo < 0) return;
        _currentAmmo = serverAmmo;
        EventBus.AmmoChanged(_currentAmmo, MagSize);
    }
    public bool IsReloading => _isReloading;

    /// <summary>معرّف السلاح اللي السيرفر بيستخدمه للكتالوج — مش اسم الكلاس.</summary>
    public string CatalogId => !string.IsNullOrEmpty(catalogId) ? catalogId : GetType().Name;

    /// <summary>الضرر عند مسافة — من الكتالوج لو موجود، وإلا الرقم الثابت.</summary>
    public int DamageAtMeters(float meters)
    {
        var spec = WeaponCatalog.Get(CatalogId);
        if (spec != null) return Mathf.RoundToInt(WeaponCatalog.DamageAt(spec, meters));
        return Damage;
    }

    protected void FeelShot()
    {
        if (Awlamy.Feel.WeaponRecoil.Instance != null) Awlamy.Feel.WeaponRecoil.Instance.Kick();
        if (Awlamy.Feel.CombatAudio.Instance != null) Awlamy.Feel.CombatAudio.Instance.Shot();
        if (Awlamy.Feel.CameraImpulse.Instance != null) Awlamy.Feel.CameraImpulse.Instance.Shot();
    }

    /// <summary>بيبعث الطلقة للسيرفر. السيرفر هو اللي بيحسب الضرر من المسافة.</summary>
    protected bool TryNetworkFire(Vector3 origin, Vector3 direction)
    {
        FeelShot();
        if (_netFire == null) _netFire = GetComponent<NetworkWeaponFire>();
        if (_netFire == null) _netFire = GetComponentInParent<NetworkWeaponFire>();
        if (_netFire == null) return false;

        // الضرر المبعوت رقم احتياطي بس — السيرفر بيحسبه من الكتالوج والمسافة.
        _netFire.Fire(origin, direction, Range, Damage, CatalogId, null, ProjectilesPerShot, Spread);
        return true;
    }

    protected virtual void Start()
    {
        if (!string.IsNullOrEmpty(catalogId))
        {
            var spec = WeaponCatalog.Get(catalogId);
            if (spec != null)
            {
                WeaponCatalog.Apply(spec, this);
                Debug.Log($"WEAPON_CATALOG_APPLY id={catalogId} dmg={Damage} rate={FireRate:F2}/s mag={MagSize} " +
                          $"reload={ReloadTime:F2}s range={Range:F0}m proj={ProjectilesPerShot} " +
                          $"spread={Spread:F2} kick={RecoilKick:F3} auto={(Automatic ? 1 : 0)} source={spec.Source} object={name}");
            }
            else Debug.Log($"WEAPON_CATALOG_MISS id={catalogId} object={name}");
        }
        _currentAmmo = MagSize;
        BaseRecoilKick = RecoilKick;
        BaseSpread = Spread;
        BaseMagSize = MagSize;
        if (_netFire == null) _netFire = GetComponent<NetworkWeaponFire>();
        if (_netFire != null && NetworkServer.active) _netFire.ServerSetMag(MagSize);
    }

    public virtual void TryShoot()
    {
        if (_isReloading) return;
        if (_currentAmmo <= 0) { StartReload(); return; }
        if (Time.time < _nextFireTime) return;

        _nextFireTime = Time.time + 1f / Mathf.Max(0.01f, FireRate);
        _currentAmmo--;

        Shoot();

        // 2027-01-02: الفلاش كان null على كل سلاح — بنبنيه أول مرة
        if (_muzzleFlash == null)
            _muzzleFlash = Awlamy.Feel.MuzzleFlashFx.Build(_firePoint != null ? _firePoint : transform);

        if (_muzzleFlash != null) _muzzleFlash.Play();
        EventBus.AmmoChanged(_currentAmmo, MagSize);
    }

    /// <summary>بيرمي طلقة مع الانتشار. بيستخدمها السلاح بدل ما يرمي ray واحدة.</summary>
    protected Vector3 ApplySpread(Vector3 direction)
    {
        if (Spread <= 0.01f) return direction;
        float half = Spread * 0.5f * Mathf.Deg2Rad;
        float yaw = Random.Range(-half, half);
        float pitch = Random.Range(-half, half);
        var rot = Quaternion.Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f);
        return rot * direction;
    }

    protected abstract void Shoot();

    public virtual void StartReload()
    {
        if (_isReloading || _currentAmmo == MagSize) return;
        StartCoroutine(ReloadRoutine());
    }

    private System.Collections.IEnumerator ReloadRoutine()
    {
        _isReloading = true;
        yield return new WaitForSeconds(ReloadTime);
        // ٢ يناير: التعبئة كانت بتملى المخزن من الهوا — مفيش خصم من الجرد.
        int fill = MagSize;
        if (!string.IsNullOrEmpty(AmmoId) && NetworkServer.active)
        {
            var inv = GetComponentInParent<Awlamy.Loot.PlayerInventory>();
            if (inv != null)
            {
                int have = inv.ServerCountOf(AmmoId);
                fill = Mathf.Min(MagSize, have);
                if (fill > 0) inv.ServerRemove(AmmoId, fill);
                Debug.Log($"RELOAD_AMMO id={AmmoId} have={have} took={fill} mag={MagSize} object={name}");
            }
            else Debug.Log($"RELOAD_AMMO_SKIP id={AmmoId} reason=no_inventory object={name}");
        }
        else if (string.IsNullOrEmpty(AmmoId)) Debug.Log($"RELOAD_AMMO_SKIP reason=no_ammo_id object={name}");
        _currentAmmo = fill;
        BaseRecoilKick = RecoilKick;
        BaseSpread = Spread;
        BaseMagSize = MagSize;
        _isReloading = false;
        EventBus.AmmoChanged(_currentAmmo, MagSize);
    }
}

using UnityEngine;

public abstract class WeaponBase : MonoBehaviour
{
    [Header("Stats")]
    public int Damage = 25;
    public float FireRate = 2f;
    public int MagSize = 12;
    public float ReloadTime = 1.5f;
    public float Range = 100f;

    [Tooltip("معرّف السلاح في WeaponCatalog (akm · m416 · sniper …). سيب فاضي = أرقام مكتوبة بالإيد.")]
    public string catalogId = "";

    [Header("References")]
    [SerializeField] protected Transform _firePoint;
    [SerializeField] protected ParticleSystem _muzzleFlash;

    // ١-١: مسار الطلقة السيرفر-سلطة. لو فيه NetworkWeaponFire على نفس الكائن، الطلقة بتروح للسيرفر
    // وهو اللي بيحسب الضرر — العميل مابيكتبش صحة حد.
    protected NetworkWeaponFire _netFire;
    // الإحساس: ارتداد + صوت إطلاق (بيتنادوا من نفس المكان اللي الطلقة بتخرج منه)
    protected void FeelShot()
    {
        if (Awlamy.Feel.WeaponRecoil.Instance != null) Awlamy.Feel.WeaponRecoil.Instance.Kick();
        if (Awlamy.Feel.CombatAudio.Instance != null) Awlamy.Feel.CombatAudio.Instance.Shot();
        if (Awlamy.Feel.CameraImpulse.Instance != null) Awlamy.Feel.CameraImpulse.Instance.Shot();
    }

    protected bool TryNetworkFire(Vector3 origin, Vector3 direction)
    {
        FeelShot();
        if (_netFire == null) _netFire = GetComponent<NetworkWeaponFire>();
        if (_netFire == null) _netFire = GetComponentInParent<NetworkWeaponFire>();
        if (_netFire == null) return false;
        _netFire.Fire(origin, direction, Range, Damage, GetType().Name, null);
        return true;
    }

    protected int _currentAmmo;
    protected float _nextFireTime;
    protected bool _isReloading;

    public int CurrentAmmo => _currentAmmo;
    public bool IsReloading => _isReloading;

    protected virtual void Start()
    {
        // الكتالوج بيطبّق من الحقل الصريح catalogId — مش من الاسم.
        // لازم قبل _currentAmmo عشان المخزن ياخد رقم الكتالوج.
        if (!string.IsNullOrEmpty(catalogId))
        {
            var spec = WeaponCatalog.Get(catalogId);
            if (spec != null)
            {
                WeaponCatalog.Apply(spec, this);
                Debug.Log($"WEAPON_CATALOG_APPLY id={catalogId} dmg={Damage} rate={FireRate:F2}/s mag={MagSize} " +
                          $"reload={ReloadTime:F2}s range={Range:F0}m source={spec.Source} object={name}");
            }
            else Debug.Log($"WEAPON_CATALOG_MISS id={catalogId} object={name}");
        }
        _currentAmmo = MagSize;
    }

    public virtual void TryShoot()
    {
        if (_isReloading) return;
        if (_currentAmmo <= 0) { StartReload(); return; }
        if (Time.time < _nextFireTime) return;

        _nextFireTime = Time.time + 1f / FireRate;
        _currentAmmo--;

        Shoot();

        if (_muzzleFlash != null)
            _muzzleFlash.Play();

        EventBus.AmmoChanged(_currentAmmo, MagSize);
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
        _currentAmmo = MagSize;
        _isReloading = false;
        EventBus.AmmoChanged(_currentAmmo, MagSize);
    }
}
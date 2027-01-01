// PATH: Assets/_Project/Scripts/Weapons/WeaponFromCatalog.cs
// بيتحقق منه: كل بريفاب سلاح بياخد أرقامه من الكتالوج بمعرّفه، واللوج بيطبع القيم الفعلية بعد التطبيق.
using UnityEngine;

/// <summary>
/// بيربط مكوّن السلاح بمعرّف في WeaponCatalog.
/// مهم: التنفيذ بعد Start بتاع السلاح ([DefaultExecutionOrder(100)]) — لأن RifleWeapon وSniperWeapon
/// بيظبطوا أرقامهم في Start()، فلو طبقنا قبلهم بيرجعوا يكتبوا فوقها.
/// سطور التحقق: WEAPON_CATALOG_APPLY · WEAPON_CATALOG_MISS
/// </summary>
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public class WeaponFromCatalog : MonoBehaviour
{
    [Tooltip("معرّف السلاح في WeaponCatalog — akm · m416 · scarl · g36c · qbz95 · ace32 · beryl · mutant · ar · smg · pistol · sniper")]
    [SerializeField] private string _id = "";

    [Tooltip("يطبّق كل ثانية؟ سيبها مقفولة — التطبيق مرة واحدة بعد Start كفاية")]
    [SerializeField] private bool _keepApplied = false;

    public string Id => _id;

    private void Start() { Apply(); }

    private void Update()
    {
        if (_keepApplied) Apply();
    }

    public void Apply()
    {
        // لو المكوّن سايب فاضي، ناخد معرّف السلاح نفسه (WeaponBase.catalogId) — مصدر واحد للحقيقة
        var weapon0 = GetComponent<WeaponBase>();
        string id = string.IsNullOrEmpty(_id) ? (weapon0 != null ? weapon0.catalogId : "") : _id;
        if (string.IsNullOrEmpty(id))
        {
            Debug.Log($"WEAPON_CATALOG_MISS id=(فاضي) reason=no_id object={name}");
            return;
        }

        var spec = WeaponCatalog.Get(id);
        if (spec == null)
        {
            Debug.Log($"WEAPON_CATALOG_MISS id={id} object={name}");
            return;
        }

        var weapon = weapon0;
        if (weapon == null)
        {
            Debug.Log($"WEAPON_CATALOG_MISS id={id} reason=no_weaponbase object={name}");
            return;
        }

        WeaponCatalog.Apply(spec, weapon);
        Debug.Log($"WEAPON_CATALOG_APPLY id={id} dmg={weapon.Damage} rate={weapon.FireRate:F2}/s " +
                  $"mag={weapon.MagSize} reload={weapon.ReloadTime:F2}s range={weapon.Range:F0}m source={spec.Source}");
    }
}

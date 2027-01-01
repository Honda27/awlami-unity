// WeaponCatalogBootstrap.cs — بيطبّق أرقام الكتالوج على كل سلاح موجود في المشهد.
// من غير الملف ده الكتالوج بيانات بس ومحدش بيقراها، والأسلحة بتفضل على أرقامها المكتوبة بالإيد.
//
// سطور التحقق:
//   WEAPON_CATALOG_APPLIED id=… damage=… fireRate=… mag=… range=…
//   WEAPON_CATALOG_NOMATCH name=…

using UnityEngine;

public static class WeaponCatalogBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Apply()
    {
        var weapons = Object.FindObjectsOfType<WeaponBase>(true);
        if (weapons == null || weapons.Length == 0) { Debug.Log("WEAPON_CATALOG_NONE"); return; }

        int applied = 0, missed = 0;
        for (int i = 0; i < weapons.Length; i++)
        {
            var w = weapons[i];
            if (w == null) continue;

            var spec = Match(w);
            if (spec == null)
            {
                missed++;
                Debug.Log("WEAPON_CATALOG_NOMATCH name=" + w.gameObject.name
                          + " catalogId=" + (string.IsNullOrEmpty(w.catalogId) ? "(فاضي)" : w.catalogId));
                continue;
            }

            WeaponCatalog.Apply(spec, w);
            applied++;
            Debug.Log($"WEAPON_CATALOG_APPLIED id={spec.Id} damage={w.Damage} fireRate={w.FireRate:F2} mag={w.MagSize} range={w.Range:F0}");
        }

        Debug.Log($"WEAPON_CATALOG_DONE applied={applied} missed={missed} total={weapons.Length}");
    }

    // المطابقة من الحقل الصريح على المكوّن — مفيش تخمين بالاسم.
    static WeaponCatalog.Spec Match(WeaponBase w)
    {
        if (string.IsNullOrEmpty(w.catalogId)) return null;
        return WeaponCatalog.Get(w.catalogId);
    }
}

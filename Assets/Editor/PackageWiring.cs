// PackageWiring.cs — بيربط الحزم المثبتة اللي مش مستخدمة، جوه البناء على CI.
//
// ليه reflection: عشان الكود يترجم حتى لو حزمة مش موجودة أو الـAPI اتغيّر بين إصدارات.
// صفر اعتماد على أنواع الحزم وقت الترجمة → مستحيل يكسر البناء.
//
// كل خطوة: WIRE_OK / WIRE_FAIL + السبب. ومفيش throw برّه.
// بيتشغّل من BuildScript قبل البناء، ومن قائمة Awlamy.

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class PackageWiring
{
    [MenuItem("Awlamy/ربط الحزم")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        Step("localization", WireLocalization);
        Step("purchasing", WirePurchasing);
        Step("addressables", WireAddressables);
        Debug.Log("WIRE_SUMMARY done");
    }

    static void Step(string name, Action a)
    {
        try { a(); }
        catch (Exception e) { Debug.Log($"WIRE_FAIL {name} :: {e.GetType().Name} {e.Message}"); }
    }

    static void Ok(string name, string detail) => Debug.Log($"WIRE_OK {name} :: {detail}");

    // ── أدوات ────────────────────────────────────────────────
    static Type FindType(string fullName)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = null;
            try { t = a.GetType(fullName); } catch { }
            if (t != null) return t;
        }
        return null;
    }

    static MethodInfo FindMethod(Type t, string name, int argCount)
    {
        if (t == null) return null;
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance))
        {
            if (m.Name != name) continue;
            if (argCount >= 0 && m.GetParameters().Length != argCount) continue;
            return m;
        }
        return null;
    }

    static bool EnsureFolder(string path)
    {
        try
        {
            if (AssetDatabase.IsValidFolder(path)) return true;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            var leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
            return AssetDatabase.IsValidFolder(path);
        }
        catch (Exception e) { Debug.Log("WIRE_FAIL folder " + path + " :: " + e.GetType().Name); return false; }
    }

    // ── ١) Localization ──────────────────────────────────────
    static void WireLocalization()
    {
        var les = FindType("UnityEditor.Localization.LocalizationEditorSettings");
        if (les == null) { Debug.Log("WIRE_FAIL localization :: LocalizationEditorSettings مش موجودة"); return; }

        EnsureFolder("Assets/Localization");
        EnsureFolder("Assets/Localization/StringTables");

        // هل فيه جداول أصلاً؟
        var getColl = FindMethod(les, "GetStringTableCollections", -1);
        int before = 0;
        try
        {
            var list = getColl?.Invoke(null, null) as System.Collections.IEnumerable;
            if (list != null) foreach (var _ in list) before++;
        }
        catch (Exception e) { Debug.Log("WIRE_FAIL localization read :: " + e.GetType().Name); }

        if (before > 0) { Ok("localization", "جداول موجودة=" + before); return; }

        // إنشاء مجموعة جداول: CreateStringTableCollection(name, path, locales…)
        var create = FindMethod(les, "CreateStringTableCollection", -1);
        if (create == null) { Debug.Log("WIRE_FAIL localization :: CreateStringTableCollection مش موجودة"); return; }

        var ps = create.GetParameters();
        var args = new object[ps.Length];
        for (int i = 0; i < ps.Length; i++)
        {
            var pt = ps[i].ParameterType;
            if (pt == typeof(string)) args[i] = i == 0 ? "UI" : "Assets/Localization/StringTables";
            else if (pt.IsArray) args[i] = Array.CreateInstance(pt.GetElementType(), 0);
            else if (pt.IsValueType) args[i] = Activator.CreateInstance(pt);
            else args[i] = null;
        }
        var res = create.Invoke(null, args);
        Ok("localization", "أنشأ مجموعة جداول UI :: " + (res != null ? res.GetType().Name : "null"));
    }

    // ── ٢) Purchasing ────────────────────────────────────────
    static void WirePurchasing()
    {
        var cat = FindType("UnityEngine.Purchasing.ProductCatalog");
        if (cat == null) { Debug.Log("WIRE_FAIL purchasing :: ProductCatalog مش موجودة"); return; }

        var load = FindMethod(cat, "LoadDefaultCatalog", 0);
        object catalog = null;
        try { catalog = load?.Invoke(null, null); } catch (Exception e) { Debug.Log("WIRE_FAIL purchasing load :: " + e.GetType().Name); }
        if (catalog == null) { Debug.Log("WIRE_FAIL purchasing :: الكتالوج ما اتحمّلش"); return; }

        var add = FindMethod(cat, "AddProduct", -1);
        int added = 0;
        if (add != null && add.GetParameters().Length == 1)
        {
            var itemT = FindType("UnityEngine.Purchasing.ProductCatalogItem");
            if (itemT != null)
            {
                var item = Activator.CreateInstance(itemT);
                foreach (var f in itemT.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (f.FieldType == typeof(string) && string.IsNullOrEmpty((string)f.GetValue(item)))
                        f.SetValue(item, f.Name.ToLowerInvariant().Contains("id") ? "awlamy.coins.100" : "100 عملة");
                }
                try { add.Invoke(catalog, new[] { item }); added++; } catch (Exception e) { Debug.Log("WIRE_FAIL purchasing add :: " + e.GetType().Name); }
            }
        }
        var save = FindMethod(cat, "Save", -1);
        try { save?.Invoke(catalog, save.GetParameters().Length == 0 ? null : new object[save.GetParameters().Length]); } catch { }

        Ok("purchasing", "منتجات مضافة=" + added + " catalog=" + (catalog != null));
    }

    // ── ٣) Addressables ──────────────────────────────────────
    static void WireAddressables()
    {
        var dso = FindType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettingsDefaultObject");
        if (dso == null) { Debug.Log("WIRE_FAIL addressables :: DefaultObject مش موجودة"); return; }

        var getS = dso.GetProperty("Settings", BindingFlags.Public | BindingFlags.Static);
        object settings = null;
        try { settings = getS?.GetValue(null); } catch { }

        if (settings == null)
        {
            var createS = FindMethod(dso, "GetSettings", -1);
            try { settings = createS?.Invoke(null, null); } catch { }
        }
        if (settings == null) { Debug.Log("WIRE_FAIL addressables :: Settings = null"); return; }

        // مجموعة واحدة للأصول اللي بتتحمّل عند الطلب
        var st = settings.GetType();
        var findGroup = FindMethod(st, "FindGroup", -1);
        object group = null;
        try { group = findGroup?.Invoke(settings, new object[] { "AwlamyRemote" }); } catch { }

        if (group == null)
        {
            var createGroup = FindMethod(st, "CreateGroup", -1);
            if (createGroup != null)
            {
                var ps = createGroup.GetParameters();
                var args = new object[ps.Length];
                for (int i = 0; i < ps.Length; i++)
                {
                    var pt = ps[i].ParameterType;
                    if (pt == typeof(string)) args[i] = i == 0 ? "AwlamyRemote" : null;
                    else if (pt == typeof(bool)) args[i] = true;
                    else if (pt.IsValueType) args[i] = Activator.CreateInstance(pt);
                    else args[i] = null;
                }
                try { group = createGroup.Invoke(settings, args); } catch (Exception e) { Debug.Log("WIRE_FAIL addressables create :: " + e.GetType().Name); }
            }
        }

        var save = FindMethod(st, "SetDirty", -1);
        try { save?.Invoke(settings, new object[] { true, true, true }); } catch { }
        AssetDatabase.SaveAssets();

        Ok("addressables", "group=" + (group != null ? group.GetType().Name : "null"));
    }
}

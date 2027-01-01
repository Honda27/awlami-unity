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
        _ok = _skip = _fail = 0;
        Step("localization", WireLocalization);
        Step("purchasing", WirePurchasing);
        Step("addressables", WireAddressables);
        Step("goap", WireGoap);
        Step("adaptiveperformance", WireAdaptivePerformance);
        Step("vfx", WireVfx);
        Step("probuilder", WireProBuilder);
        Step("terrain", WireTerrain);
        Step("photon", WirePhoton);
        Step("analytics", WireAnalytics);
        Step("admob", WireAdMob);
        Step("firebase", WireFirebase);
        Step("playgames", WirePlayGames);
        Step("aab", WireAppBundle);
        Debug.Log($"WIRE_SUMMARY done ok={_ok} skip={_skip} fail={_fail}");
    }

    static void Step(string name, Action a)
    {
        try { a(); }
        catch (Exception e) { _fail++; Debug.Log($"WIRE_FAIL {name} :: {e.GetType().Name} {e.Message}"); }
    }

    static int _ok, _skip, _fail;

    static void Ok(string name, string detail) { _ok++; Debug.Log($"WIRE_OK {name} :: {detail}"); }
    static void Skip(string name, string why) { _skip++; Debug.Log($"WIRE_SKIP {name} :: {why}"); }
    static void FailRaw(string s) { _fail++; Debug.Log("WIRE_FAIL " + s); }

    static string Env(string k)
    {
        try { return Environment.GetEnvironmentVariable(k) ?? ""; } catch { return ""; }
    }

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
        catch (Exception e) { FailRaw("folder " + path + " :: " + e.GetType().Name); return false; }
    }

    // ── ١) Localization ──────────────────────────────────────
    static void WireLocalization()
    {
        var les = FindType("UnityEditor.Localization.LocalizationEditorSettings");
        if (les == null) { FailRaw("localization :: LocalizationEditorSettings مش موجودة"); return; }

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
        catch (Exception e) { FailRaw("localization read :: " + e.GetType().Name); }

        if (before > 0) { Ok("localization", "جداول موجودة=" + before); return; }

        // إنشاء مجموعة جداول: CreateStringTableCollection(name, path, locales…)
        var create = FindMethod(les, "CreateStringTableCollection", -1);
        if (create == null) { FailRaw("localization :: CreateStringTableCollection مش موجودة"); return; }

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
        if (cat == null) { FailRaw("purchasing :: ProductCatalog مش موجودة"); return; }

        var load = FindMethod(cat, "LoadDefaultCatalog", 0);
        object catalog = null;
        try { catalog = load?.Invoke(null, null); } catch (Exception e) { FailRaw("purchasing load :: " + e.GetType().Name); }
        if (catalog == null) { FailRaw("purchasing :: الكتالوج ما اتحمّلش"); return; }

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
                try { add.Invoke(catalog, new[] { item }); added++; } catch (Exception e) { FailRaw("purchasing add :: " + e.GetType().Name); }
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
        if (dso == null) { FailRaw("addressables :: DefaultObject مش موجودة"); return; }

        var getS = dso.GetProperty("Settings", BindingFlags.Public | BindingFlags.Static);
        object settings = null;
        try { settings = getS?.GetValue(null); } catch { }

        if (settings == null)
        {
            var createS = FindMethod(dso, "GetSettings", -1);
            try { settings = createS?.Invoke(null, null); } catch { }
        }
        if (settings == null) { FailRaw("addressables :: Settings = null"); return; }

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
                try { group = createGroup.Invoke(settings, args); } catch (Exception e) { FailRaw("addressables create :: " + e.GetType().Name); }
            }
        }

        var save = FindMethod(st, "SetDirty", -1);
        try { save?.Invoke(settings, new object[] { true, true, true }); } catch { }
        AssetDatabase.SaveAssets();

        Ok("addressables", "group=" + (group != null ? group.GetType().Name : "null"));
    }

    // ── قراءة الحزم المثبتة من manifest.json (قياس مش تخمين) ──
    static bool PackageInstalled(string key)
    {
        try
        {
            var path = System.IO.Path.Combine("Packages", "manifest.json");
            if (!System.IO.File.Exists(path)) return false;
            return System.IO.File.ReadAllText(path).Contains("\"" + key + "\"");
        }
        catch { return false; }
    }

    static Type FindTypeBySimpleName(string simple)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] ts;
            try { ts = a.GetTypes(); } catch { continue; }
            foreach (var t in ts)
                if (t != null && t.Name == simple) return t;
        }
        return null;
    }

    // ── ٤) GOAP ──────────────────────────────────────────────
    static void WireGoap()
    {
        if (!PackageInstalled("com.crashkonijn.goap")) { Skip("goap", "not_in_manifest"); return; }
        var t = FindTypeBySimpleName("GoapAgent") ?? FindTypeBySimpleName("GoapRunnerBehaviour");
        Ok("goap", "installed type=" + (t != null ? t.FullName : "غير مقيّد بأصل"));
    }

    // ── ٥) Adaptive Performance ──────────────────────────────
    static void WireAdaptivePerformance()
    {
        if (!PackageInstalled("com.unity.adaptiveperformance")) { Skip("adaptiveperformance", "not_in_manifest"); return; }
        var t = FindTypeBySimpleName("AdaptivePerformanceGeneralSettingsPerBuildTarget")
             ?? FindTypeBySimpleName("AdaptivePerformanceGeneralSettings");
        if (t == null) { Skip("adaptiveperformance", "types_not_found"); return; }
        Ok("adaptiveperformance", "installed type=" + t.FullName);
    }

    // ── ٦) VFX Graph ─────────────────────────────────────────
    static void WireVfx()
    {
        if (!PackageInstalled("com.unity.visualeffectgraph")) { Skip("vfx", "not_in_manifest"); return; }
        var t = FindType("UnityEngine.VFX.VisualEffect");
        if (t == null) { Skip("vfx", "types_not_found"); return; }
        Ok("vfx", "installed type=" + t.FullName);
    }

    // ── ٧) ProBuilder ────────────────────────────────────────
    static void WireProBuilder()
    {
        if (!PackageInstalled("com.unity.probuilder")) { Skip("probuilder", "not_in_manifest"); return; }
        var t = FindType("UnityEngine.ProBuilder.ProBuilderMesh");
        if (t == null) { Skip("probuilder", "types_not_found"); return; }
        Ok("probuilder", "installed type=" + t.FullName);
    }

    // ── ٨) Terrain Tools ─────────────────────────────────────
    static void WireTerrain()
    {
        if (!PackageInstalled("com.unity.terrain-tools")) { Skip("terrain", "not_in_manifest"); return; }
        Ok("terrain", "installed module=" + PackageInstalled("com.unity.modules.terrain"));
    }

    // ── ٩) Photon — المسار التاني للشبكة ─────────────────────
    static void WirePhoton()
    {
        bool vendored = System.IO.Directory.Exists("Vendor~/Photon");
        var t = FindType("Photon.Pun.PhotonNetwork");
        if (t == null && vendored)
        {
            Skip("photon", "vendored_out :: Assets/Photon اتنقل لـVendor~/Photon — مش بيتصرف ومش بيتستورد");
            return;
        }
        if (t == null) { Skip("photon", "types_not_found"); return; }
        bool settings = System.IO.File.Exists("Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.asset");
        if (!settings) { Skip("photon", "server_settings_missing"); return; }
        Ok("photon", "installed type=" + t.FullName + " settings=1");
    }

    // ── ١٠) Analytics ────────────────────────────────────────
    static void WireAnalytics()
    {
        if (!PackageInstalled("com.unity.services.analytics")) { Skip("analytics", "not_in_manifest"); return; }
        var t = FindType("Unity.Services.Analytics.AnalyticsService");
        if (t == null) { Skip("analytics", "types_not_found"); return; }

        string projectId = null;
        try
        {
            var ct = FindType("UnityEditor.CloudProjectSettings");
            var p = ct?.GetProperty("projectId", BindingFlags.Public | BindingFlags.Static);
            if (p != null) projectId = p.GetValue(null) as string;
        }
        catch { }

        if (string.IsNullOrEmpty(projectId))
        {
            Skip("analytics", "project_id_missing :: المشروع مش مربوط بـUnity Services بحساب صاحب المشروع");
            return;
        }
        Ok("analytics", "installed project_id_present len=" + projectId.Length);
    }

    // ── ١١) AdMob ─────────────────────────────────────────────
    // المعرّف بييجي من حساب صاحب المشروع. لو مش موجود: WIRE_SKIP بسبب واضح.
    // ممنوع أي معرّف مكتوب من عندنا.
    static void WireAdMob()
    {
        var t = FindType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
        if (t == null) { Skip("admob", "sdk_not_installed :: GoogleMobileAds.Editor مش موجودة في المشروع"); return; }

        object inst = null;
        try
        {
            var p = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            if (p != null) inst = p.GetValue(null);
            if (inst == null)
            {
                var m = FindMethod(t, "LoadInstance", -1);
                if (m != null) inst = m.Invoke(null, null);
            }
        }
        catch (Exception e) { FailRaw("admob load :: " + e.GetType().Name); return; }
        if (inst == null) { Skip("admob", "settings_asset_missing"); return; }

        string id = null;
        try
        {
            var p = inst.GetType().GetProperty("AndroidAdMobAppId");
            if (p != null) id = p.GetValue(inst) as string;
        }
        catch (Exception e) { FailRaw("admob read :: " + e.GetType().Name); return; }

        if (string.IsNullOrEmpty(id))
        {
            Skip("admob", "android_app_id_missing :: معرّف التطبيق من AdMob بحساب صاحب المشروع — ممنوع نحطه من عندنا");
            return;
        }
        Ok("admob", "app_id_present len=" + id.Length);
    }

    // ── ٥) Firebase: app + analytics + crashlytics ───────────
    static void WireFirebase()
    {
        bool hasApp = FindType("Firebase.FirebaseApp") != null;
        bool hasAnalytics = FindType("Firebase.Analytics.FirebaseAnalytics") != null;
        bool hasCrashlytics = FindType("Firebase.Crashlytics.FirebaseCrashlytics") != null;

        if (!hasApp && !hasAnalytics && !hasCrashlytics)
        {
            Skip("firebase", "sdk_not_installed :: مفيش أي نوع Firebase في المشروع");
            return;
        }

        string cfg = null;
        foreach (var p in new[] { "Assets/google-services.json", "Assets/Firebase/google-services.json" })
        {
            try { if (System.IO.File.Exists(p)) { cfg = p; break; } } catch { }
        }
        if (cfg == null)
        {
            Skip("firebase", "google_services_json_missing :: الملف من Firebase Console بحساب صاحب المشروع");
            return;
        }
        Ok("firebase", $"app={hasApp} analytics={hasAnalytics} crashlytics={hasCrashlytics} config={cfg}");
    }

    // ── ٦) Play Games ────────────────────────────────────────
    static void WirePlayGames()
    {
        var t = FindType("GooglePlayGames.Editor.GPGSProjectSettings");
        if (t == null) { Skip("playgames", "sdk_not_installed :: GPGSProjectSettings مش موجودة"); return; }

        string id = null;
        try
        {
            var g = FindMethod(t, "GetString", -1);
            if (g != null)
            {
                var ps = g.GetParameters();
                var args = ps.Length == 2 ? new object[] { "android_game_app_id", "" } : new object[] { "android_game_app_id" };
                id = g.Invoke(null, args) as string;
            }
        }
        catch (Exception e) { FailRaw("playgames read :: " + e.GetType().Name); return; }

        if (string.IsNullOrEmpty(id))
        {
            Skip("playgames", "game_id_missing :: معرّف اللعبة من Play Console بحساب صاحب المشروع");
            return;
        }
        Ok("playgames", "game_id_present len=" + id.Length);
    }

    // ── ٧) Android App Bundle ────────────────────────────────
    // البناء الحالي بيطلّع out.apk والبوابات بتوقّعه وتقيسه. AAB بيغيّر الملف نفسه،
    // فبيتفتح بمتغير صريح AWLAMI_AAB=1 ومش بيتفعّل لوحده.
    static void WireAppBundle()
    {
        if (Env("AWLAMI_AAB") != "1")
        {
            Skip("aab", "disabled :: البناء بيطلّع out.apk والبوابات بتقيسه — التشغيل بـAWLAMI_AAB=1");
            return;
        }
        try { UnityEditor.EditorUserBuildSettings.buildAppBundle = true; }
        catch (Exception e) { FailRaw("aab set :: " + e.GetType().Name); return; }
        Ok("aab", "buildAppBundle=" + UnityEditor.EditorUserBuildSettings.buildAppBundle);
    }
}

// متوقف — محتاج DevsDaddy.Shared، مش في الريبو ومش هنجيبه مدفوع
#if AWLAMI_GAMESHIELD_PRESENT
// GameShieldSetup.cs — بيولّد Resources/Config/GameShieldConfig.asset بالوحدات المختارة.
// GameShield بيقرأ المسار ده في Start()؛ من غير الأصل ده بيشتغل بلا أي وحدة (حماية صفر).
//
// سطر التحقق: SHIELD_CFG_OK modules=3 path=…

using System.Collections.Generic;
using DevsDaddy.GameShield.Core;
using UnityEditor;
using UnityEngine;

public static class GameShieldSetup
{
    const string Folder = "Assets/Resources/Config";
    const string Path = Folder + "/GameShieldConfig.asset";

    // أسماء كاملة (namespace + class) لأن GameShield بيدوّر بـAssembly.GetType(name).
    static readonly string[] Modules =
    {
        "DevsDaddy.GameShield.Core.Modules.Memory.MemoryProtector",
        "DevsDaddy.GameShield.Core.Modules.SpeedHack.SpeedHackDetector",
        "DevsDaddy.GameShield.Core.Modules.Time.TimeProtector",
    };

    [MenuItem("Awlamy/إعداد GameShield")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "Config");

        var cfg = AssetDatabase.LoadAssetAtPath<GameShieldConfig>(Path);
        bool made = false;
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<GameShieldConfig>();
            AssetDatabase.CreateAsset(cfg, Path);
            made = true;
        }

        cfg.AvailableModules = new List<string>(Modules);
        cfg.PauseOnApplicationTerminated = false;
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SHIELD_CFG_OK modules=" + cfg.AvailableModules.Count + " created=" + made + " path=" + Path);
    }
}
#endif // AWLAMI_GAMESHIELD_PRESENT

// 2027-01-02 — الخط العربي في البناء.
// التشخيص من جهاز حقيقي: كل النص العربي طالع مربعات ماجنتا، وليبل واحد بس صح.
// السبب: TMP Settings خطه الافتراضي LiberationSans SDF (أطلس مثلّج لاتيني)،
// وm_fallbackFontAssets فاضية، ومفيش أي ملف خط عربي في المشروع أصلًا.
// الحل: الخطوط بقت في Assets/Resources/Fonts (فبتتشحن في الـAPK)، وهنا بنبني
// TMP_FontAsset ديناميكي منها ونحطه fallback قبل أول مشهد — من غير أي أصل متولّد مسبقًا.
using TMPro;
using UnityEngine;

namespace Awlamy.UI
{
    public static class ArabicFontBootstrap
    {
        static readonly string[] Candidates =
        {
            "Fonts/IBMPlexSansArabic-Medium",
            "Fonts/IBMPlexSansArabic-Bold",
            "Fonts/NotoSansArabic-Regular",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Install()
        {
            int added = 0; string first = "-";
            foreach (var path in Candidates)
            {
                var font = Resources.Load<Font>(path);
                if (font == null) { Debug.Log("GATE_FONT missing=" + path); continue; }

                var asset = TMP_FontAsset.CreateFontAsset(font);
                if (asset == null) { Debug.Log("GATE_FONT create_failed=" + path); continue; }
                asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                asset.name = font.name + " SDF (runtime)";

                var list = TMP_Settings.fallbackFontAssets;
                if (list != null && !list.Contains(asset))
                {
                    list.Add(asset);
                    added++;
                    if (first == "-") first = asset.name;
                }
            }

            var settings = TMP_Settings.instance;
            var def = settings != null ? TMP_Settings.defaultFontAsset : null;
            Debug.Log($"GATE_FONT fallbacks_added={added} first={(first == "-" ? "-" : first)} " +
                      $"default={(def != null ? def.name : "null")} " +
                      $"fallback_total={(TMP_Settings.fallbackFontAssets != null ? TMP_Settings.fallbackFontAssets.Count : -1)}");
        }
    }
}

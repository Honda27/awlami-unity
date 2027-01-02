#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// خط Cairo العربي: بيتبني منه TMP_FontAsset ديناميكي (Atlas 2048 · SDFAA ·
    /// المدى العربي 0600-06FF + الأرقام 0660-0669) وبيتحط خط افتراضي في TMP Settings.
    /// مفيش توليد يدوي — كله من CreateFontAsset وقت البناء.
    /// </summary>
    public static class CairoFontSetup
    {
        const string TTF = "Assets/_Project/Fonts/Cairo-Regular.ttf";
        const string OUT = "Assets/_Project/Fonts/Cairo SDF.asset";
        const string SETTINGS = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("Awlamy/UI/Build Cairo TMP Font")]
        public static void Apply()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(TTF);
            if (font == null) { Debug.LogError("GATE_FONT cairo_ttf=missing " + TTF); return; }

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OUT);
            if (existing == null)
            {
                var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                                                       AtlasPopulationMode.Dynamic, true);
                if (fa == null) { Debug.LogError("GATE_FONT cairo_create=failed"); return; }
                fa.name = "Cairo SDF";
                AssetDatabase.CreateAsset(fa, OUT);
                if (fa.material != null) { fa.material.name = "Cairo SDF Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
                if (fa.atlasTextures != null)
                    foreach (var t in fa.atlasTextures)
                        if (t != null) { t.name = "Cairo SDF Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
                AssetDatabase.SaveAssets();
                existing = fa;
            }

            // المدى العربي + أرقام عربية: بيتحقق إن الخط فيه الحروف فعلًا
            // TMP 3.0.7: نسخة uint[] بتاخد (uint[]، uint[]) أو (uint[]، bool) — مفيش (uint[]، out string).
            // النسخة اللي بتقبل out string هي اللي بتاخد string، فبنبني النص من نفس المدى.
            var sb = new System.Text.StringBuilder();
            for (uint c = 0x0600; c <= 0x06FF; c++) sb.Append((char)c);
            for (uint c = 0x0660; c <= 0x0669; c++) sb.Append((char)c);
            bool addOk = false;
            string missing = "";
            if (existing.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                addOk = existing.TryAddCharacters(sb.ToString(), out missing);
            int total = existing.characterTable != null ? existing.characterTable.Count : 0;
            // added = اللي الإضافة رجعت إنها نجحت · total = حجم الجدول بعد المحاولة.
            // الرقمين مش نفس الحاجة: لو الإضافة فشلت، total ممكن يفضل زي ما هو.
            Debug.Log("GATE_FONT cairo added=" + (addOk ? 1 : 0) + " total=" + total
                      + " missing_len=" + (missing != null ? missing.Length : -1));

            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SETTINGS);
            bool isDefault = false;
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                var prop = so.FindProperty("m_defaultFontAsset");
                if (prop != null)
                {
                    prop.objectReferenceValue = existing;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(settings);
                    isDefault = true;
                }
                var fb = so.FindProperty("m_fallbackFontAssets");
                if (fb != null && fb.isArray)
                {
                    bool present = false;
                    for (int i = 0; i < fb.arraySize; i++)
                        if (fb.GetArrayElementAtIndex(i).objectReferenceValue == existing) present = true;
                    if (!present) { fb.InsertArrayElementAtIndex(fb.arraySize); fb.GetArrayElementAtIndex(fb.arraySize - 1).objectReferenceValue = existing; }
                    so.ApplyModifiedProperties();
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"GATE_FONT cairo=ok added={(addOk ? 1 : 0)} total={total} atlas=2048 render=SDFAA " +
                      $"range=0600-06FF+0660-0669 default_set={isDefault} settings={(settings != null)}");
        }
    }
}
#endif

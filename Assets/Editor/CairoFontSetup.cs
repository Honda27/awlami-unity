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
        // ٢ يناير: العناوين بقت على Cairo Variable (اللي جه في حزمة الخطوط)،
        // ولو الأصل مش موجود بنرجع لـCairo-Regular بدل ما البوابة تفشل.
        const string TTF_VAR = "Assets/Resources/Fonts/Cairo-Variable.ttf";
        const string TTF_FALLBACK = "Assets/_Project/Fonts/Cairo-Regular.ttf";
        const string OUT = "Assets/_Project/Fonts/Cairo SDF.asset";
        const string SETTINGS = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("Awlamy/UI/Build Cairo TMP Font")]
        public static void Apply()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(TTF_VAR);
            string used = TTF_VAR;
            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<Font>(TTF_FALLBACK);
                used = TTF_FALLBACK;
                Debug.Log("GATE_FONT cairo_variable=missing fallback=" + TTF_FALLBACK);
            }
            if (font == null) { Debug.LogError("GATE_FONT cairo_ttf=missing " + TTF_VAR + " and " + TTF_FALLBACK); return; }
            Debug.Log("GATE_FONT cairo_source=" + used);

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OUT);
            // ٢ يناير: الأطلس ٢٠٤٨ كان بيمتلئ، فالإضافة بترجع صفر و١٥٣ حرف عربي مش موجود.
            // ٤٠٩٦ بيسع المدى العربي كامل + أشكال العرض اللي RTLTMPro بيحوّل ليها.
            const int ATLAS = 4096;
            bool tooSmall = existing != null && (existing.atlasWidth < ATLAS || existing.atlasHeight < ATLAS);
            if (existing == null || tooSmall)
            {
                if (tooSmall) Debug.Log("GATE_FONT cairo_rebuild_atlas old=" + existing.atlasWidth + "x" + existing.atlasHeight);
                var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, ATLAS, ATLAS,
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
            // ٢ يناير: المدى كان ٠٦٠٠-٠٦FF + الأرقام بس. RTLTMPro بيحوّل العربي لأشكال عرض
            // (FB50-FDFF · FE70-FEFF)، ومن غيرها الحروف بتطلع مربعات حتى لو الخط فيه العربي الأساسي.
            var sb = new System.Text.StringBuilder();
            for (uint c = 0x0600; c <= 0x06FF; c++) sb.Append((char)c);   // عربي + تشكيل + أرقام عربية
            for (uint c = 0x0750; c <= 0x077F; c++) sb.Append((char)c);   // Arabic Supplement
            for (uint c = 0xFB50; c <= 0xFDFF; c++) sb.Append((char)c);   // Presentation Forms-A
            for (uint c = 0xFE70; c <= 0xFEFF; c++) sb.Append((char)c);   // Presentation Forms-B
            int requested = sb.Length;
            bool addOk = false;
            string missing = "";
            if (existing.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                addOk = existing.TryAddCharacters(sb.ToString(), out missing);
            int total = existing.characterTable != null ? existing.characterTable.Count : 0;
            int missingLen = missing != null ? missing.Length : -1;
            // السطر ده كان بيطبع cairo=ok وهو فاشل (added=0 · missing=153) — الكلمة كانت مكتوبة
            // بالإيد في النص مش ناتجة من القياس. بقى ok مشتق من الشرط، ولو فشل البناء بيقف.
            bool ok = addOk && missingLen == 0 && total > 0;
            Debug.Log("GATE_FONT cairo added=" + (addOk ? 1 : 0) + " total=" + total
                      + " requested=" + requested + " missing_len=" + missingLen + " ok=" + (ok ? 1 : 0));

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
            Debug.Log($"GATE_FONT cairo_final added={(addOk ? 1 : 0)} total={total} atlas=" + ATLAS +
                      " render=SDFAA range=0600-06FF+0750-077F+FB50-FDFF+FE70-FEFF missing_len=" + missingLen +
                      " default_set=" + isDefault + " settings=" + (settings != null));
            // ٢ يناير (أمر المالك): البوابة تفشل لو حرف واحد ناقص. قبل كده كانت بتطبع ok وهي فاشلة،
            // والبناء عدّى بـ١٥٣ حرف عربي ناقص وخرج APK بنصوص مربعة.
            if (!ok)
                throw new UnityEditor.Build.BuildFailedException(
                    "GATE_FONT_FAIL missing=" + missingLen + " total=" + total + " requested=" + requested +
                    " — الخط مش هيطبع العربي، والبناء مرفوض");
        }
    }
}
#endif

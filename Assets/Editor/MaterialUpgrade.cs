#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// بيحوّل أي مادة على شيدر Standard (Built-in) لـURP/Lit — الـStandard تحت URP بيطلع
    /// ماجنتا (شيدر مش موجود). بينقل الخريطة واللون واللمعان والمعدن والـnormal،
    /// وبيسيب أي مادة على شيدر تاني زي ما هي. بيطبع الأرقام عشان تتقاس مش تتخمّن.
    /// </summary>
    public static class MaterialUpgrade
    {
        const string URP_LIT = "Universal Render Pipeline/Lit";

        [MenuItem("Awlamy/Rendering/Upgrade Standard Materials to URP Lit")]
        public static void UpgradeAll()
        {
            var lit = Shader.Find(URP_LIT);
            if (lit == null) { Debug.LogError("[MaterialUpgrade] URP Lit مش موجود"); return; }

            int scanned = 0, converted = 0, already = 0, skipped = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                scanned++;

                var sh = mat.shader;
                if (sh == null) { skipped++; continue; }
                if (sh.name == "Universal Render Pipeline/Lit" || sh.name.StartsWith("Universal Render Pipeline/")) { already++; continue; }
                if (sh.name != "Standard") { skipped++; continue; }

                var tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                var col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                var bump = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                var metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
                var gloss = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f;
                var mode = mat.HasProperty("_Mode") ? mat.GetFloat("_Mode") : 0f;

                mat.shader = lit;
                if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (bump != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", bump);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", gloss);
                // وضع الشفافية: ٢ = Fade · ٣ = Transparent في Standard
                if (mode >= 2f && mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
                EditorUtility.SetDirty(mat);
                converted++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[MaterialUpgrade] scanned={scanned} converted={converted} urp_already={already} skipped={skipped} shader={URP_LIT}");
        }
    }
}
#endif

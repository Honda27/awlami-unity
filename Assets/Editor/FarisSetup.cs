#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// شخصية فارِس (FARIS_tex20): بتظبط الاستيراد وقت البناء قبل ما الـAPK يتعمل.
    /// القواعد: مقياس ١ وحدة = ١ متر · التكستشرات جنب الـFBX (يونتي بيربطها بالاسم) ·
    /// مادة البادج M_AwlamyBadge = Cutout + Alpha Clipping · أي مادة تانية Opaque.
    /// المواد جوه الـFBX (embedded) فبتتظبط في مكانها وبتتحفظ مع المكتبة — مفيش .mat خارجي
    /// بيتضاف للمشروع، ومفيش أي ربط باللاعب هنا.
    /// </summary>
    public static class FarisSetup
    {
        const string DIR = "Assets/_Project/Characters/FARIS";
        const string FBX = DIR + "/FARIS_tex31.fbx";
        const string BADGE_TEX = DIR + "/awlamy_badge.png";
        const string URP_LIT = "Universal Render Pipeline/Lit";
        const string BADGE_MAT = "M_AwlamyBadge";

        [MenuItem("Awlamy/Characters/Apply FARIS Import Settings")]
        public static void Apply()
        {
            if (!File.Exists(FBX)) { Debug.Log("GATE_FARIS missing=" + FBX); return; }

            // ١) مقياس الموديل: ١ متر
            var mi = AssetImporter.GetAtPath(FBX) as ModelImporter;
            bool scaleChanged = false;
            if (mi != null && (!Mathf.Approximately(mi.globalScale, 1f) || !mi.useFileScale))
            {
                mi.globalScale = 1f;
                mi.useFileScale = true;
                scaleChanged = true;
                mi.SaveAndReimport();
            }

            // ٢) تكستشر البادج: شفافية
            var ti = AssetImporter.GetAtPath(BADGE_TEX) as TextureImporter;
            if (ti != null && !ti.alphaIsTransparency)
            {
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }

            // ٣) المواد جوه الـFBX
            int mats = 0, cutout = 0, opaque = 0, converted = 0;
            var lit = Shader.Find(URP_LIT);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(FBX))
            {
                if (!(obj is Material mat)) continue;
                mats++;

                if (lit != null && mat.shader != null && mat.shader.name != URP_LIT)
                {
                    var tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    var col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    mat.shader = lit;
                    if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                    converted++;
                }

                if (mat.name == BADGE_MAT)
                {
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);   // Opaque + clip
                    if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                    if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.5f);
                    if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                    if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = 2450;
                    cutout++;
                }
                else
                {
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                    if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.renderQueue = -1;
                    opaque++;
                }
                EditorUtility.SetDirty(mat);
            }

            // ٤) الكليبات: كل كليب في المشروع لازم كل منحنياته تلاقي مسار في الريج.
            // الرقم من الاستيراد نفسه، مش من ملف نصوص.
            int cOk = 0, cBad = 0, cEmpty = 0, cBindings = 0, bones = 0;
            string firstBad = "";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
            if (model != null)
            {
                bones = model.GetComponentsInChildren<Transform>(true).Length;
                var paths = new System.Collections.Generic.HashSet<string>();
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    paths.Add(AnimationUtility.CalculateTransformPath(t, model.transform));
                foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/_Project/Animations" }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g));
                    if (clip == null) continue;
                    var binds = AnimationUtility.GetCurveBindings(clip);
                    cBindings += binds.Length;
                    if (binds.Length == 0) { cEmpty++; if (firstBad.Length == 0) firstBad = clip.name + "(no_curves)"; continue; }
                    bool all = true;
                    foreach (var b in binds)
                    {
                        if (string.IsNullOrEmpty(b.path)) continue;
                        if (!paths.Contains(b.path)) { all = false; break; }
                    }
                    if (all) cOk++; else { cBad++; if (firstBad.Length == 0) firstBad = clip.name; }
                }
            }
            string animType = mi != null ? mi.animationType.ToString() : "null";
            Debug.Log($"GATE_FARIS_CLIPS ok={cOk} bad={cBad} empty={cEmpty} total={cOk + cBad + cEmpty} " +
                      $"bindings={cBindings} bones={bones} anim_type={animType} first_bad={(firstBad == "" ? "-" : firstBad)}");

            // ٥) كليبات FARIS: استيراد Humanoid + Loop Time + القياس
            try { Awlamy.EditorTools.FurnitureMeasure.MeasureChair(); }
            catch (System.Exception e) { Debug.LogError("GATE_FURNITURE reason=threw_" + e.GetType().Name + " " + e.Message); }

            try { FarisAnimsSetup.Run(); }
            catch (System.Exception e) { Debug.LogError("GATE_FARIS_CLIPS ok=0 total=11 reason=threw_" + e.GetType().Name + " " + e.Message); }

            Debug.Log($"GATE_FARIS materials={mats} badge_cutout={cutout} opaque={opaque} converted_to_urp={converted} " +
                      $"scale={(mi != null ? mi.globalScale : -1f)} scale_changed={scaleChanged} badge_alpha={(ti != null ? ti.alphaIsTransparency : false)}");
        }
    }
}
#endif

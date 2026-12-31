// GraphicsSetup.cs — يظبط صورة اللعبة بالكود ويطبع اللي ظبطه:
//   ١) ACES Tone Mapping   ٢) Bloom (النيون يضيء)   ٣) ضباب   ٤) تركيب FootIK على الشخصيات
// الهدف: الإعداد يبقى في الريبو مش في إيد حد في المحرر — وأي رقم يتطبع، مش يتوصف.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class GraphicsSetup
{
    const string SCENE  = "Assets/_Project/Scenes/Arena_01.unity";
    const string DIR    = "Assets/_Project/Settings";
    const string PROFILE= DIR + "/AwlamyVolume.asset";

    [MenuItem("Awlamy/Graphics Setup")]
    public static void Apply()
    {
        Directory.CreateDirectory(DIR);
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFILE);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PROFILE);
        }

        var tm = profile.components.OfType<Tonemapping>().FirstOrDefault() ?? profile.Add<Tonemapping>(true);
        tm.active = true; tm.mode.Override(TonemappingMode.ACES);

        var bl = profile.components.OfType<Bloom>().FirstOrDefault() ?? profile.Add<Bloom>(true);
        bl.active = true;
        bl.intensity.Override(0.9f);
        bl.threshold.Override(0.9f);
        bl.scatter.Override(0.7f);

        var ca = profile.components.OfType<ColorAdjustments>().FirstOrDefault() ?? profile.Add<ColorAdjustments>(true);
        ca.active = true; ca.postExposure.Override(0.15f); ca.saturation.Override(8f);

        EditorUtility.SetDirty(profile);

        // ضباب: URP ماعندهاش ضباب حجمي جاهز في ٢٠٢٢٫٣ — اللي موجود Linear/Exponential.
        // بنشغّل اللي موجود، والفرق بينه وبين الحجمي بيتقال صريح مش بيتخبى.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.78f, 0.72f, 0.60f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.75f);

        // Volume عام في المشهد
        var scene = File.Exists(SCENE) ? EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single) : default;
        if (File.Exists(SCENE))
        {
            var go = GameObject.Find("AwlamyVolume");
            if (go == null) go = new GameObject("AwlamyVolume");
            var v = go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 10f; v.profile = profile;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ضباب حجمي حقيقي: الـfeature بيتضاف على الـURP renderer asset
        int fogFeatures = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (rd == null) continue;
            if (!rd.rendererFeatures.OfType<VolumetricFogFeature>().Any())
            {
                var f = ScriptableObject.CreateInstance<VolumetricFogFeature>();
                f.name = "Awlamy Volumetric Fog";
                AssetDatabase.AddObjectToAsset(f, rd);
                rd.rendererFeatures.Add(f);
                EditorUtility.SetDirty(rd);
                fogFeatures++;
            }
            Debug.Log("GATE_GFX fog_feature_on=" + path + " count=" + rd.rendererFeatures.Count);
        }

        // نيون: مادة واحدة بإصدار عالي + ٣ لافتات في المشهد عشان الـBloom يبان
        var neonPath = DIR + "/Neon.mat";
        var neon = AssetDatabase.LoadAssetAtPath<Material>(neonPath);
        if (neon == null)
        {
            neon = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            neon.name = "Neon";
            neon.EnableKeyword("_EMISSION");
            neon.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.08f));
            neon.SetColor("_EmissionColor", new Color(2.8f, 0.35f, 3.4f) * 2.0f);
            neon.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(neon, neonPath);
        }
        int signs = 0;
        if (File.Exists(SCENE))
        {
            var sc = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            for (int i = 0; i < 3; i++)
            {
                string nm = "NeonSign_" + (i + 1);
                if (GameObject.Find(nm) != null) continue;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = nm;
                q.transform.position = new Vector3(-10f + i * 10f, 4.5f, 20f);
                q.transform.rotation = Quaternion.Euler(0, 180, 0);
                q.transform.localScale = new Vector3(3f, 1.2f, 1f);
                q.GetComponent<MeshRenderer>().sharedMaterial = neon;
                signs++;
            }
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
        }
        Debug.Log("GATE_GFX neon_mat=" + (neon != null) + " emission=" + (neon != null ? neon.GetColor("_EmissionColor").ToString("0.0") : "-") + " signs_added=" + signs);

        // تركيب FootIK على الشخصيات اللي عندها Animator
        int ik = 0;
        foreach (var a in Object.FindObjectsOfType<Animator>())
        {
            if (a.GetComponent<FootIK>() == null) { a.gameObject.AddComponent<FootIK>(); ik++; }
        }
        if (File.Exists(SCENE)) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        Debug.Log("GATE_GFX tonemap=ACES bloom=" + bl.intensity.value.ToString("0.00") +
                  " threshold=" + bl.threshold.value.ToString("0.00") +
                  " fog=" + RenderSettings.fogMode + "/" + RenderSettings.fogDensity.ToString("0.000") +
                  " volume=" + (File.Exists(SCENE) ? "in_scene" : "no_scene") +
                  " footik_added=" + ik);
    }
}

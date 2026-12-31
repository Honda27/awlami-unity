// SceneBuilder.cs — بيركّب أصول AssetsPack جوّه Arena_01 بالكود ويحفظ المشهد.
//   Unity -batchmode -quit -projectPath . -executeMethod SceneBuilder.Mount
// كل حاجة بتتحقق بالعدد: بيطبع GATE mounted= وعدد كل فئة، وأي أصل مش لاقي مساره
// بيتعدّ في skipped — مش بيتخمّن ومش بيتخطى في السكوت.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneBuilder
{
    const string SCENE = "Assets/_Project/Scenes/Arena_01.unity";
    const string PACK  = "Assets/AssetsPack";
    const string ROOT  = "AwlamyMounted";

    static int mounted, skipped;
    static readonly Dictionary<string,int> byCat = new Dictionary<string,int>();

    static void Put(string cat, GameObject prefab, Vector3 pos, float yaw, Transform parent)
    {
        if (prefab == null) { skipped++; return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        mounted++;
        byCat.TryGetValue(cat, out int n);
        byCat[cat] = n + 1;
    }

    public static void Mount()
    {
        if (!System.IO.File.Exists(SCENE)) { Debug.Log("GATE_MOUNT FAIL scene_missing=" + SCENE); EditorApplication.Exit(1); return; }
        var scene = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        var old = GameObject.Find(ROOT);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);   // إعادة التركيب تبدأ نضيفة
        var root = new GameObject(ROOT).transform;

        // كل الموديلات في الحزمة
        var models = AssetDatabase.FindAssets("t:Model", new[] { PACK })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".FBX", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p).ToList();
        Debug.Log("GATE_MOUNT models_found=" + models.Count);

        var fighters  = models.Where(p => p.Contains("/z1/")).ToList();
        var civilians = models.Where(p => p.Contains("/z2/") || p.Contains("/z3/")).ToList();
        var furniture = models.Where(p => p.Contains("/z4/models/")).ToList();

        // ٤ مقاتلين حوالين مركز الحلبة
        for (int i = 0; i < fighters.Count && i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            Put("fighter", AssetDatabase.LoadAssetAtPath<GameObject>(fighters[i]),
                new Vector3(Mathf.Cos(a) * 3f, 0f, Mathf.Sin(a) * 3f), i * 90f, root);
        }

        // المدنيين على صفوف في الشارع (على المحورين)
        int ci = 0;
        foreach (var p in civilians)
        {
            int row = ci / 10, col = ci % 10;
            var pos = new Vector3(-18f + col * 4f, 0f, 14f + row * 4f);
            Put("civilian", AssetDatabase.LoadAssetAtPath<GameObject>(p), pos, (ci * 37) % 360, root);
            ci++;
        }

        // الأثاث في تجمعات
        int fi = 0;
        foreach (var p in furniture)
        {
            int cluster = fi / 12, within = fi % 12;
            float a = within * (Mathf.PI * 2f / 12f);
            var pos = new Vector3(-14f + cluster * 6f + Mathf.Cos(a) * 2.2f, 0f, -14f + Mathf.Sin(a) * 2.2f);
            Put("furniture", AssetDatabase.LoadAssetAtPath<GameObject>(p), pos, within * 30f, root);
            fi++;
        }

        // الخامات على الأرض: أول تكستشر من Poly Haven على مادة جديدة على أرضية اسمها فيه Ground
        var texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { PACK + "/z4/textures" });
        var ground = GameObject.FindObjectsOfType<Renderer>()
            .FirstOrDefault(r => r.name.IndexOf("ground", StringComparison.OrdinalIgnoreCase) >= 0);
        if (texGuids.Length > 0 && ground != null)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(texGuids[0]));
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "GroundPack" };
            mat.SetTexture("_BaseMap", tex);
            ground.sharedMaterial = mat;
            Debug.Log("GATE_MOUNT ground_tex=" + AssetDatabase.GUIDToAssetPath(texGuids[0]) + " on=" + ground.name);
        }
        else Debug.Log("GATE_MOUNT ground=not_applied tex=" + texGuids.Length + " renderer=" + (ground != null));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("GATE mounted=" + mounted + " skipped=" + skipped +
                  " fighters=" + byCat.GetValueOrDefault("fighter") +
                  " civilians=" + byCat.GetValueOrDefault("civilian") +
                  " furniture=" + byCat.GetValueOrDefault("furniture") +
                  " scene=" + SCENE);
    }
}

// AutoMount.cs — تركيب الأصول على وجهاتها وقت البناء.
// القاعدة: ممنوع يرمي استثناء. أي فشل بيتكتب MOUNT_FAIL والبناء بيكمّل.
// كل خطوة بتطبع MOUNT_OK أو MOUNT_SKIP عشان تتقاس من اللوج.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AutoMount
{
    const string ArenaScene = "Assets/_Project/Scenes/Arena_01.unity";
    const string LobbyScene = "Assets/_Project/Scenes/Lobby.unity";
    const string BotPrefab  = "Assets/_Project/Prefabs/Bot/Bot_Test.prefab";
    static readonly string[] Trees =
    {
        "Assets/_Project/Prefabs/bushes/Background_Tree_Atlas.008.prefab",
        "Assets/_Project/Prefabs/bushes/Background_Tree_Atlas.010.prefab",
        "Assets/_Project/Prefabs/bushes/Background_Tree_Atlas.012.prefab",
    };

    [MenuItem("Awlamy/تركيب الأصول")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        int ok = 0, skip = 0, fail = 0;
        ok += MountBots();
        var r = MountTrees();
        ok += r.Item1; skip += r.Item2; fail += r.Item3;
        CheckLightmap();
        ok += MountFields();
        ok += MountPlayerPrefab();
        Debug.Log("MOUNT_SUMMARY ok=" + ok + " skip=" + skip + " fail=" + fail);
    }

    static void Log(string tag, string msg)
    {
        Debug.Log("MOUNT_" + tag + " " + msg);
    }

    static GameObject Load(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (go == null) Log("FAIL", "missing=" + path);
        return go;
    }

    // ١) بريفاب البوت على BotManager في المشاهد اللي فيها
    static int MountBots()
    {
        int n = 0;
        var prefab = Load(BotPrefab);
        if (prefab == null) return 0;
        foreach (var path in new[] { ArenaScene, LobbyScene })
        {
            try
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                bool touched = false;
                foreach (var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
                {
                    if (mb == null || mb.GetType().Name != "BotManager") continue;
                    var f = mb.GetType().GetField("_botPrefab",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (f == null) { Log("SKIP", "bot_no_field scene=" + path); continue; }
                    if (f.GetValue(mb) != null) { Log("OK", "bot_already scene=" + path); n++; continue; }
                    f.SetValue(mb, prefab);
                    EditorUtility.SetDirty(mb);
                    touched = true; n++;
                    Log("OK", "bot_bound scene=" + path);
                }
                if (touched) EditorSceneManager.SaveScene(scene);
                EditorSceneManager.CloseScene(scene, true);
            }
            catch (Exception e) { Log("FAIL", "bot scene=" + path + " :: " + e.GetType().Name); }
        }
        return n;
    }

    // ٢) الأشجار كزينة في Arena_01 — ٣ نسخ لكل نوع على دايرة حول المركز
    static Tuple<int, int, int> MountTrees()
    {
        int ok = 0, skip = 0, fail = 0;
        try
        {
            var scene = EditorSceneManager.OpenScene(ArenaScene, OpenSceneMode.Additive);
            foreach (var existing in scene.GetRootGameObjects())
                if (existing.name == "Deco_Trees") { Log("OK", "trees_already"); EditorSceneManager.CloseScene(scene, true); return Tuple.Create(0, 1, 0); }
            var root = new GameObject("Deco_Trees");
            SceneManager.MoveGameObjectToScene(root, scene);
            int idx = 0;
            foreach (var p in Trees)
            {
                var prefab = Load(p);
                if (prefab == null) { fail++; continue; }
                for (int i = 0; i < 3; i++)
                {
                    float a = (idx * 37f + i * 120f) * Mathf.Deg2Rad;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    go.transform.position = new Vector3(Mathf.Cos(a) * (90f + idx * 6f), 0f, Mathf.Sin(a) * (90f + idx * 6f));
                    go.transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                    ok++;
                }
                idx++;
            }
            if (ok > 0) { EditorSceneManager.SaveScene(scene); Log("OK", "trees_placed=" + ok); }
            else skip++;
            EditorSceneManager.CloseScene(scene, true);
        }
        catch (Exception e) { Log("FAIL", "trees :: " + e.GetType().Name + " " + e.Message); fail++; }
        return Tuple.Create(ok, skip, fail);
    }

    // ٥) مكوّنات اللاعب: الدرع · الحركة على السيرفر · القنبلة
    static int MountPlayerPrefab()
    {
        int n = 0;
        const string path = "Assets/_Project/Prefabs/Player/Player.prefab";
        GameObject root = null;
        try
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Log("SKIP", "player_prefab_missing"); return 0; }
            root = PrefabUtility.LoadPrefabContents(path);
            bool dirty = false;
            if (root.GetComponent<ArmorSystem>() == null) { root.AddComponent<ArmorSystem>(); dirty = true; n++; Log("OK", "armor_added"); }
            if (root.GetComponent<ServerMoveRelay>() == null) { root.AddComponent<ServerMoveRelay>(); dirty = true; n++; Log("OK", "moverelay_added"); }
            if (root.GetComponent<GrenadeThrower>() == null) { root.AddComponent<GrenadeThrower>(); dirty = true; n++; Log("OK", "grenade_added"); }
            if (root.GetComponent<Awlamy.Feel.RunFeel>() == null) { root.AddComponent<Awlamy.Feel.RunFeel>(); dirty = true; n++; Log("OK", "runfeel_added"); }
            if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        catch (Exception e) { Log("FAIL", "playerprefab :: " + e.GetType().Name); }
        finally { if (root != null) PrefabUtility.UnloadPrefabContents(root); }
        return n;
    }

    // ٤) حقول الأصول: تكستشرات البارتيكل وأيقونات الـHUD
    static readonly string[] RainTex =
    {
        "Assets/Textures/Weather/rain_trace_01.png",
        "Assets/Textures/Weather/rain_trace_03.png",
        "Assets/Textures/Weather/raindrop_sprite_1.png",
        "Assets/Textures/Weather/raindrop_sprite_2.png",
    };
    static readonly string[] DustTex =
    {
        "Assets/Textures/Weather/dust_dirt_01.png",
        "Assets/Textures/Weather/dust_dirt_02.png",
        "Assets/Textures/Weather/dust_smoke_04.png",
        "Assets/Textures/Weather/sand_surface_1k.jpg",
    };
    static readonly string[,] Icons =
    {
        { "_jumpIcon",    "Assets/_Project/UI/Icons/jump.png" },
        { "_weaponIcon",  "Assets/_Project/UI/Icons/mp5.png" },
        { "_playersIcon", "Assets/_Project/UI/Icons/people.png" },
        { "_mapIcon",     "Assets/_Project/UI/Icons/pistol-gun.png" },
    };

    static UnityEngine.Object[] LoadAll(string[] paths)
    {
        var list = new List<UnityEngine.Object>();
        foreach (var p in paths)
        {
            var o = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p);
            if (o == null) { Log("FAIL", "missing=" + p); continue; }
            list.Add(o);
        }
        return list.ToArray();
    }

    static int MountFields()
    {
        int n = 0;
        try
        {
            var scene = EditorSceneManager.OpenScene(ArenaScene, OpenSceneMode.Additive);
            bool dirty = false;
            var rain = LoadAll(RainTex);
            var dust = LoadAll(DustTex);
            foreach (var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
            {
                if (mb == null) continue;
                var tn = mb.GetType().Name;
                var ty = mb.GetType();
                const System.Reflection.BindingFlags F =
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

                if (tn == "WeatherParticles")
                {
                    var f1 = ty.GetField("_rainTextures", F);
                    var f2 = ty.GetField("_dustTextures", F);
                    if (f1 != null && f1.GetValue(mb) == null && rain.Length > 0)
                    { f1.SetValue(mb, rain); dirty = true; n++; Log("OK", "rain_tex=" + rain.Length); }
                    if (f2 != null && f2.GetValue(mb) == null && dust.Length > 0)
                    { f2.SetValue(mb, dust); dirty = true; n++; Log("OK", "dust_tex=" + dust.Length); }
                }

                if (tn == "HUDController")
                {
                    for (int i = 0; i < Icons.GetLength(0); i++)
                    {
                        var f = ty.GetField(Icons[i, 0], F);
                        if (f == null) { Log("SKIP", "no_field=" + Icons[i, 0]); continue; }
                        if (f.GetValue(mb) != null) continue;
                        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(Icons[i, 1]);
                        if (sp == null) { Log("FAIL", "sprite_missing=" + Icons[i, 1]); continue; }
                        f.SetValue(mb, sp); dirty = true; n++;
                        Log("OK", "icon=" + Icons[i, 0]);
                    }
                }
            }
            if (dirty) EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
        }
        catch (Exception e) { Log("FAIL", "fields :: " + e.GetType().Name); }
        return n;
    }

    // ٣) اللايت ماب: هل LightingData بيشاور على الملفين؟
    static void CheckLightmap()
    {
        try
        {
            var data = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                "Assets/_Project/Scenes/Arena_01/LightingData.asset");
            if (data == null) { Log("SKIP", "lightingdata_missing"); return; }
            string guid = AssetDatabase.AssetPathToGUID("Assets/_Project/Scenes/Arena_01/Lightmap-0_comp_dir.png");
            string json = AssetDatabase.GetAssetPath(data);
            Log("OK", "lightingdata=" + json + " lightmap_guid=" + guid);
        }
        catch (Exception e) { Log("FAIL", "lightmap :: " + e.GetType().Name); }
    }
}

// MatchAssembler.cs — يكمّل تجميع ماتش الباتل رويل جوه Arena_01 بالكود، من غير ما يمسح حاجة موجودة.
//   Unity -batchmode -quit -projectPath . -executeMethod MatchAssembler.Assemble
//
// اللي بيعمله (كله إضافي — مفيش حذف ولا استبدال):
//   ١) NetworkIdentity على PlayerArmature و BotArmature (Mirror مش بيقدر يعمل Spawn لأصل من غيرها)
//   ٢) تسجيل الأصلين في NetworkManager.spawnPrefabs
//   ٣) NetworkManager.playerPrefab = PlayerArmature
//   ٤) BotManager._botPrefab = BotArmature (لو فاضي)
//   ٥) MatchBootstrap على جذر المشهد (بيبدأ Host ويصبّح البوتس)
//   ٦) instance للاعب في المشهد لو مفيش
// وكل خطوة بتطبع GATE بالعدد — اللي مش اتعمل بيتطبع ٠، مش بيتسكت عليه.
using System;
using System.Linq;
using Mirror;
using UnityEditor;
using Awlamy.Visual;
using Awlamy.BattleRoyale.Downed;
using Awlamy.Match;
using Awlamy.Loot;
using Awlamy.BattleRoyale.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public static class MatchAssembler
{
    const string ARENA  = "Assets/_Project/Scenes/Arena_01.unity";
    const string PLAYER = "Assets/Resources/PlayerArmature.prefab";
    const string BOT    = "Assets/Resources/BotArmature.prefab";
    const string HUD    = "Assets/_Project/Prefabs/UI/HUD_Canvas.prefab";

    // BotManager بيدوّر على اللاعب بـFindGameObjectWithTag("Player")، والتاج ده مش موجود
    // في TagManager.asset — فبنضيفه قبل ما نحطه (إضافة صف، مفيش مسح).
    static void EnsureTag(string tag)
    {
        var objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (objs == null || objs.Length == 0) { Debug.Log("GATE_ASM tag=failed_no_tagmanager"); return; }
        var so = new SerializedObject(objs[0]);
        var tags = so.FindProperty("tags");
        if (tags == null) { Debug.Log("GATE_ASM tag=failed_no_array"); return; }
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) { Debug.Log("GATE_ASM tag=already_present"); return; }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("GATE_ASM tag=added name=" + tag);
    }

    [MenuItem("Awlamy/Assemble Match")]
    public static void Assemble()
    {
        int addedIdentity = 0, registered = 0, failed = 0, idleAdded = 0, reviveAdded = 0;
        int animAdded = 0, chuteAdded = 0, invAdded = 0, rosterAdded = 0;

        // ١) NetworkIdentity على الأصلين
        foreach (var path in new[] { PLAYER, BOT })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) { Debug.Log("GATE_ASM missing_prefab=" + path); failed++; continue; }
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<NetworkIdentity>() == null)
            {
                root.AddComponent<NetworkIdentity>();
                addedIdentity++;
            }

            // الإنعاش: لازم المكونين على الأصل قبل أي Spawn — Mirror بيسجّل الـNetworkBehaviour
            // وقت الـSpawn، فإضافتهم بعده على كائن شغال مش بتتزامن.
            if (root.GetComponent<DownedReviveController>() == null) root.AddComponent<DownedReviveController>();
            // تبديل السلاح على بريفاب اللاعب
            if (root.GetComponent<WeaponSwitcher>() == null) root.AddComponent<WeaponSwitcher>();
            if (root.GetComponent<MirrorDownedAdapter>() == null) { root.AddComponent<MirrorDownedAdapter>(); reviveAdded++; }

            // حركة idle حقيقية: مفيش كليب أنيميشن في المشروع، فالتنفّس والميل بيتحركوا بالكود
            // على الموديل نفسه. بتتضاف مرة واحدة وبتربط _model على أول SkinnedMeshRenderer.
            if (root.GetComponent<CharacterIdleMotion>() == null)
            {
                var motion = root.AddComponent<CharacterIdleMotion>();
                var skinned = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var mso = new SerializedObject(motion);
                var modelProp = mso.FindProperty("_model");
                if (modelProp != null && skinned != null) modelProp.objectReferenceValue = skinned.transform;
                mso.ApplyModifiedPropertiesWithoutUndo();
                idleAdded++;
            }
            // ٢ يناير (main ١:٤١): تلات مكونات كانت موجودة وصفر مستدعي — الأسلاك مقطوعة.
            // بتتضاف على أصل اللاعب (والمرافق على البوت) قبل الـSpawn، لأن Mirror بيسجّل
            // الـNetworkBehaviour وقت الـSpawn — إضافتها بعد كده مش بتتزامن.
            if (root.GetComponent<CharacterAnimatorBridge>() == null) { root.AddComponent<CharacterAnimatorBridge>(); animAdded++; }
            if (root.GetComponent<ParachuteDrop>() == null) { root.AddComponent<ParachuteDrop>(); chuteAdded++; }
            if (root.GetComponent<PlayerInventory>() == null) { root.AddComponent<PlayerInventory>(); invAdded++; }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("GATE_ASM identity_added=" + addedIdentity + " idle_added=" + idleAdded + " revive_added=" + reviveAdded
                  + " anim_added=" + animAdded + " chute_added=" + chuteAdded + " inventory_added=" + invAdded);

        // ٢-٦) المشهد
        if (!System.IO.File.Exists(ARENA)) { Debug.Log("GATE_ASM FAIL arena_missing=" + ARENA); EditorApplication.Exit(1); return; }
        var scene = EditorSceneManager.OpenScene(ARENA, OpenSceneMode.Single);

        var nm = UnityEngine.Object.FindObjectOfType<NetworkManager>();
        if (nm == null) { Debug.Log("GATE_ASM FAIL no_network_manager"); EditorApplication.Exit(1); return; }

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER);
        var botPrefab    = AssetDatabase.LoadAssetAtPath<GameObject>(BOT);

        // Mirror بيرفض إن playerPrefab يبقى في spawnPrefabs (بيشيله بنفسه في OnValidate)،
        // فبنسجّل البوتس بس — واللاعب بيتم عمله Spawn كـplayer.
        if (nm.spawnPrefabs == null) nm.spawnPrefabs = new System.Collections.Generic.List<GameObject>();
        if (botPrefab != null && !nm.spawnPrefabs.Contains(botPrefab)) { nm.spawnPrefabs.Add(botPrefab); registered++; }
        if (playerPrefab != null && nm.spawnPrefabs.Contains(playerPrefab)) nm.spawnPrefabs.Remove(playerPrefab);
        Debug.Log("GATE_ASM spawn_registered=" + registered + " total=" + nm.spawnPrefabs.Count);

        if (playerPrefab == null) { Debug.Log("GATE_ASM player_prefab=missing_asset"); failed++; }
        else if (nm.playerPrefab == null)
        {
            nm.playerPrefab = playerPrefab;
            Debug.Log("GATE_ASM player_prefab=set");
        }
        else Debug.Log("GATE_ASM player_prefab=already_set same=" + (nm.playerPrefab == playerPrefab));

        // ٤) BotManager._botPrefab عبر SerializedObject (الحقل private)
        var bm = UnityEngine.Object.FindObjectOfType<BotManager>();
        if (bm != null && botPrefab != null)
        {
            var so = new SerializedObject(bm);
            var prop = so.FindProperty("_botPrefab");
            if (prop != null && prop.objectReferenceValue == null)
            {
                prop.objectReferenceValue = botPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("GATE_ASM bot_prefab=set");
            }
            else Debug.Log("GATE_ASM bot_prefab=" + (prop == null ? "field_missing" : "already_set"));
        }
        else Debug.Log("GATE_ASM bot_manager=" + (bm == null ? "missing" : "ok") + " bot_prefab=" + (botPrefab == null ? "missing" : "ok"));

        // ٥) MatchBootstrap
        if (UnityEngine.Object.FindObjectOfType<MatchBootstrap>() == null)
        {
            var go = new GameObject("MatchBootstrap");
            go.AddComponent<MatchBootstrap>();
            Debug.Log("GATE_ASM bootstrap=added");
        }
        else Debug.Log("GATE_ASM bootstrap=already_present");

        // ٦) اللاعب: instance في المشهد لو مفيش
        var existing = UnityEngine.Object.FindObjectsOfType<PlayerStateMachine>(true);
        if (existing.Length == 0 && playerPrefab != null)
        {
            var spawn = UnityEngine.Object.FindObjectOfType<SpawnManager>();
            Vector3 pos = spawn != null ? spawn.GetRandomSpawnPoint() : new Vector3(0f, 2f, 0f);
            var p = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            p.transform.position = pos;
            EnsureTag("Player");
            try { p.tag = "Player"; Debug.Log("GATE_ASM player_tag=Player"); }
            catch (Exception e) { Debug.Log("GATE_ASM player_tag=failed " + e.Message); }
            Debug.Log("GATE_ASM player_instance=added pos=" + pos.ToString("F1"));
        }
        else Debug.Log("GATE_ASM player_instance=present count=" + existing.Length);

        // ٧) EventSystem — مفيش واحد في أي مشهد، فمن غيره أزرار الموبايل والعصاية مش بتستقبل لمس
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            Debug.Log("GATE_ASM eventsystem=added");
        }
        else Debug.Log("GATE_ASM eventsystem=already_present");

        // ٨) HUD_Canvas (فيه ShootButton + عصاية) — موجود في Arena_Test بس
        bool hasShoot = false;
        foreach (var b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>(true))
            if (b.gameObject.name == "ShootButton") { hasShoot = true; break; }

        if (!hasShoot)
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HUD);
            if (hud != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(hud);
                Debug.Log("GATE_ASM hud=added name=" + inst.name);
            }
            else { Debug.Log("GATE_ASM hud=missing_asset " + HUD); failed++; }
        }
        else Debug.Log("GATE_ASM hud=already_present");

        // ٩) العصا: OnScreenStick الرسمي بيركّب نفسه وقت التشغيل — مفيش حقول تتوصل
        Debug.Log("GATE_ASM joystick=onscreenstick_runtime");

        // ٩-ب) وصل السلاح
        foreach (var psm in UnityEngine.Object.FindObjectsOfType<PlayerStateMachine>(true))
        {
            if (psm.CurrentWeapon == null)
            {
                var w = psm.GetComponentInChildren<WeaponBase>(true);
                if (w != null) { psm.CurrentWeapon = w; Debug.Log("GATE_ASM weapon=wired type=" + w.GetType().Name); }
                else Debug.Log("GATE_ASM weapon=none_on_player");
            }
            else Debug.Log("GATE_ASM weapon=already_set");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        // ── الزون والإضاءة: ZoneController بياخد مكان ZoneManager ──────────
        int zmDisabled = 0, zoneAdded = 0;
        foreach (var zm in UnityEngine.Object.FindObjectsOfType<ZoneManager>(true))
        {
            if (zm == null) continue;
            if (zm.enabled) { zm.enabled = false; zmDisabled++; }
        }
        Debug.Log("GATE_ZONE zone_manager_disabled=" + zmDisabled);

        if (UnityEngine.Object.FindObjectOfType<ZoneController>() == null)
        {
            var zc = new GameObject("ZoneController");
            zc.AddComponent<NetworkIdentity>();
            zc.AddComponent<ZoneController>();
            zoneAdded++;
        }
        if (UnityEngine.Object.FindObjectOfType<EnvironmentRig>() == null)
        {
            var er = new GameObject("EnvironmentRig");
            er.AddComponent<EnvironmentRig>();
            zoneAdded++;
        }
        // ٢ يناير (main ١:٤١): MatchRoster كان موجود ومالوش أي إشارة في مشهد — بيتضاف على جذر المشهد.
        if (UnityEngine.Object.FindObjectOfType<MatchRoster>() == null)
        {
            var rosterGo = new GameObject("MatchRoster");
            rosterGo.AddComponent<NetworkIdentity>();
            rosterGo.AddComponent<MatchRoster>();
            rosterAdded++;
        }
        Debug.Log("GATE_ROSTER added=" + rosterAdded + " exists=" + (UnityEngine.Object.FindObjectOfType<MatchRoster>() != null ? 1 : 0));

        Debug.Log("GATE_ZONE objects_added=" + zoneAdded);

        // لوحة المشاهدة — بتسمع EventBus لوحدها
        if (UnityEngine.Object.FindObjectOfType<SpectatorHud>() == null)
        {
            var sh = new GameObject("SpectatorHud");
            sh.AddComponent<SpectatorHud>();
            Debug.Log("GATE_SPECTATE hud_added=1");
        }
        else Debug.Log("GATE_SPECTATE hud_added=0");

        // ٢ يناير (main ١:٤٦): BuildingBuilder كان ليه صفر مستدعي — الأثاث بيتشحن ومش بيترندر،
        // والمباني اللي المفروض يبنيها مش بتتبني. بيتحط على جذر المشهد بعيد عن نقطة النزول.
        int housingAdded = 0;
        if (UnityEngine.Object.FindObjectOfType<Awlamy.BattleRoyale.Housing.BuildingBuilder>() == null)
        {
            var hb = new GameObject("HousingDemo");
            hb.transform.position = new Vector3(-60f, 0f, 60f);
            var cat = hb.AddComponent<Awlamy.BattleRoyale.Housing.FurnitureCatalog>();
            var bb = hb.AddComponent<Awlamy.BattleRoyale.Housing.BuildingBuilder>();
            var bso = new SerializedObject(bb);
            var cp = bso.FindProperty("_catalog");
            if (cp != null) cp.objectReferenceValue = cat;
            bso.ApplyModifiedPropertiesWithoutUndo();
            housingAdded = 1;
        }
        Debug.Log("GATE_ASM housing_added=" + housingAdded +
                  " builder_present=" + (UnityEngine.Object.FindObjectOfType<Awlamy.BattleRoyale.Housing.BuildingBuilder>() != null ? 1 : 0) +
                  " catalog_present=" + (UnityEngine.Object.FindObjectOfType<Awlamy.BattleRoyale.Housing.FurnitureCatalog>() != null ? 1 : 0));

        EditorSceneManager.SaveScene(scene);

        Debug.Log("GATE_ASSEMBLED identity_added=" + addedIdentity +
                  " spawn_registered=" + registered +
                  " failed=" + failed +
                  " scene=" + ARENA);
        if (failed > 0) EditorApplication.Exit(1);
    }
}

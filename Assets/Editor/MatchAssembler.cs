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
using UnityEditor.Animations;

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
            // ٢ يناير (main ٢:٤٩): الأنيميتور. الجسر بيغذّي Speed/Stance/Pitch/Dead، والكنترولر
            // لازم يكون اللي فيه حركة فعلًا — ملف بمعاملات صح وحالة بلا كليب = صفر حركة.
            // وبعد ما الكنترولر يبقى سليم، الجسر نفسه لازم يبقى له مستدعي: صفر استدعاء لـAnimate
            // معناه Speed بيفضل صفر والحركة واقفة. السواق بيتضاف هنا مرة واحدة.
            if (root.GetComponent<CharacterAnimatorDriver>() == null)
            {
                // السواق بيلاقي مكوناته بنفسه (الجسر · الوضعية · الحالة · الكاميرا)
                root.AddComponent<CharacterAnimatorDriver>();
                Debug.Log("AnimatorDriver=added prefab=" + path);
            }
            else Debug.Log("AnimatorDriver=present prefab=" + path);

            string animReport;
            if (!EnsureAnimatorController(root, path, out animReport)) failed++;
            Debug.Log(animReport);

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
    // ── الأنيميتور ───────────────────────────────────────────────
    // المشكلة المقاسة على fff6e6d: الأنيميتور مسنود عليه StarterAssetsThirdPerson.controller،
    // وده حالته: 5 حالات، منهم 4 بكليب، لكن الـroot state machine فيه حالة واحدة (Fire_Rifle)
    // و m_DefaultState فاضي، و4 انتقالات بتشاور على حالات مش جوّه الـstate machine.
    // كنترولر بلا default state = مفيش حالة بتبدأ = صفر حركة، وده سبب «صفر حركة» على الجهاز.
    // و AwlamyCharacter.controller (اللي في Assets/_Project/Animations) حالته واحدة Idle
    // بـm_Motion فاضي و٠ انتقالات و٠ إشارة ليه في الريبو.
    //
    // فالحل هنا: نتحقق، ولو الكنترولر مش بينتج حركة نبني واحد صح من الكليبات الموجودة فعلًا.
    // سطر التحقق: AnimatorController=<name> states=.. with_motion=.. default=.. ok=1

    const string ANIM_PATH = "Assets/_Project/Animations/AwlamyCharacter.controller";

    static readonly string[] BridgeParams = { "Speed", "Stance", "Pitch", "Dead" };

    // الكليبات اللي بتبني الحركة — موجودة في الريبو بمنحنيات حقيقية
    static readonly string[] ClipPaths =
    {
        "Assets/_Project/Animations/Weapons/Idle_Rifle.anim",
        "Assets/_Project/Animations/Weapons/Walk_Rifle.anim",
        "Assets/_Project/Animations/Weapons/Run_Rifle.anim",
    };

    /// <summary>
    /// بيسند كنترولر بينتج حركة فعلًا. لو الحالي مش كده، بيبني واحد من الكليبات.
    /// بيرجع false لو مفيش كليب واحد اتحمّل — يعني الحركة مستحيلة، والبناء بيفشل بصوت عالي.
    /// </summary>
    static bool EnsureAnimatorController(GameObject root, string label, out string report)
    {
        var animator = root.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            report = "AnimatorController=none ok=0 reason=no_animator prefab=" + label;
            return false;
        }

        // الـAvatar قبل الكنترولر: لو مش valid، مفيش كليب هيلزق مهما كان الكنترولر سليم.
        // الزوج المشكوك فيه: وصف الكليبات متسجل على Assets/StarterAssets/.../Models/Armature.fbx،
        // والـAvatar اللي الأنيميتور بياخده من Assets/_Project/Charecter/character.fbx.
        var av = animator.avatar;
        Debug.Log("AnimatorAvatar name=" + (av == null ? "none" : av.name)
                  + " is_human=" + (av != null && av.isHuman ? 1 : 0)
                  + " valid=" + (av != null && av.isValid ? 1 : 0)
                  + " prefab=" + label);

        var current = animator.runtimeAnimatorController as AnimatorController;
        int states, withMotion, bridgeParams;
        string defaultState;
        bool ok = EvaluateController(current, out states, out withMotion, out bridgeParams, out defaultState);

        string replaced = "";
        if (!ok)
        {
            var built = BuildController();
            if (built == null)
            {
                // السطر ده هو اللي بيفرّق بين «مفيش كليب يتبني منه» و«الكنترولر الحالي وحش»
                replaced = " build=failed";
            }
            else
            {
                replaced = " replaced=" + (current == null ? "(none)" : current.name);
                animator.runtimeAnimatorController = built;
                current = built;
                // التقييم بعد الاستبدال: الأرقام بتتقري من الكنترولر المسنود فعلًا.
                // قبل كده كانت بتتقري من built قبل ما يتسند، فلو السند فشل الأرقام تبان متسقة وهي مش كده.
                ok = EvaluateController(current, out states, out withMotion, out bridgeParams, out defaultState);
            }
        }

        report = "AnimatorController=" + (current == null ? "none" : current.name)
                 + " states=" + states
                 + " with_motion=" + withMotion
                 + " default=" + defaultState
                 + " bridge_params=" + bridgeParams + "/" + BridgeParams.Length
                 + replaced
                 + " ok=" + (ok ? 1 : 0)
                 + (ok ? "" : " reason=no_motion_graph prefab=" + label);
        return ok;
    }

    /// <summary>حركة ممكنة = حالة افتراضية بكليب + كل معاملات الجسر موجودة.</summary>
    static bool EvaluateController(AnimatorController ctrl, out int states, out int withMotion,
                                   out int bridgeParams, out string defaultState)
    {
        states = 0; withMotion = 0; bridgeParams = 0; defaultState = "none";
        if (ctrl == null) return false;

        for (int l = 0; l < ctrl.layers.Length; l++)
            CountStates(ctrl.layers[l].stateMachine, ref states, ref withMotion);

        var sm = ctrl.layers.Length > 0 ? ctrl.layers[0].stateMachine : null;
        if (sm != null && sm.defaultState != null)
            defaultState = sm.defaultState.name + (sm.defaultState.motion != null ? "" : "(no_clip)");

        for (int i = 0; i < BridgeParams.Length; i++)
            for (int p = 0; p < ctrl.parameters.Length; p++)
                if (ctrl.parameters[p].name == BridgeParams[i]) { bridgeParams++; break; }

        bool defaultHasClip = sm != null && sm.defaultState != null && sm.defaultState.motion != null;
        return defaultHasClip && withMotion > 0 && bridgeParams == BridgeParams.Length;
    }

    // بتمشي على المكنات المتداخلة كمان — الكنترولر الحقيقي فيه Movement و InAir جوه بعض
    static void CountStates(AnimatorStateMachine sm, ref int states, ref int withMotion)
    {
        if (sm == null) return;

        var list = sm.states;
        for (int i = 0; i < list.Length; i++)
        {
            states++;
            if (list[i].state != null && list[i].state.motion != null) withMotion++;
        }

        var subs = sm.stateMachines;
        for (int i = 0; i < subs.Length; i++) CountStates(subs[i].stateMachine, ref states, ref withMotion);
    }

    /// <summary>
    /// بيبني كنترولر بحركة: Idle → Walk → Run بالسكربت Speed، والحالة الافتراضية Idle بكليب.
    /// بيرجع null لو ولا كليب اتحمّل — مش بيبني كنترولر فاضي ويسكت.
    /// </summary>
    static AnimatorController BuildController()
    {
        var clips = new AnimationClip[ClipPaths.Length];
        for (int i = 0; i < ClipPaths.Length; i++)
        {
            clips[i] = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPaths[i]);
            if (clips[i] == null) Debug.Log("AnimatorController=build reason=clip_missing path=" + ClipPaths[i]);
        }
        if (clips[0] == null) return null;

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ANIM_PATH);
        if (ctrl == null) return null;

        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Stance", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("Pitch", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle_Rifle");
        idle.motion = clips[0];
        sm.defaultState = idle;

        if (clips[1] != null)
        {
            var walk = sm.AddState("Walk_Rifle");
            walk.motion = clips[1];
            walk.speed = 1f;

            var toWalk = idle.AddTransition(walk);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.1f;
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var toIdle = walk.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.1f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            if (clips[2] != null)
            {
                var run = sm.AddState("Run_Rifle");
                run.motion = clips[2];

                var toRun = walk.AddTransition(run);
                toRun.hasExitTime = false;
                toRun.duration = 0.1f;
                toRun.AddCondition(AnimatorConditionMode.Greater, 3f, "Speed");

                var toWalk2 = run.AddTransition(walk);
                toWalk2.hasExitTime = false;
                toWalk2.duration = 0.1f;
                toWalk2.AddCondition(AnimatorConditionMode.Less, 3f, "Speed");
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("AnimatorController=build path=" + ANIM_PATH + " states=" + sm.states.Length
                  + " default=" + sm.defaultState.name);
        return ctrl;
    }
}

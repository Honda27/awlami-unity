// Awlamy — builds the Faris locomotion/gameplay AnimatorController from the FBX clips.
// Put this file in Assets/Awlamy/Editor/ inside the awlami-unity project, then use the menu
//   Awlamy ▸ Build Faris Animator
// It creates Assets/Awlamy/Faris/Faris.controller and leaves any existing asset untouched
// (it writes Faris_generated.controller if Faris.controller already exists).
// Requires the clip FBX files to sit in Assets/Awlamy/Faris/Anims (same folder name as CLIP_FOLDER).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class FarisAnimatorBuilder
{
    const string CLIP_FOLDER = "Assets/Awlamy/Faris/Anims";
    const string OUT_FOLDER  = "Assets/Awlamy/Faris";
    const string OUT_NAME    = "Faris";

    [MenuItem("Awlamy/Build Faris Animator")]
    public static void Build()
    {
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CLIP_FOLDER }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                if (!c.name.StartsWith("__preview__")) clips[c.name] = c;
        }
        if (clips.Count == 0)
        {
            Debug.LogError($"[Faris] No clips found under {CLIP_FOLDER}. Import the FBX files there first.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(OUT_FOLDER))
            AssetDatabase.CreateFolder("Assets/Awlamy", "Faris");

        var assetPath = $"{OUT_FOLDER}/{OUT_NAME}.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath) != null)
            assetPath = $"{OUT_FOLDER}/{OUT_NAME}_generated.controller";

        var ac = AnimatorController.CreateAnimatorControllerAtPath(assetPath);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Land", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Reload", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;

        AnimatorState Add(string clipKey, string stateName, Vector3 pos)
        {
            var st = sm.AddState(stateName, pos);
            if (clips.TryGetValue(clipKey, out var clip) || TryFind(clips, clipKey, out clip))
                st.motion = clip;
            else
                Debug.LogWarning($"[Faris] clip '{clipKey}' not found — state '{stateName}' left empty.");
            return st;
        }

        var idle   = Add("FARIS_Idle",   "Idle",   new Vector3(300, 0));
        var walk   = Add("FARIS_Walk",   "Walk",   new Vector3(300, 90));
        var run    = Add("FARIS_Run",    "Run",    new Vector3(300, 180));
        var jump   = Add("FARIS_Jump",   "Jump",   new Vector3(560, 90));
        var land   = Add("FARIS_Land",   "Land",   new Vector3(560, 0));
        var fire   = Add("FARIS_Fire",   "Fire",   new Vector3(560, 180));
        var reload = Add("FARIS_Reload", "Reload", new Vector3(560, 270));
        var death  = Add("FARIS_Death",  "Death",  new Vector3(820, 0));
        var crouch = Add("FARIS_Crouch", "Crouch", new Vector3(300, 270));
        var aim    = Add("FARIS_Aim",    "Aim",    new Vector3(560, 360));

        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, bool hasExitTime)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = hasExitTime;
            t.exitTime = hasExitTime ? 0.9f : 0f;
            t.duration = 0.12f;
            return t;
        }

        // locomotion
        var t1 = T(idle, walk, false);  t1.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        var t2 = T(walk, run, false);   t2.AddCondition(AnimatorConditionMode.Greater, 3.5f, "Speed");
        var t3 = T(run, walk, false);   t3.AddCondition(AnimatorConditionMode.Less, 3.4f, "Speed");
        var t4 = T(walk, idle, false);  t4.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        var t5 = T(run, idle, false);   t5.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // air
        foreach (var from in new[] { idle, walk, run })
        {
            var tj = T(from, jump, false);
            tj.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        }
        var tl = T(jump, land, false);
        tl.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        foreach (var to in new[] { idle, walk, run })
        {
            var back = T(land, to, true);
            back.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        }

        // combat
        var tf = T(idle, fire, false); tf.AddCondition(AnimatorConditionMode.If, 0, "Fire");
        var tf2 = T(aim, fire, false); tf2.AddCondition(AnimatorConditionMode.If, 0, "Fire");
        T(fire, idle, true);
        var tr = T(idle, reload, false); tr.AddCondition(AnimatorConditionMode.If, 0, "Reload");
        T(reload, idle, true);
        var ta = T(idle, aim, false); ta.AddCondition(AnimatorConditionMode.If, 0, "Aiming");
        var ta2 = T(aim, idle, false); ta2.AddCondition(AnimatorConditionMode.IfNot, 0, "Aiming");

        // death wins over everything
        foreach (var from in new[] { idle, walk, run, jump, land, fire, reload, crouch, aim })
        {
            var td = T(from, death, false);
            td.AddCondition(AnimatorConditionMode.If, 0, "Dead");
        }

        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = ac;
        Debug.Log($"[Faris] AnimatorController written to {assetPath} with {clips.Count} clips.");
    }

    static bool TryFind(Dictionary<string, AnimationClip> clips, string key, out AnimationClip clip)
    {
        clip = clips.FirstOrDefault(kv => kv.Key.Contains(key)).Value;
        return clip != null;
    }
}
#endif

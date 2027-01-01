// AudioSetup.cs — AudioMixer رسمي بثلاث مجموعات: Master · Music · SFX.
// الإنشاء بمحرّر يونتي (AudioMixerController) وقت البناء، والأصل بيتحفظ في Resources
// عشان AudioRouter يقدر يلاقيه وقت اللعب.
//
// سطور التحقق: AUDIO_OK · AUDIO_SKIP · AUDIO_FAIL

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class AudioSetup
{
    const string Path = "Assets/Resources/AwlamyMixer.mixer";
    const string Folder = "Assets/Resources";

    [MenuItem("Awlamy/إعداد الصوت")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        try
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Resources");

            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(Path);
            if (existing != null)
            {
                Debug.Log("AUDIO_OK mixer_present " + Path + " groups=" + existing.FindMatchingGroups("").Length);
                return;
            }

            var ctrlType = FindType("UnityEditor.Audio.AudioMixerController");
            if (ctrlType == null) { Debug.Log("AUDIO_SKIP mixer_controller_missing :: UnityEditor.Audio.AudioMixerController مش موجودة"); return; }

            var create = ctrlType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
            if (create == null) { Debug.Log("AUDIO_SKIP create_method_missing"); return; }

            var controller = create.Invoke(null, new object[] { Path });
            if (controller == null) { Debug.Log("AUDIO_FAIL controller_null"); return; }

            object master = null;
            var masterProp = ctrlType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.Instance);
            if (masterProp != null) master = masterProp.GetValue(controller);
            if (master == null)
            {
                var masterField = ctrlType.GetField("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (masterField != null) master = masterField.GetValue(controller);
            }
            if (master == null) { Debug.Log("AUDIO_SKIP master_group_not_found"); return; }

            int added = 0;
            foreach (var name in new[] { "Music", "SFX" })
            {
                try
                {
                    var sub = ctrlType.GetMethod("CreateSubGroup", BindingFlags.Public | BindingFlags.Instance);
                    if (sub == null) { Debug.Log("AUDIO_SKIP CreateSubGroup مش موجودة"); break; }
                    var ps = sub.GetParameters();
                    object[] args;
                    if (ps.Length == 2) args = new object[] { name, master };
                    else if (ps.Length == 3) args = new object[] { name, master, false };
                    else { Debug.Log("AUDIO_SKIP CreateSubGroup توقيع غريب " + ps.Length); break; }
                    var r = sub.Invoke(controller, args);
                    if (r != null) added++;
                }
                catch (Exception e) { Debug.Log("AUDIO_FAIL subgroup " + name + " :: " + e.GetType().Name); }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(Path);
            Debug.Log("AUDIO_OK mixer_created groups=" + added + " asset=" + (mixer != null));
        }
        catch (Exception e) { Debug.Log("AUDIO_FAIL :: " + e.GetType().Name + " " + e.Message); }
    }

    static Type FindType(string full)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = null;
            try { t = a.GetType(full); } catch { }
            if (t != null) return t;
        }
        return null;
    }
}

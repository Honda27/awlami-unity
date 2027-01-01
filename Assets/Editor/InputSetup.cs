// InputSetup.cs — InputActionAsset واحد رسمي (Input System) بدل الحقول المتفرقة.
// بيتعمل وقت البناء ويستحفظ في Resources عشان يتحمّل وقت اللعب.
//
// سطور التحقق: INPUT_OK · INPUT_SKIP · INPUT_FAIL

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public static class InputSetup
{
    const string Path = "Assets/Resources/AwlamyControls.inputactions";

    [MenuItem("Awlamy/إعداد الإدخال")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        try
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

            var existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Path);
            if (existing != null)
            {
                Debug.Log("INPUT_OK asset_present " + Path + " maps=" + existing.actionMaps.Count);
                return;
            }

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "AwlamyControls";

            var player = asset.AddActionMap("Player");

            var move = player.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            var look = player.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            look.AddBinding("<Gamepad>/rightStick");
            look.AddBinding("<Pointer>/delta");

            player.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            player.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            player.AddAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            player.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            player.AddAction("Grenade", InputActionType.Button, "<Keyboard>/g");

            // CreateAsset بيكتب الملف كـScriptableObject مش كـJSON، فالـimporter بيرفضه
            // ("Could not parse input actions in JSON format"). الصح: ToJson + كتابة + ImportAsset.
            System.IO.File.WriteAllText(Path, asset.ToJson());
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            var check = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Path);
            Debug.Log("INPUT_OK asset_created maps=" + (check != null ? check.actionMaps.Count : 0)
                      + " actions=" + (check != null && check.FindActionMap("Player") != null ? check.FindActionMap("Player").actions.Count : 0)
                      + " path=" + Path);
        }
        catch (Exception e) { Debug.Log("INPUT_FAIL :: " + e.GetType().Name + " " + e.Message); }
    }
}

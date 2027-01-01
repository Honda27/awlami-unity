// CinemachineSetup.cs — كاميرا Cinemachine حقيقية وقت البناء: Brain + Virtual Camera + Impulse Listener.
// الحزمة مثبتة (com.unity.cinemachine) والمشروع بيستخدم using Cinemachine أصلاً، فالكود مكتوب بأنواع مباشرة.
// PhotonPlayerSetup بيدوّر على CinemachineVirtualCamera ويوصل Follow/LookAt بـPlayerCameraRoot —
// فبمجرد ما الـVCam يبقى موجود في المشهد، الربط بيحصل لوحده وقت اللعب.
//
// سطور التحقق: CAM_OK · CAM_SKIP · CAM_FAIL · CAM_SUMMARY

using System;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CinemachineSetup
{
    static readonly string[] Scenes =
    {
        "Assets/_Project/Scenes/Arena_01.unity",
        "Assets/_Project/Scenes/Lobby.unity",
    };

    [MenuItem("Awlamy/إعداد الكاميرا")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        int ok = 0, skip = 0, fail = 0;
        foreach (var path in Scenes)
        {
            try
            {
                if (!System.IO.File.Exists(path)) { Debug.Log("CAM_SKIP scene_missing " + path); skip++; continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                bool changed = Setup(scene);
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    ok++;
                }
                else skip++;
                EditorSceneManager.CloseScene(scene, true);
            }
            catch (Exception e) { Debug.Log("CAM_FAIL " + path + " :: " + e.GetType().Name + " " + e.Message); fail++; }
        }
        Debug.Log($"CAM_SUMMARY ok={ok} skip={skip} fail={fail}");
    }

    static bool Setup(Scene scene)
    {
        Camera cam = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            foreach (var c in go.GetComponentsInChildren<Camera>(true))
            {
                if (c != null && c.CompareTag("MainCamera")) { cam = c; break; }
            }
            if (cam != null) break;
        }
        if (cam == null) { Debug.Log("CAM_SKIP no_main_camera " + scene.name); return false; }

        bool changed = false;

        var brain = cam.GetComponent<CinemachineBrain>();
        if (brain == null)
        {
            brain = cam.gameObject.AddComponent<CinemachineBrain>();
            changed = true;
            Debug.Log("CAM_OK brain_added " + scene.name + " camera=" + cam.name);
        }
        else Debug.Log("CAM_OK brain_present " + scene.name);

        CinemachineVirtualCamera vcam = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            vcam = go.GetComponentInChildren<CinemachineVirtualCamera>(true);
            if (vcam != null) break;
        }

        if (vcam == null)
        {
            var vcamGo = new GameObject("CM vcam1");
            SceneManager.MoveGameObjectToScene(vcamGo, scene);
            vcam = vcamGo.AddComponent<CinemachineVirtualCamera>();
            vcam.Priority = 10;

            var tr = vcam.AddCinemachineComponent<CinemachineTransposer>();
            tr.m_BindingMode = CinemachineTransposer.BindingMode.WorldSpace;
            tr.m_FollowOffset = new Vector3(0f, 2.2f, -4.5f);

            var comp = vcam.AddCinemachineComponent<CinemachineComposer>();
            comp.m_TrackedObjectOffset = new Vector3(0f, 1.4f, 0f);

            vcamGo.AddComponent<CinemachineImpulseListener>();
            changed = true;
            Debug.Log("CAM_OK vcam_added " + scene.name + " body=Transposer aim=Composer impulse_listener=1");
        }
        else Debug.Log("CAM_OK vcam_present " + scene.name);

        // مستمع الاهتزاز لازم يكون على الـVCam
        if (vcam.GetComponent<CinemachineImpulseListener>() == null)
        {
            vcam.gameObject.AddComponent<CinemachineImpulseListener>();
            changed = true;
            Debug.Log("CAM_OK impulse_listener_added " + scene.name);
        }

        return changed;
    }
}

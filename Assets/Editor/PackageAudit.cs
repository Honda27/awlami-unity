// PackageAudit.cs — سطر إثبات واحد لكل أداة مطلوبة: ركبت (بدليل) أو اسمها والسبب.
// القياس من manifest.json + وجود النوع في الأسمبليات المحمّلة. مفيش تخمين.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class PackageAudit
{
    sealed class Item
    {
        public string Name;
        public string Pkg;      // مفتاح manifest أو null
        public string Type;     // نوع بيثبت إن الحزمة محمّلة أو null
        public string Note;     // سبب جاهز لو مش راكبة
    }

    [MenuItem("Awlamy/تدقيق الحزم")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        int ok = 0, skip = 0;
        foreach (var it in Table())
        {
            try
            {
                bool installed = string.IsNullOrEmpty(it.Pkg) || PackageInstalled(it.Pkg);
                bool typeOk = string.IsNullOrEmpty(it.Type) || FindType(it.Type) != null;

                if (installed && typeOk)
                {
                    ok++;
                    Debug.Log($"PKG_OK {it.Name} :: pkg={it.Pkg ?? "مدمجة في Assets"} type={it.Type ?? "-"}");
                }
                else
                {
                    skip++;
                    string why = !installed ? (it.Note ?? "مش في manifest") : "النوع مش موجود: " + it.Type;
                    Debug.Log($"PKG_SKIP {it.Name} :: {why}");
                }
            }
            catch (Exception e) { skip++; Debug.Log($"PKG_SKIP {it.Name} :: خطأ {e.GetType().Name}"); }
        }
        Debug.Log($"PKG_SUMMARY ok={ok} skip={skip} total={ok + skip}");
    }

    static bool PackageInstalled(string key)
    {
        try
        {
            var path = System.IO.Path.Combine("Packages", "manifest.json");
            if (!System.IO.File.Exists(path)) return false;
            return System.IO.File.ReadAllText(path).Contains("\"" + key + "\"");
        }
        catch { return false; }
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

    static IEnumerable<Item> Table()
    {
        yield return new Item { Name = "URP", Pkg = "com.unity.render-pipelines.universal", Type = "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset" };
        yield return new Item { Name = "Shader Graph", Pkg = "com.unity.shadergraph", Type = "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset" };
        yield return new Item { Name = "VFX Graph", Pkg = "com.unity.visualeffectgraph", Type = "UnityEngine.VFX.VisualEffect" };
        yield return new Item { Name = "Post Processing", Pkg = "com.unity.postprocessing", Type = "UnityEngine.Rendering.PostProcessing.PostProcessLayer" };
        yield return new Item { Name = "Decal", Pkg = "com.unity.render-pipelines.universal", Type = "UnityEngine.Rendering.Universal.DecalProjector" };
        yield return new Item { Name = "Terrain Tools", Pkg = "com.unity.terrain-tools", Type = null };
        yield return new Item { Name = "Polybrush", Pkg = "com.unity.polybrush", Type = null };
        yield return new Item { Name = "ProBuilder", Pkg = "com.unity.probuilder", Type = "UnityEngine.ProBuilder.ProBuilderMesh" };
        yield return new Item { Name = "Cinemachine", Pkg = "com.unity.cinemachine", Type = "Cinemachine.CinemachineBrain" };
        yield return new Item { Name = "Animation Rigging", Pkg = "com.unity.animation.rigging", Type = "UnityEngine.Animations.Rigging.Rig" };
        yield return new Item { Name = "Timeline", Pkg = "com.unity.timeline", Type = "UnityEngine.Timeline.TimelineAsset" };
        yield return new Item { Name = "Recorder", Pkg = "com.unity.recorder", Type = null };
        yield return new Item { Name = "DOTween", Pkg = null, Type = "DG.Tweening.DOTween" };
        yield return new Item { Name = "Input System", Pkg = "com.unity.inputsystem", Type = "UnityEngine.InputSystem.InputActionAsset" };
        yield return new Item { Name = "UI Toolkit", Pkg = "com.unity.modules.uielements", Type = "UnityEngine.UIElements.VisualElement" };
        yield return new Item { Name = "TextMeshPro", Pkg = "com.unity.textmeshpro", Type = "TMPro.TextMeshProUGUI" };
        yield return new Item { Name = "Device Simulator", Pkg = "com.unity.device-simulator", Type = null, Note = "مش متاح لإصدار 2022.3 على ريجستري يونتي" };
        yield return new Item { Name = "Mirror", Pkg = null, Type = "Mirror.NetworkBehaviour" };
        yield return new Item { Name = "Photon Fusion", Pkg = "com.exitgames.photonfusion", Type = "Fusion.NetworkRunner", Note = "مش على ريجستري يونتي — بيتحمّل من Photon" };
        yield return new Item { Name = "Unity Netcode", Pkg = "com.unity.netcode.gameobjects", Type = "Unity.Netcode.NetworkBehaviour" };
        yield return new Item { Name = "Relay", Pkg = "com.unity.services.relay", Type = "Unity.Services.Relay.RelayService" };
        yield return new Item { Name = "Lobby", Pkg = "com.unity.services.lobby", Type = "Unity.Services.Lobbies.LobbyService" };
        yield return new Item { Name = "Vivox", Pkg = "com.unity.services.vivox", Type = "Unity.Services.Vivox.VivoxService" };
        yield return new Item { Name = "Nakama", Pkg = "com.heroiclabs.nakama-unity", Type = "Nakama.Client" };
        yield return new Item { Name = "PlayFab", Pkg = null, Type = "PlayFab.PlayFabClientAPI" };
        yield return new Item { Name = "Addressables", Pkg = "com.unity.addressables", Type = "UnityEngine.AddressableAssets.Addressables" };
        yield return new Item { Name = "Localization", Pkg = "com.unity.localization", Type = "UnityEngine.Localization.Settings.LocalizationSettings" };
        yield return new Item { Name = "Memory Profiler", Pkg = "com.unity.memoryprofiler", Type = null };
        yield return new Item { Name = "Profiler", Pkg = "com.unity.modules.profiler", Type = "UnityEngine.Profiling.Profiler" };
        yield return new Item { Name = "Frame Debugger", Pkg = null, Type = null };  // مدمج في المحرر: Window/Analysis/Frame Debugger
        yield return new Item { Name = "UniTask", Pkg = "com.cysharp.unitask", Type = "Cysharp.Threading.Tasks.UniTask" };
        yield return new Item { Name = "Newtonsoft", Pkg = "com.unity.nuget.newtonsoft-json", Type = "Newtonsoft.Json.JsonConvert" };
        yield return new Item { Name = "Zenject", Pkg = "com.svermeulen.extenject", Type = "Zenject.DiContainer" };
        yield return new Item { Name = "AdMob", Pkg = "com.google.ads.mobile", Type = "GoogleMobileAds.Api.MobileAds", Note = "مش على ريجستري يونتي — .unitypackage من Google" };
        yield return new Item { Name = "LevelPlay", Pkg = "com.unity.services.levelplay", Type = null, Note = "مش على ريجستري يونتي — .unitypackage من ironSource" };
        yield return new Item { Name = "Unity IAP", Pkg = "com.unity.purchasing", Type = "UnityEngine.Purchasing.IStoreController" };
        yield return new Item { Name = "Firebase Auth", Pkg = "com.google.firebase.auth", Type = "Firebase.Auth.FirebaseAuth", Note = "مش على ريجستري يونتي — .unitypackage من Google" };
        yield return new Item { Name = "Firebase Firestore", Pkg = "com.google.firebase.firestore", Type = "Firebase.Firestore.FirebaseFirestore", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Firebase Crashlytics", Pkg = "com.google.firebase.crashlytics", Type = "Firebase.Crashlytics.FirebaseCrashlytics", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Firebase Analytics", Pkg = "com.google.firebase.analytics", Type = "Firebase.Analytics.FirebaseAnalytics", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Firebase Remote Config", Pkg = "com.google.firebase.remoteconfig", Type = "Firebase.RemoteConfig.FirebaseRemoteConfig", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Firebase FCM", Pkg = "com.google.firebase.messaging", Type = "Firebase.Messaging.FirebaseMessaging", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Firebase Storage", Pkg = "com.google.firebase.storage", Type = "Firebase.Storage.FirebaseStorage", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Firebase Functions", Pkg = "com.google.firebase.functions", Type = "Firebase.Functions.FirebaseFunctions", Note = "مش على ريجستري يونتي" };
        yield return new Item { Name = "Play Games", Pkg = "com.google.play.games", Type = "GooglePlayGames.PlayGamesPlatform", Note = "مش على ريجستري يونتي + مفيش game ID" };
        yield return new Item { Name = "GameAnalytics", Pkg = "com.gameanalytics.sdk", Type = null, Note = "مش على ريجستري يونتي — .unitypackage" };
    }
}

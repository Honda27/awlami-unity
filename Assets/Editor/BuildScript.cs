// BuildScript.cs — بناء أندرويد بأمر واحد من سطر الأوامر:
//   Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildAndroid
// بيطبع سطر GATE واحد فيه حجم الـAPK بالبايت ونتيجة البناء — ده اللي البوابة بتقراه.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    static string Env(string k) => Environment.GetEnvironmentVariable(k) ?? "";

    public static void BuildAndroid()
    {
        string outDir = Environment.GetEnvironmentVariable("BUILD_OUT_DIR") ?? "build";
        Directory.CreateDirectory(outDir);
        string apk = Path.Combine(outDir, "awlamy-zone.apk");

        // التوقيع بمفتاح b6ae من متغيرات بيئة — مفيش كلمة سر في الكود ولا في الريبو
        string ks = Env("AWLAMI_KEYSTORE_PATH");
        if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = Env("AWLAMI_KEYSTORE_PASSWORD");
            PlayerSettings.Android.keyaliasName = Env("ZONE_KEYSTORE_ALIAS");
            PlayerSettings.Android.keyaliasPass = Env("ZONE_KEYSTORE_PASS");
            Debug.Log("GATE keystore=set path=" + ks);
        }
        else
        {
            Debug.Log("GATE keystore=none (توقيع تصحيح)");
        }

        // ARM64 + IL2CPP + minSdk 26 زي ما المشروع متظبط
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.bundleVersion = Env("AWLAMI_VERSION") is var v && !string.IsNullOrEmpty(v) ? v : PlayerSettings.bundleVersion;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Debug.Log("GATE scenes=" + scenes.Length + " " + string.Join(",", scenes));

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apk,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport rep = BuildPipeline.BuildPlayer(opts);
        BuildSummary s = rep.summary;
        long bytes = File.Exists(apk) ? new FileInfo(apk).Length : -1;
        Debug.Log("GATE apk=" + apk + " apk_bytes=" + bytes + " result=" + s.result +
                  " errors=" + s.totalErrors + " warnings=" + s.totalWarnings +
                  " unity=" + Application.unityVersion);
        if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}

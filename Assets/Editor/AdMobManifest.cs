// AdMobManifest.cs — بيحط AdMob App ID في AndroidManifest بعد توليد Gradle.
// المعرّف جاي من صاحب المشروع (مش مكتوب من عندنا) ومفيش أي سر هنا.
// سطور التحقق: ADMOB_MANIFEST_OK · ADMOB_MANIFEST_SKIP · ADMOB_MANIFEST_FAIL

#if UNITY_ANDROID
using System;
using System.IO;
using UnityEditor.Android;
using UnityEngine;

public class AdMobManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1;

    const string AppId = "ca-app-pub-5593303308001107~7634556084";
    const string Key = "com.google.android.gms.ads.APPLICATION_ID";

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        try
        {
            var manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.Log("ADMOB_MANIFEST_SKIP no_manifest " + manifest); return; }

            var text = File.ReadAllText(manifest);
            if (text.Contains(Key)) { Debug.Log("ADMOB_MANIFEST_OK already_present"); return; }

            var meta = $"        <meta-data android:name=\"{Key}\" android:value=\"{AppId}\" />\n";
            var idx = text.LastIndexOf("</application>", StringComparison.Ordinal);
            if (idx < 0) { Debug.Log("ADMOB_MANIFEST_SKIP no_application_tag"); return; }

            text = text.Insert(idx, meta);
            File.WriteAllText(manifest, text);
            Debug.Log("ADMOB_MANIFEST_OK injected " + Key + " len=" + AppId.Length);
        }
        catch (Exception e) { Debug.Log("ADMOB_MANIFEST_FAIL :: " + e.GetType().Name + " " + e.Message); }
    }
}
#endif

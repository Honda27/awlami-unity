#if UNITY_EDITOR
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// بيضيف android.permission.VIBRATE للـAndroidManifest اللي يونتي بيولّده وقت البناء.
    /// ليه مش ملف manifest في الريبو: مفيش manifest متسجل عندنا، ولو حطينا واحد بيستبدل
    /// اللي يونتي بيبنيه (والـactivity والـtheme بيتكسروا). التعديل هنا على المولَّد نفسه.
    /// </summary>
    public sealed class AndroidVibratePermission : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.LogWarning("GATE_VIBRATE manifest_missing=" + manifest); return; }

            var xml = File.ReadAllText(manifest);
            if (xml.Contains("android.permission.VIBRATE")) { Debug.Log("GATE_VIBRATE already=1"); return; }

            int idx = xml.IndexOf("</manifest>", System.StringComparison.Ordinal);
            if (idx < 0) { Debug.LogWarning("GATE_VIBRATE close_tag_missing=1"); return; }

            xml = xml.Insert(idx, "  <uses-permission android:name=\"android.permission.VIBRATE\" />\n");
            File.WriteAllText(manifest, xml);
            Debug.Log("GATE_VIBRATE added=1 path=" + manifest);
        }
    }
}
#endif

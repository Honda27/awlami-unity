#if UNITY_EDITOR
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// بيضيف android:usesCleartextTraffic="true" على عنصر application في الـAndroidManifest
    /// اللي يونتي بيولّده وقت البناء. من غيره أندرويد بيمنع http، واللعبة بتفتح اللوبي وتفشل
    /// تتصل بالسيرفر (NakamaConfig.scheme = "http"). نفس أسلوب AndroidVibratePermission:
    /// التعديل على المولَّد، مش ملف manifest في الريبو (ملف ثابت بيستبدل اللي يونتي بيبنيه).
    /// </summary>
    public sealed class AndroidCleartextPermission : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.LogWarning("GATE_CLEARTEXT manifest_missing=" + manifest); return; }

            var xml = File.ReadAllText(manifest);
            if (xml.Contains("usesCleartextTraffic")) { Debug.Log("GATE_CLEARTEXT already=1"); return; }

            int app = xml.IndexOf("<application", System.StringComparison.Ordinal);
            if (app < 0) { Debug.LogWarning("GATE_CLEARTEXT application_tag_missing=1"); return; }

            int gt = xml.IndexOf('>', app);
            if (gt < 0) { Debug.LogWarning("GATE_CLEARTEXT application_close_missing=1"); return; }

            bool selfClosing = gt > 0 && xml[gt - 1] == '/';
            int at = selfClosing ? gt - 1 : gt;
            xml = xml.Insert(at, " android:usesCleartextTraffic=\"true\"");
            File.WriteAllText(manifest, xml);
            Debug.Log("GATE_CLEARTEXT added=1 path=" + manifest);
        }
    }
}
#endif

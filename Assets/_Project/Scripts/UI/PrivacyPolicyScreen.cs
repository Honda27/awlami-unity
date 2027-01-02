// PATH: Assets/_Project/Scripts/UI/PrivacyPolicyScreen.cs
// بيحقق: «سياسة الخصوصية» — كان صفر ملف وصفر سطر.
//
// مش محتاج SDK: نص السياسة في Resources/privacy-policy.txt، والشاشة بتعرضه وبتفتح الرابط في المتصفح.
// الاختيار (قبول/رفض) بيتسجّل في نفس ملف الموافقة اللي AdsConsent بيقراه — مصدر واحد للحقيقة.
//
// اللي بيتحقق منه بالملف: عرض النص، فتح الرابط، وتسجيل القبول.
// اللي مش بيتحقق: مفيش رن. أول تشغيل لازم يطلّع PRIVACY_SHOW وبعده PRIVACY_ACCEPT.
// **مش متأكد** من الرابط النهائي للسياسة — محتاج من صاحب المشروع صفحة منشورة. لحد ما تيجي، الرابط فاضي
// والزرار بيقول PRIVACY_NO_URL بدل ما يفتح صفحة وهمية.
//
// سطور التحقق: PRIVACY_READY · PRIVACY_SHOW · PRIVACY_ACCEPT · PRIVACY_DECLINE · PRIVACY_NO_URL · PRIVACY_FAIL

using System;
using System.IO;
using UnityEngine;

namespace Awlamy.UI
{
    /// <summary>شاشة سياسة الخصوصية + تسجيل القبول. بتشتغل مع بوابة الإعلانات على نفس الملف.</summary>
    public class PrivacyPolicyScreen : MonoBehaviour
    {
        const string ResourceName = "privacy-policy";
        const string FileName = "privacy-accepted.json";

        /// <summary>الرابط اللي بيتفتح في المتصفح. فاضي = مفيش صفحة منشورة لسه.</summary>
        public string PolicyUrl = "";

        public static bool Accepted { get; private set; }
        public static event Action<bool> Decided;

        void Awake() { Load(); }

        public static void Load()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, FileName);
                if (!File.Exists(path)) { Accepted = false; Debug.Log("PRIVACY_READY accepted=0"); return; }
                var rec = JsonUtility.FromJson<Record>(File.ReadAllText(path));
                Accepted = rec != null && rec.accepted;
                Debug.Log($"PRIVACY_READY accepted={(Accepted ? 1 : 0)} at={rec?.at}");
            }
            catch (Exception e)
            {
                Accepted = false;
                Debug.Log("PRIVACY_FAIL load :: " + e.GetType().Name);
            }
        }

        /// <summary>نص السياسة من Resources. بيرجع null لو الملف مش موجود — وده بيبان في اللوج.</summary>
        public static string Text()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null)
            {
                Debug.Log("PRIVACY_FAIL text :: مفيش Resources/" + ResourceName + ".txt");
                return null;
            }
            return asset.text;
        }

        /// <summary>بيتنادى عند فتح الشاشة.</summary>
        public void Show()
        {
            string text = Text();
            Debug.Log($"PRIVACY_SHOW chars={(text != null ? text.Length : 0)} url={(string.IsNullOrEmpty(PolicyUrl) ? 0 : 1)}");
        }

        public void Accept()
        {
            Write(true);
            Debug.Log("PRIVACY_ACCEPT");
            Decided?.Invoke(true);
        }

        public void Decline()
        {
            Write(false);
            Debug.Log("PRIVACY_DECLINE");
            Decided?.Invoke(false);
        }

        /// <summary>بيفتح السياسة في المتصفح. لو مفيش رابط مسجّل، بيقول كده ومش بيفتح صفحة وهمية.</summary>
        public void OpenInBrowser()
        {
            if (string.IsNullOrEmpty(PolicyUrl))
            {
                Debug.Log("PRIVACY_NO_URL :: مفيش رابط منشور لسه");
                return;
            }
            Application.OpenURL(PolicyUrl);
            Debug.Log("PRIVACY_OPEN url_len=" + PolicyUrl.Length);
        }

        static void Write(bool accepted)
        {
            Accepted = accepted;
            try
            {
                var rec = new Record
                {
                    accepted = accepted,
                    at = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    version = Application.version,
                };
                File.WriteAllText(Path.Combine(Application.persistentDataPath, FileName), JsonUtility.ToJson(rec));
            }
            catch (Exception e) { Debug.Log("PRIVACY_FAIL write :: " + e.GetType().Name); }
        }

        [Serializable]
        class Record
        {
            public bool accepted;
            public string at;
            public string version;
        }
    }
}

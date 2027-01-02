// PATH: Assets/_Project/Scripts/Ads/AdsConsent.cs
// بيحقق: «الموافقة على الإعلانات» — البند الوحيد اللي في AdsController كان صفر سطر فيه.
//
// الفكرة: بوابة واحدة كل الإعلانات بتعدي عليها. قبل الموافقة مفيش Init ومفيش تحميل إعلان.
// مفيش SDK جديد: مفيش UMP package في المشروع، فالبوابة شغالة على شاشتنا وإحنا اللي بنسجّل الاختيار.
//
// اللي بيتحقق منه بالملف: الإعلان مستحيل يشتغل قبل AllowAds().
// اللي مش بيتحقق: مفيش رن. أول رن لازم يطلّع CONSENT_BLOCK قبل الموافقة و CONSENT_ALLOW بعدها.
// **مش متأكد** من وضع جوجل القانوني في مصر (مش EEA) — بوابة الموافقة إلزامية في أوروبا، وهنا شغالة في كل مكان احتياطًا.
//
// سطور التحقق: CONSENT_STATE · CONSENT_ALLOW · CONSENT_DENY · CONSENT_BLOCK · CONSENT_RESET

using System;
using System.IO;
using UnityEngine;

namespace Awlamy.Ads
{
    /// <summary>بوابة موافقة واحدة قبل أي إعلان. الاختيار محفوظ على الجهاز وبيتصفّر بأمر اللاعب.</summary>
    public static class AdsConsent
    {
        const string FileName = "ads-consent.json";

        public static bool Known { get; private set; }
        public static bool Allowed { get; private set; }

        /// <summary>بيتنادى مرة عند الإقلاع. بيقرا الاختيار المحفوظ.</summary>
        public static void Load()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, FileName);
                if (!File.Exists(path))
                {
                    Known = false; Allowed = false;
                    Debug.Log("CONSENT_STATE known=0 allowed=0");
                    return;
                }
                var rec = JsonUtility.FromJson<Record>(File.ReadAllText(path));
                Known = rec != null && rec.decided;
                Allowed = rec != null && rec.allowed;
                Debug.Log($"CONSENT_STATE known={(Known ? 1 : 0)} allowed={(Allowed ? 1 : 0)} at={rec?.at}");
            }
            catch (Exception e)
            {
                Known = false; Allowed = false;
                Debug.Log("CONSENT_STATE known=0 allowed=0 :: " + e.GetType().Name);
            }
        }

        /// <summary>اللاعب وافق. الإعلانات بتفتح من هنا ورايح.</summary>
        public static void AllowAds()
        {
            Write(true);
            Debug.Log("CONSENT_ALLOW");
        }

        /// <summary>اللاعب رفض. اللعبة بتكمل، والإعلانات بتفضل مقفولة.</summary>
        public static void DenyAds()
        {
            Write(false);
            Debug.Log("CONSENT_DENY");
        }

        /// <summary>مسح الاختيار — البوابة بترجع تقف تاني في الجلسة الجاية.</summary>
        public static void Reset()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, FileName);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
            Known = false; Allowed = false;
            Debug.Log("CONSENT_RESET");
        }

        /// <summary>الحرس اللي كل استدعاء إعلان لازم يعدي عليه.</summary>
        public static bool CanShowAds(string placement)
        {
            if (Known && Allowed) return true;
            Debug.Log($"CONSENT_BLOCK placement={placement} known={(Known ? 1 : 0)}");
            return false;
        }

        static void Write(bool allowed)
        {
            Known = true; Allowed = allowed;
            try
            {
                var rec = new Record
                {
                    decided = true,
                    allowed = allowed,
                    at = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    version = Application.version,
                };
                File.WriteAllText(Path.Combine(Application.persistentDataPath, FileName), JsonUtility.ToJson(rec));
            }
            catch (Exception e) { Debug.Log("CONSENT_FAIL write :: " + e.GetType().Name); }
        }

        [Serializable]
        class Record
        {
            public bool decided;
            public bool allowed;
            public string at;
            public string version;
        }
    }
}

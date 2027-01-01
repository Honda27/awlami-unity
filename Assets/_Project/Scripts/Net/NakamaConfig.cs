// NakamaConfig.cs — إعدادات سيرفر ناكاما في أصل واحد، مش مدفونة في الكود.
// الـserverKey مش سر عميل بالمعنى الحرفي (بيتبعت مع كل طلب من اللعبة)، بس برضه
// مش بيتحط في الكود عشان نقدر نغيّره من غير بناء.
using UnityEngine;

namespace Awlamy.Net
{
    [CreateAssetMenu(fileName = "NakamaConfig", menuName = "Awlamy/Nakama Config")]
    public class NakamaConfig : ScriptableObject
    {
        [Header("السيرفر")]
        public string scheme = "https";
        public string host = "nl-ams04.altare.global";
        public int port = 30957;
        // مفتاح السيرفر مش بيتحط في البناء: اللي بيفك الـAPK بيقراه. بيتقرأ وقت التشغيل من
        // (١) الحقل ده لو متعبّى، (٢) متغير البيئة AWLAMY_NAKAMA_KEY، (٣) ملف nakama.key في
        // persistentDataPath. لو مفيش ولا واحد، الاتصال مايبدأش وبيتكتب خطأ واضح.
        [Tooltip("سيبه فاضي في البناء — بيتقرأ وقت التشغيل")]
        public string serverKey = "";

        [Header("اللعب")]
        [Tooltip("أقصى عدد لاعبين في الماتش")]
        public int maxPlayers = 100;   // ١-١: رقم واحد للمشروع كله

        [Tooltip("يشغّل اختبار الاتصال والغرفة أول ما اللعبة تقوم — يتقفل قبل النشر")]
        public bool runSelfTestOnStart = true;

        public bool IsComplete =>
            !string.IsNullOrEmpty(host) && port > 0 && !string.IsNullOrEmpty(ResolveServerKey());

        public string ResolveServerKey()
        {
            if (!string.IsNullOrEmpty(serverKey)) return serverKey;

            var env = System.Environment.GetEnvironmentVariable("AWLAMY_NAKAMA_KEY");
            if (!string.IsNullOrEmpty(env)) return env.Trim();

            try
            {
                var path = System.IO.Path.Combine(Application.persistentDataPath, "nakama.key");
                if (System.IO.File.Exists(path))
                {
                    var key = System.IO.File.ReadAllText(path).Trim();
                    if (key.Length > 0) return key;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[NakamaConfig] nakama.key مقروءش: " + e.Message);
            }
            return string.Empty;
        }
    }
}

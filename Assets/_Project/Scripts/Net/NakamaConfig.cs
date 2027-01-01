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
        public string scheme = "http";
        public string host = "nl-ams04.altare.global";
        public int port = 30957;
        [Tooltip("مفتاح السيرفر — الافتراضي في ناكاما defaultkey لين ما يتغيّر")]
        public string serverKey = "defaultkey";

        [Header("اللعب")]
        [Tooltip("أقصى عدد لاعبين في الماتش")]
        public int maxPlayers = 100;   // ١-١: رقم واحد للمشروع كله

        [Tooltip("يشغّل اختبار الاتصال والغرفة أول ما اللعبة تقوم — يتقفل قبل النشر")]
        public bool runSelfTestOnStart = true;

        public bool IsComplete =>
            !string.IsNullOrEmpty(host) && port > 0 && !string.IsNullOrEmpty(serverKey);
    }
}

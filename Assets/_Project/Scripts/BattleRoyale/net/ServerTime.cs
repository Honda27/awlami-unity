// ServerTime.cs — وقت السيرفر بدل ساعة الجهاز.
// ملف جديد. مابيلمسش أي ملف موجود ومابيعتمدش على أي SDK.
//
// الطريقة: طلب HTTP لأي عنوان سيرفر، وقراءة ترويسة `Date` من الرد.
// الفرق بينها وبين ساعة الجهاز = الإزاحة. بتتحفظ، وبتتحدّث كل _resyncSeconds.
//
// لو مفيش سيرفر أو الطلب فشل: بيرجع لساعة الجهاز، وبيعلّم `IsSynced = false`.
// المهام والأسبوعي واليومي بياخدوا الوقت من هنا — مش من DateTime.Now.
//
// سطور التحقق: SERVERTIME sync=1 offset_ms=… source=… · SERVERTIME sync=0 fallback=device

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Awlamy.BattleRoyale.Net
{
    public sealed class ServerTime : MonoBehaviour
    {
        public static ServerTime Instance { get; private set; }

        [Header("المصدر")]
        [Tooltip("أي عنوان بيرجّع ترويسة Date — عنوان Nakama مثلاً")]
        [SerializeField] string _url = "https://nl-ams04.altare.global:30957";
        [SerializeField] int _resyncSeconds = 600;
        [SerializeField] int _timeoutSeconds = 6;

        [Header("الحماية")]
        [Tooltip("لو الإزاحة أكبر من كده، بنعتبرها غلط ومش بنستخدمها")]
        [SerializeField] long _maxSaneOffsetMs = 1000L * 60 * 60 * 24 * 365;

        public bool IsSynced { get; private set; }
        public long OffsetMs { get; private set; }

        /// <summary>الوقت الموثوق — سيرفر لو متزامن، وإلا ساعة الجهاز.</summary>
        public DateTime UtcNow => DateTime.UtcNow.AddMilliseconds(OffsetMs);
        public DateTime Now => UtcNow.ToLocalTime();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (string.IsNullOrEmpty(_url))
                Debug.LogWarning("SERVERTIME no_url — هيشتغل على ساعة الجهاز");
        }

        void Start()
        {
            StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            while (true)
            {
                yield return Sync();
                yield return new WaitForSecondsRealtime(_resyncSeconds);
            }
        }

        public IEnumerator Sync()
        {
            if (string.IsNullOrEmpty(_url))
            {
                MarkFallback("no_url");
                yield break;
            }

            using (var req = UnityWebRequest.Head(_url))
            {
                req.timeout = _timeoutSeconds;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    MarkFallback($"http_{req.responseCode}");
                    yield break;
                }

                string dateHeader = req.GetResponseHeader("Date");
                if (string.IsNullOrEmpty(dateHeader) ||
                    !DateTime.TryParse(dateHeader, null,
                        System.Globalization.DateTimeStyles.AdjustToUniversal, out var serverUtc))
                {
                    MarkFallback("no_date_header");
                    yield break;
                }

                long offset = (long)(serverUtc - DateTime.UtcNow).TotalMilliseconds;
                if (Math.Abs(offset) > _maxSaneOffsetMs)
                {
                    MarkFallback("offset_insane");
                    yield break;
                }

                OffsetMs = offset;
                IsSynced = true;
                Debug.Log($"SERVERTIME sync=1 offset_ms={offset} source=header url={_url}");
            }
        }

        void MarkFallback(string reason)
        {
            IsSynced = false;
            OffsetMs = 0;
            Debug.Log($"SERVERTIME sync=0 fallback=device reason={reason}");
        }

        /// <summary>بتتنادى من خدمات المهام/التقدم بدل DateTime.Now.</summary>
        public DateTime ForDailyReset() => IsSynced ? Now : DateTime.Now;

        public string Summary()
        {
            var s = $"synced={(IsSynced ? 1 : 0)} offset_ms={OffsetMs}";
            Debug.Log($"SERVERTIME_STATE {s}");
            return s;
        }
    }
}

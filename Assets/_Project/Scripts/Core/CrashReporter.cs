// PATH: Assets/_Project/Scripts/Core/CrashReporter.cs
// بيحقق: «تتبع الأعطال» — البند اللي كان صفر Firebase وصفر Crashlytics.
//
// بدل ما نركّب Firebase (مش في manifest، ومش عايزين حزمة جديدة على العميل):
// بنلتقط الخطأ على الجهاز، بنخزّنه، وبنرفعه على مخزن ناكاما أول ما اللاعب يدخل تاني.
// CrashReport المدمج في يونتي بيتقرا بعد الإقلاع لو اللعبة وقعت في الجلسة اللي فاتت.
//
// اللي بيتحقق منه بالملف: التقاط + تخزين محلي بسقف ٢٠ ملف + رفع عند الاتصال.
// اللي مش بيتحقق: مفيش رن ومفيش crash حقيقي. أول انهيار لازم يطلّع CRASH_SAVED وبعده CRASH_UPLOAD ok=1.
//
// نسخة ٢ بعد مراجعة ٢ يناير: النص بيتنضّف من أي بريد أو توكن قبل التخزين والرفع.
//
// سطور التحقق: CRASH_READY · CRASH_SAVED · CRASH_UPLOAD · CRASH_FAIL · CRASH_PREV

using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using Awlamy.Net;
using Nakama;
using UnityEngine;

namespace Awlamy.Core
{
    /// <summary>التقاط الأعطال على الجهاز ورفعها للسيرفر بعد الإقلاع. مفيش اعتماد على خدمة خارجية.</summary>
    public class CrashReporter : MonoBehaviour
    {
        const int MaxFiles = 20;
        const string Collection = "crashes";
        const string Prefix = "crash-";

        static CrashReporter _instance;
        NakamaLobbyProvider _provider;

        void Awake()
        {
            if (_instance != null) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            Application.logMessageReceived += OnLog;
            Debug.Log($"CRASH_READY dir={Application.persistentDataPath} max={MaxFiles}");
            ReportPrevious();
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (_instance == this) _instance = null;
        }

        void OnLog(string condition, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            Save(type.ToString(), condition, stack);
        }

        void Save(string kind, string message, string stack)
        {
            try
            {
                string dir = Application.persistentDataPath;
                Directory.CreateDirectory(dir);

                var rec = new Record
                {
                    kind = kind,
                    message = Scrub(message),
                    stack = Scrub(stack),
                    version = Application.version,
                    device = SystemInfo.deviceModel,
                    os = SystemInfo.operatingSystem,
                    at = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                };

                string name = Prefix + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json";
                File.WriteAllText(Path.Combine(dir, name), JsonUtility.ToJson(rec));
                Debug.Log($"CRASH_SAVED kind={kind} file={name}");
                Trim(dir);
            }
            catch (Exception e) { Debug.Log("CRASH_FAIL save :: " + e.GetType().Name); }
        }

        /// <summary>بيشيل أي حاجة شبه بريد أو توكن قبل التخزين.
        /// رسالة خطأ شبكة ممكن تطبع payload فيه توكن — ومش عايزينه يترفع للسيرفر.</summary>
        static string Scrub(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length > 4000) s = s.Substring(0, 4000);
            s = Regex.Replace(s, @"[\w.+-]+@[\w-]+\.[\w.]+", "[email]");
            s = Regex.Replace(s, @"eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{5,}", "[jwt]");
            s = Regex.Replace(s, @"(?i)(token|bearer|authorization|password|secret)\s*[=:]\s*\S+", "$1=[redacted]");
            return s;
        }

        void Trim(string dir)
        {
            try
            {
                var files = new DirectoryInfo(dir).GetFiles(Prefix + "*.json");
                if (files.Length <= MaxFiles) return;
                Array.Sort(files, (a, b) => a.CreationTimeUtc.CompareTo(b.CreationTimeUtc));
                for (int i = 0; i < files.Length - MaxFiles; i++) files[i].Delete();
            }
            catch { }
        }

        /// <summary>يونتي بيحفظ تقرير آخر انهيار لوحده. بنقراه ونحوله لملف عادي.</summary>
        void ReportPrevious()
        {
            try
            {
                var prev = CrashReport.reports;
                if (prev == null || prev.Length == 0) return;
                var r = prev[prev.Length - 1];
                var full = r.text ?? "";
                Save("CrashReport", "crash", string.IsNullOrEmpty(full) ? "no_stack_text" : full);
                Debug.Log("CRASH_PREV found=" + prev.Length);
            }
            catch (Exception e) { Debug.Log("CRASH_FAIL prev :: " + e.GetType().Name); }
        }

        /// <summary>بيتنادى بعد الدخول. بيرفع الملفات اللي على الجهاز وبيمسحها بعد النجاح.</summary>
        public void UploadPending(NakamaLobbyProvider provider)
        {
            _provider = provider;
            if (_provider == null || _provider.Client == null || _provider.Session == null) return;
            StartCoroutine(UploadRoutine());
        }

        IEnumerator UploadRoutine()
        {
            string dir = Application.persistentDataPath;
            FileInfo[] files;
            try { files = new DirectoryInfo(dir).GetFiles(Prefix + "*.json"); }
            catch { yield break; }

            foreach (var f in files)
            {
                string body;
                try { body = File.ReadAllText(f.FullName); } catch { continue; }

                var obj = new WriteStorageObject
                {
                    Collection = Collection,
                    Key = f.Name.Replace(".json", ""),
                    Value = body,
                    PermissionRead = 0,   // مفيش قراءة من أي لاعب
                    PermissionWrite = 0,  // مفيش كتابة من أي لاعب — السيرفر بس
                };

                var task = _provider.Client.WriteStorageObjectsAsync(_provider.Session, new[] { obj });
                while (!task.IsCompleted) yield return null;

                if (task.IsFaulted)
                {
                    Debug.Log("CRASH_FAIL upload :: " + task.Exception?.GetBaseException().Message);
                    yield break;   // بنسيب الباقي على الجهاز للمرة الجاية
                }

                Debug.Log($"CRASH_UPLOAD ok=1 file={f.Name} bytes={body.Length}");
                try { f.Delete(); } catch { }
            }
        }

        [Serializable]
        class Record
        {
            public string kind;
            public string message;
            public string stack;
            public string version;
            public string device;
            public string os;
            public string at;
        }
    }
}

// SupportReporter.cs — بلاغ لاعب أو مشكلة، بيلقط آخر اللوج وبيانات الجهاز.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// بيلمّ:
//   آخر ٢٠٠ سطر من اللوج · موديل الجهاز ونظامه وذاكرته · مقاس الشاشة
//   إصدار اللعبة · معرّف اللاعب · التصنيف · وصف مكتوب
// وبيحفظهم في ملف واحد بكود قصير، وبيطبع الكود في اللوج.
//
// الحفظ: {persistentDataPath}/reports/{code}.txt
//
// سطور التحقق: SUPPORT_READY · SUPPORT_REPORT · SUPPORT_CODE · SUPPORT_REJECT

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Awlamy.BattleRoyale.Support
{
    public sealed class SupportReporter : MonoBehaviour
    {
        public enum Category { Bug = 0, PlayerReport = 1, Abuse = 2, Other = 3 }

        [Header("اللوج")]
        [SerializeField] int _maxLogLines = 200;
        [Tooltip("بلاغ تلقائي عند أي استثناء غير متوقع (من Sentry: capture الاستثناءات)")]
        [SerializeField] bool _autoReportExceptions = true;
        [Tooltip("لقطة شاشة مع البلاغ (Sentry CaptureFeedback addScreenshot)")]
        [SerializeField] bool _withScreenshot = true;

        readonly Queue<string> _log = new Queue<string>();
        readonly Queue<string> _breadcrumbs = new Queue<string>();
        string _dir;

        public string LastCode { get; private set; } = "";

        void Awake()
        {
            _dir = Path.Combine(Application.persistentDataPath, "reports");
            try { Directory.CreateDirectory(_dir); } catch { /* مش مشكلة */ }
            Application.logMessageReceived += OnLog;
            Debug.Log($"SUPPORT_READY dir={_dir} max_lines={_maxLogLines}");
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (_log.Count >= _maxLogLines) _log.Dequeue();
            _log.Enqueue($"[{DateTime.UtcNow:HH:mm:ss}] [{type}] {condition}");

            if (type == LogType.Exception && _autoReportExceptions)
            {
                string code = Write(Category.Bug, "استثناء غير متوقع: " + condition, "", "auto_exception");
                Debug.Log($"SUPPORT_AUTO code={code} exception={condition}");
            }
        }

        /// <summary>خطوة في مسار اللاعب — بتتحفظ مع البلاغ (زي breadcrumbs في Sentry).</summary>
        public void Breadcrumb(string step)
        {
            if (string.IsNullOrEmpty(step)) return;
            if (_breadcrumbs.Count >= 20) _breadcrumbs.Dequeue();
            _breadcrumbs.Enqueue($"[{DateTime.UtcNow:HH:mm:ss}] {step}");
        }

        /// <summary>بلاغ عام: مشكلة أو اقتراح.</summary>
        public string Report(Category category, string description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                Debug.Log("SUPPORT_REJECT reason=empty_description");
                return "";
            }
            return Write(category, description, "", "");
        }

        /// <summary>بلاغ على لاعب تاني.</summary>
        public string ReportPlayer(string reportedId, string reason, string description)
        {
            if (string.IsNullOrWhiteSpace(reportedId))
            {
                Debug.Log("SUPPORT_REJECT reason=no_player");
                return "";
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                Debug.Log("SUPPORT_REJECT reason=no_reason");
                return "";
            }
            return Write(Category.PlayerReport, description, reportedId, reason);
        }

        string Write(Category category, string description, string reportedId, string reason)
        {
            string code = MakeCode();
            var sb = new StringBuilder();
            sb.AppendLine("AWLAMY SUPPORT REPORT");
            sb.AppendLine($"code={code}");
            sb.AppendLine($"utc={DateTime.UtcNow:O}");
            sb.AppendLine($"category={category}");
            sb.AppendLine($"player={LocalId()}");
            sb.AppendLine($"reported={reportedId}");
            sb.AppendLine($"reason={reason}");
            sb.AppendLine($"device={SystemInfo.deviceModel}");
            sb.AppendLine($"os={SystemInfo.operatingSystem}");
            sb.AppendLine($"memory_mb={SystemInfo.systemMemorySize}");
            sb.AppendLine($"gpu={SystemInfo.graphicsDeviceName}");
            sb.AppendLine($"screen={Screen.width}x{Screen.height}");
            sb.AppendLine($"app={Application.version}");
            sb.AppendLine($"unity={Application.unityVersion}");
            sb.AppendLine("---- description ----");
            sb.AppendLine(description);
            sb.AppendLine("---- breadcrumbs ----");
            foreach (var b in _breadcrumbs) sb.AppendLine(b);
            sb.AppendLine("---- last log ----");
            foreach (var line in _log) sb.AppendLine(line);

            string path = Path.Combine(_dir, code + ".txt");
            try
            {
                File.WriteAllText(path, sb.ToString());
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SUPPORT_WRITE_FAIL {e.Message}");
                return "";
            }

            LastCode = code;
            if (_withScreenshot) CaptureScreenshot(code);
            Debug.Log($"SUPPORT_REPORT code={code} category={category} reported={reportedId} lines={_log.Count} crumbs={_breadcrumbs.Count} path={path}");
            Debug.Log($"SUPPORT_CODE {code}");
            return code;
        }

        void CaptureScreenshot(string code)
        {
            try
            {
                string png = Path.Combine(_dir, code + ".png");
                ScreenCapture.CaptureScreenshot(png);
                Debug.Log($"SUPPORT_SHOT path={png}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SUPPORT_SHOT_FAIL {e.Message}");
            }
        }

        static string MakeCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rng = new System.Random();
            var s = new char[6];
            for (int i = 0; i < s.Length; i++) s[i] = chars[rng.Next(chars.Length)];
            return "RPT-" + new string(s);
        }

        static string LocalId()
        {
            var p = Mirror.NetworkClient.localPlayer;
            return p != null ? p.netId.ToString() : "offline";
        }

        /// <summary>الكود يتنسخ للحافظة عشان اللاعب يبعته.</summary>
        public void CopyCodeToClipboard()
        {
            if (string.IsNullOrEmpty(LastCode)) return;
            GUIUtility.systemCopyBuffer = LastCode;
            Debug.Log($"SUPPORT_COPY code={LastCode}");
        }

        public string Summary()
        {
            var s = $"last_code={(LastCode.Length == 0 ? "-" : LastCode)} buffered={_log.Count}";
            Debug.Log($"SUPPORT_STATE {s}");
            return s;
        }
    }
}

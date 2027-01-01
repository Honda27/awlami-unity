#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// بوابة التوقيع: بعد ما الـAPK يتولد، بتقرأ شهادة التوقيع من جوه الملف نفسه
    /// (APK Signing Block — v2/v3) وبتقارنها ببصمة b6ae. لو مختلفة البناء بيفشل.
    /// مش محتاجة apksigner ولا صلاحية workflow — كود إديتور عادي بيتبني مع المشروع.
    /// الرقم المرجعي مقروء من الـAPK المنشور: vc304 وvc306 في Honda27/awlami-zone — نفس البصمة.
    /// </summary>
    public sealed class CertFingerprintGate : IPostprocessBuildWithReport
    {
        public const string ReferenceSha256 = "b6ae5c98290230922dc2e36b5838436ab9db48d1156d42761430a78e1950ce09";

        const int TailBytes = 4 * 1024 * 1024;   // الـsigning block بيقعد في آخر الملف، وأصغر من كده بكتير
        const uint IdV2 = 0x7109871a;
        const uint IdV3 = 0xf05368c0;

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            string path = report.summary.outputPath;
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("GATE_CERT skipped=1 reason=not_apk path=" + path);
                return;
            }
            if (!File.Exists(path))
            {
                Debug.LogError("GATE_CERT apk_missing=1 path=" + path);
                throw new BuildFailedException("APK مش موجود بعد البناء: " + path);
            }

            string fp = null;
            try { fp = ReadSignerSha256(path); }
            catch (Exception e) { Debug.LogError("GATE_CERT read_threw=" + e.GetType().Name + " " + e.Message); }

            Debug.Log("GATE cert_fp_apk=" + (fp ?? "none"));
            if (fp == ReferenceSha256)
            {
                Debug.Log("GATE cert_fingerprint_match=1");
                return;
            }

            Debug.LogError("GATE cert_fingerprint_match=0 expected=" + ReferenceSha256 + " got=" + (fp ?? "none"));
            throw new BuildFailedException("توقيع الـAPK مش b6ae — البناء مرفوض (expected " + ReferenceSha256 + " got " + (fp ?? "none") + ")");
        }

        static string ReadSignerSha256(string apkPath)
        {
            using (var fs = new FileStream(apkPath, FileMode.Open, FileAccess.Read))
            {
                long start = Math.Max(0, fs.Length - TailBytes);
                fs.Seek(start, SeekOrigin.Begin);
                var tail = new byte[fs.Length - start];
                int read = 0;
                while (read < tail.Length)
                {
                    int n = fs.Read(tail, read, tail.Length - read);
                    if (n <= 0) break;
                    read += n;
                }

                int m = LastIndexOf(tail, Encoding.ASCII.GetBytes("APK Sig Block 42"));
                if (m < 8) return null;

                long size2 = BitConverter.ToInt64(tail, m - 8);
                long blockStart = m + 16 - (size2 + 8);
                if (blockStart < 0 || blockStart > m) return null;

                long p = blockStart + 8;
                long end = m - 8;
                while (p + 12 <= end)
                {
                    long len = BitConverter.ToInt64(tail, (int)p); p += 8;
                    uint id = BitConverter.ToUInt32(tail, (int)p); p += 4;
                    long vlen = len - 4;
                    if (vlen < 0 || p + vlen > end) break;
                    if (id == IdV2 || id == IdV3)
                    {
                        string fp = ScanCerts(tail, (int)p, (int)vlen);
                        if (!string.IsNullOrEmpty(fp)) return fp;
                    }
                    p += vlen;
                }
            }
            return null;
        }

        static string ScanCerts(byte[] buf, int off, int len)
        {
            int end = off + len;
            for (int i = off; i + 6 < end; i++)
            {
                if (buf[i] != 0x30 || buf[i + 1] != 0x82) continue;
                int derLen = ((buf[i + 2] << 8) | buf[i + 3]) + 4;
                if (i + derLen > end) continue;
                // جوه الـcertificate: tbsCertificate بيبدأ 30 82 كمان — علامة كافية لتمييزه عن أي بيانات تانية
                if (buf[i + 4] != 0x30 || buf[i + 5] != 0x82) continue;
                using (var sha = SHA256.Create())
                {
                    var hash = sha.ComputeHash(buf, i, derLen);
                    var sb = new StringBuilder(hash.Length * 2);
                    for (int k = 0; k < hash.Length; k++) sb.Append(hash[k].ToString("x2"));
                    return sb.ToString();
                }
            }
            return null;
        }

        static int LastIndexOf(byte[] haystack, byte[] needle)
        {
            for (int i = haystack.Length - needle.Length; i >= 0; i--)
            {
                bool ok = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j]) { ok = false; break; }
                }
                if (ok) return i;
            }
            return -1;
        }
    }
}
#endif

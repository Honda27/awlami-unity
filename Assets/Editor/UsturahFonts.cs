// PATH: Assets/Editor/UsturahFonts.cs
// خطوط Usturah (٢٠ خط عربي للعناوين). الرخصة v1.0: الاستخدام التجاري والتضمين في اللعبة مسموح،
// ورفع الملفات في مكان تاني كتنزيل ممنوع — والمستودع عام، فالملفات **مش متدفوعة**.
//
// عشان كده الجلب نفسه بقى هنا في C#: RequireForBuild بتحمّل الـzip من الصفحة الرسمية، بتفكّه،
// بتتحقق إن العدد ٢٠، وبتبني TMP assets للعناوين. أي فشل بيرمي استثناء بسبب مكتوب،
// وBuildScript بينادي عليها في مسار البناء فالبوابلة تفشل — من غير أي تعديل في الوركفلو.
//
// سطور التحقق: GATE_FONT usturah_fetch fonts=<n> bytes=<n>
//              GATE_FONT usturah_built=<n> fail=<n> total=<n>
//              GATE_FONT usturah_fail=<reason>   (وبعده EditorApplication.Exit(1))

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Awlamy.EditorTools
{
    public static class UsturahFonts
    {
        public const string DIR    = "Assets/Vendor/Fonts/Usturah";
        public const string OUTDIR = "Assets/_Project/Fonts/Usturah";

        /// <summary>عدد خطوط الباكدج الرسمي — ٢٠. أي رقم تاني = تنزيل ناقص أو ملفات زيادة.</summary>
        public const int EXPECTED_FONTS = 20;

        const string PAGE = "https://astrasolve.itch.io/usturah-arabic-fonts";
        const string UA = "awlami-unity-build/1.0";

        // 190 نقطة عربية لكل خط: 65 أساسي + 125 شكل عرض B. الأطلس ١٠٢٤ بيسعها.
        const int FETCH_ATTEMPTS = 3;
        const int FETCH_DELAY_MS = 5000;

        const int ATLAS = 1024;
        const int SAMPLING = 90;
        const int PADDING = 9;

        /// <summary>
        /// نسخة البناء. مش إضافية: لو الخطوط ناقصة بتحمّلها، ولو التحميل فشل بترمي بسبب مكتوب
        /// فالبناء بيفشل بصوت عالي (BuildScript بيحوّلها لـEditorApplication.Exit(1)).
        /// </summary>
        public static void RequireForBuild()
        {
            if (CountFonts() != EXPECTED_FONTS) FetchWithRetries();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int found = CountFonts();
            if (found != EXPECTED_FONTS)
                throw new Exception("usturah_count=" + found + " expected=" + EXPECTED_FONTS + " dir=" + DIR);

            int built = Build(false);
            if (built != EXPECTED_FONTS)
                throw new Exception("usturah_built=" + built + " expected=" + EXPECTED_FONTS);
        }

        [MenuItem("Awlamy/UI/Build Usturah Heading Fonts")]
        public static void Apply()
        {
            if (CountFonts() != EXPECTED_FONTS)
            {
                try { Fetch(); }
                catch (Exception e) { Debug.LogError("GATE_FONT usturah_fail=" + e.Message); return; }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            Build(true);
        }

        /// <summary>
        /// ٣ محاولات بفاصل ٥ ثواني. كل محاولة بتطبع رقمها ونتيجتها، ولو التلاتة فشلوا
        /// الاستثناء بيحمل سبب آخر محاولة. عثرة شبكة واحدة مش سبب كافٍ لوقف البناء،
        /// وثلاث عثرات = سبب حقيقي فالبناء يفشل.
        /// </summary>
        static void FetchWithRetries()
        {
            string last = null;

            for (int attempt = 1; attempt <= FETCH_ATTEMPTS; attempt++)
            {
                try
                {
                    Fetch();
                    Debug.Log("GATE_FONT usturah_attempt=" + attempt + "/" + FETCH_ATTEMPTS
                              + " result=ok fonts=" + CountFonts());
                    return;
                }
                catch (Exception e)
                {
                    last = e.Message;
                    Debug.LogWarning("GATE_FONT usturah_attempt=" + attempt + "/" + FETCH_ATTEMPTS
                                     + " result=fail reason=" + last);
                    if (attempt < FETCH_ATTEMPTS) System.Threading.Thread.Sleep(FETCH_DELAY_MS);
                }
            }

            throw new Exception("fetch_failed_after=" + FETCH_ATTEMPTS + " attempts reason=" + last);
        }

        static int CountFonts()
        {
            if (!Directory.Exists(DIR)) return 0;
            var f = Directory.GetFiles(DIR, "*.ttf");
            return f == null ? 0 : f.Length;
        }

        // ── الجلب ────────────────────────────────────────────────────

        static void Fetch()
        {
            using (var http = new HttpClient())
            {
                http.Timeout = TimeSpan.FromMinutes(5);
                http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UA);

                string page;
                try { page = http.GetStringAsync(PAGE).GetAwaiter().GetResult(); }
                catch (Exception e) { throw new Exception("page_fetch " + e.Message); }
                if (string.IsNullOrEmpty(page) || page.IndexOf("usturah", StringComparison.OrdinalIgnoreCase) < 0)
                    throw new Exception("page_empty");

                string token  = First(page, "name=\"csrf_token\" value=\"([^\"]+)\"");
                string upload = First(page, "upload_id=\"([0-9]+)\"");
                if (string.IsNullOrEmpty(token))  throw new Exception("no_csrf_token");
                if (string.IsNullOrEmpty(upload)) throw new Exception("no_upload_id");

                string json;
                try
                {
                    using (var req = new HttpRequestMessage(HttpMethod.Post,
                               PAGE + "/file/" + upload + "?source=game_download"))
                    {
                        req.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
                        req.Headers.Referrer = new Uri(PAGE);
                        req.Content = new FormUrlEncodedContent(
                            new Dictionary<string, string> { { "csrf_token", token } });
                        var resp = http.SendAsync(req).GetAwaiter().GetResult();
                        json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    }
                }
                catch (Exception e) { throw new Exception("download_url_post " + e.Message); }

                string zipUrl = First(json, "\"url\"\\s*:\\s*\"([^\"]+)\"");
                if (string.IsNullOrEmpty(zipUrl)) throw new Exception("no_download_url");
                zipUrl = zipUrl.Replace("\\/", "/");

                byte[] bytes;
                try { bytes = http.GetByteArrayAsync(zipUrl).GetAwaiter().GetResult(); }
                catch (Exception e) { throw new Exception("zip_download " + e.Message); }
                if (bytes == null || bytes.Length < 1000000)
                    throw new Exception("zip_too_small bytes=" + (bytes == null ? 0 : bytes.Length));

                Directory.CreateDirectory(DIR);
                int copied = 0;
                bool license = false;

                using (var ms = new MemoryStream(bytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    foreach (var entry in zip.Entries)
                    {
                        string n = entry.FullName.Replace('\\', '/');
                        if (n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) && n.Contains("/plain/"))
                        {
                            entry.ExtractToFile(Path.Combine(DIR, Path.GetFileName(n)), true);
                            copied++;
                        }
                        else if (n.EndsWith("LICENSE.txt", StringComparison.OrdinalIgnoreCase))
                        {
                            entry.ExtractToFile(Path.Combine(DIR, "LICENSE.txt"), true);
                            license = true;
                        }
                    }
                }

                if (!license) throw new Exception("license_missing");
                if (copied != EXPECTED_FONTS)
                    throw new Exception("font_count=" + copied + " expected=" + EXPECTED_FONTS);

                Debug.Log("GATE_FONT usturah_fetch fonts=" + copied + " bytes=" + bytes.Length);
            }
        }

        static string First(string s, string pattern)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var m = Regex.Match(s, pattern);
            return m.Success ? m.Groups[1].Value : null;
        }

        // ── TMP ──────────────────────────────────────────────────────

        static int Build(bool verbose)
        {
            if (!Directory.Exists(DIR))
            {
                if (verbose) Debug.Log("GATE_FONT usturah_missing dir=" + DIR);
                return 0;
            }

            string[] ttfs = Directory.GetFiles(DIR, "*.ttf");
            if (ttfs == null || ttfs.Length == 0)
            {
                if (verbose) Debug.Log("GATE_FONT usturah_missing dir=" + DIR + " hint=شغّل Awlamy/UI/Build Usturah Heading Fonts");
                return 0;
            }

            if (!Directory.Exists(OUTDIR)) Directory.CreateDirectory(OUTDIR);

            int ok = 0, fail = 0;
            for (int i = 0; i < ttfs.Length; i++)
            {
                string path = ttfs[i].Replace('\\', '/');
                var font = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (font == null) { Debug.Log("GATE_FONT usturah_import_pending file=" + path); fail++; continue; }

                string name = Path.GetFileNameWithoutExtension(path) + " SDF";
                string outPath = OUTDIR + "/" + name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath) != null) { ok++; continue; }

                var fa = TMP_FontAsset.CreateFontAsset(font, SAMPLING, PADDING, GlyphRenderMode.SDFAA,
                                                       ATLAS, ATLAS, AtlasPopulationMode.Dynamic, true);
                if (fa == null) { Debug.Log("GATE_FONT usturah_create_failed file=" + path); fail++; continue; }

                fa.name = name;
                AssetDatabase.CreateAsset(fa, outPath);
                if (fa.material != null)
                {
                    fa.material.name = name + " Material";
                    AssetDatabase.AddObjectToAsset(fa.material, fa);
                }
                ok++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("GATE_FONT usturah_built=" + ok + " fail=" + fail + " total=" + ttfs.Length);
            return ok;
        }
    }
}
#endif

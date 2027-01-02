// PATH: Assets/_Project/Scripts/UI/ArabicRtl.cs
//
// 2027-01-02 — سبب تراكب النص العربي، بالرقم.
//
// `ArabicFontBootstrap.cs` حلّ نص المشكلة: مفيش خط عربي في المشروع → بقى فيه fallback ديناميكي
// من IBMPlexSansArabic، فالمربعات الماجنتا راحت. بس الحروف لسه متراكبة، والسبب حاجة تانية خالص:
//
//   TMP Settings.asset      → صفر سطر RightToLeft
//   أي ملف .cs              → صفر `isRightToLeftText`
//   ٧ مشاهد                 → صفر `m_isRightToLeftText: 1`
//
// يعني كل نص عربي بيتكتب **من الشمال لليمين ومن غير تشكيل** (shaping). الحروف بتترسم بمواضع
// مش بتاعة العربي، فبتركب فوق بعضها. الخط موجود — اللي ناقص اتجاه الكتابة.
//
// الملف ده بيحط `isRightToLeftText` على أي نص فيه حرف عربي، بعد كل تحميل مشهد.
//
// سطور التحقق: RTL_PASS arabic=… total=…

using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awlamy.UI
{
    public static class ArabicRtl
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            Apply();
        }

        private static void OnScene(Scene scene, LoadSceneMode mode)
        {
            Apply();
        }

        // النصوص اللي عدّت على الدالة — التشكيل مرة واحدة لكل نص
        static readonly HashSet<int> _shaped = new HashSet<int>();
        static readonly FastStringBuilder _buf = new FastStringBuilder(RTLSupport.DefaultBufferSize);

        // عدد المقاطع الرقمية اللي اترجعت لترتيبها — بيتطبع في RTL_NUMBERS
        static int _numbersFixed;

        /// <summary>
        /// الكتابة الموحّدة لأي نص TMP. بتشكّل العربي بمكتبة RTLTMPro نفسها،
        /// وبتسلّم النص للباكدج لو النص أصله RTLTextMeshPro.
        /// </summary>
        public static void Set(TMP_Text t, string value)
        {
            if (t == null) return;
            _shaped.Add(t.GetInstanceID());

            var r = t as RTLTextMeshPro;
            if (r != null) { r.text = value; return; }

            if (!HasArabic(value))
            {
                t.isRightToLeftText = false;
                t.text = value;
                return;
            }

            _buf.Clear();
            RTLSupport.FixRTL(value, _buf, false, true, false);
            _buf.Reverse();
            t.isRightToLeftText = true;
            // العكس الكامل بيقلب الأرقام كمان: «٠٫٦٢» بقت «٢٦٫٠». بترجع كل مقطع رقمي لترتيبه.
            int runs = 0;
            t.text = RestoreNumbers(_buf.ToString(), ref runs);
            _numbersFixed += runs;
        }

        /// <summary>
        /// بترجع كل مقطع رقمي (أرقام عربية-هندية أو لاتينية + فاصل عشري/آلاف + ٪ + إشارة)
        /// لترتيبه الأصلي بعد ما العكس الكامل قلبه. الأرقام في العربي بتتقرا من الشمال لليمين.
        /// </summary>
        static string RestoreNumbers(string s, ref int runs)
        {
            if (string.IsNullOrEmpty(s)) return s;

            var a = s.ToCharArray();
            int i = 0;
            while (i < a.Length)
            {
                if (!IsNumberChar(a[i])) { i++; continue; }

                int j = i;
                while (j < a.Length && IsNumberChar(a[j])) j++;

                for (int l = i, r = j - 1; l < r; l++, r--) { char tmp = a[l]; a[l] = a[r]; a[r] = tmp; }
                runs++;
                i = j;
            }
            return new string(a);
        }

        static bool IsNumberChar(char c)
        {
            if (c >= '0' && c <= '9') return true;          // لاتينية
            if (c >= 0x0660 && c <= 0x0669) return true;    // عربية-هندية ٠-٩
            if (c >= 0x06F0 && c <= 0x06F9) return true;    // فارسية ۰-۹
            return c == '.' || c == ',' || c == '%' || c == '+' || c == '-'
                || c == 0x066B || c == 0x066C || c == 0x066A;   // ٫ ٬ ٪
        }

        /// <summary>
        /// للمخزن (UnityEngine.UI.Text القديم): تشكيل من غير عكس — العكس بيتعمل عند الرسم.
        /// </summary>
        public static string ShapeForLegacyText(string value)
        {
            if (string.IsNullOrEmpty(value) || !HasArabic(value)) return value;
            _buf.Clear();
            RTLSupport.FixRTL(value, _buf, false, true, false);
            return _buf.ToString();
        }

        public static void Apply()
        {
            var texts = Object.FindObjectsOfType<TMP_Text>(true);
            int arabic = 0, shaped = 0;
            int rendered = 0, missing = 0, firstMissing = 0;

            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null) continue;
                if (!HasArabic(t.text)) continue;
                arabic++;

                int id = t.GetInstanceID();
                if (!_shaped.Contains(id)) { Set(t, t.text); shaped++; }

                // العدّ بعد تحديث الميش
                t.ForceMeshUpdate();
                CountGlyphs(t, ref rendered, ref missing, ref firstMissing);
            }

            Awlamy.Core.Mark.Line($"RTL_PASS arabic={arabic} shaped={shaped} total={texts.Length}");
            Awlamy.Core.Mark.Line($"RTL_NUMBERS fixed={_numbersFixed}");
            Awlamy.Core.Mark.Line($"RTL_GLYPHS rendered={rendered} missing={missing}"
                                  + (firstMissing != 0 ? " first_missing=U+" + firstMissing.ToString("X4") : ""));
        }

        /// <summary>
        /// بيعدّ glyphs العربي من textInfo بعد التحديث.
        /// الفلتر على ch.character (TMP 3.0.7: TMP_CharacterInfo مفيهاش حقل unicode).
        /// الناقص = textElement فاضي أو glyphIndex = 0 أو مش ظاهر.
        /// </summary>
        static void CountGlyphs(TMP_Text t, ref int rendered, ref int missing, ref int firstMissing)
        {
            var info = t.textInfo;
            if (info == null) return;

            var chars = info.characterInfo;
            int n = info.characterCount;
            for (int c = 0; c < n && c < chars.Length; c++)
            {
                var ch = chars[c];
                if (!IsArabicChar(ch.character)) continue;

                var te = ch.textElement;
                bool hasGlyph = te != null && te.glyphIndex != 0;

                if (!hasGlyph || !ch.isVisible)
                {
                    missing++;
                    if (firstMissing == 0) firstMissing = ch.character;
                }
                else rendered++;
            }
        }

        /// <summary>نفس مدى HasArabic لحرف واحد — بيتستخدم في عدّ الـglyphs.</summary>
        static bool IsArabicChar(char c)
        {
            return (c >= 0x0600 && c <= 0x06FF) ||
                   (c >= 0x0750 && c <= 0x077F) ||
                   (c >= 0x08A0 && c <= 0x08FF) ||
                   (c >= 0xFB50 && c <= 0xFDFF) ||
                   (c >= 0xFE70 && c <= 0xFEFF);
        }

        /// <summary>هل فيه حرف عربي في النص؟ المدى ٠٦٠٠–٠٦FF + ٠٧٥٠–٠٧٧F + ٠٨A٠–٠٨FF.</summary>
        public static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 0x0600 && c <= 0x06FF) ||
                    (c >= 0x0750 && c <= 0x077F) ||
                    (c >= 0x08A0 && c <= 0x08FF) ||
                    (c >= 0xFB50 && c <= 0xFDFF) ||
                    (c >= 0xFE70 && c <= 0xFEFF))
                    return true;
            }
            return false;
        }
    }
}

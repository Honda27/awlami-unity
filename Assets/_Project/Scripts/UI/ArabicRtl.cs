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

        // النصوص اللي اتشكلت خلاص — التشكيل بيتنفّذ مرة واحدة لكل نص، مش كل تحميل مشهد
        static readonly HashSet<int> _shaped = new HashSet<int>();
        static readonly FastStringBuilder _buf = new FastStringBuilder(RTLSupport.DefaultBufferSize);

        public static void Apply()
        {
            var texts = Object.FindObjectsOfType<TMP_Text>(true);
            int arabic = 0, shaped = 0;

            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null) continue;
                if (!HasArabic(t.text)) continue;
                arabic++;

                int id = t.GetInstanceID();
                if (!_shaped.Add(id)) continue;

                // نفس مسار RTLTMPro: تشكيل ثم عكس، وisRightToLeftText = true
                _buf.Clear();
                RTLSupport.FixRTL(t.text, _buf, true, true, false);
                _buf.Reverse();
                t.text = _buf.ToString();
                t.isRightToLeftText = true;
                t.horizontalAlignment = HorizontalAlignmentOptions.Right;
                t.ForceMeshUpdate();
                shaped++;
            }

            Awlamy.Core.Mark.Line($"RTL_PASS arabic={arabic} shaped={shaped} total={texts.Length}");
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

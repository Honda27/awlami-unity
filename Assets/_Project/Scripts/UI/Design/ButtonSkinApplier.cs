// PATH: Assets/_Project/Scripts/UI/Design/ButtonSkinApplier.cs
//
// 2027-01-02 — بيركّب ButtonSkin على كل زر في المشهد، وبيختار الأيقونة.
// بيشتغل لوحده بعد كل تحميل مشهد، فمفيش زر بيفضل على sprite اليونتي المدمج.
//
// الليبلات الحقيقية المقيسة في المشاهد (١٩ زر · ١٤ ليبل مختلف):
//   PLAY · LEADERBOARD · SETTINGS · FRIENDS · QUIT · Back ×٢ · Create Room · Join Room
//   Confirm · CONFIRM · CANCEL · RETURN TO LOBBY ×٢ · Sign up · X · + ٣ من غير ليبل
//
// الصور الموجودة ٩ أيقونات في UI/Icons، منها اتنين بس بيقابلوا ليبل (play · people).
// الباقي أيقونات مرسومة بالكود في ButtonGlyphs — مفيش زر من غير أيقونة.
//
// سطر التحقق الوحيد: BUTTON_SKIN total=… framed=… icons=… png=… glyph=… default=…
//   framed لازم يساوي total   ·   default لازم يساوي ٠

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Awlamy.UI
{
    public static class ButtonSkinApplier
    {
        // ليبل → صورة من Resources/UI/Icons (لو موجودة)
        private static readonly (string key, string icon)[] PngRules =
        {
            ("play",   "play"),
            ("العب",   "play"),
            ("friends", "people"),
            ("أصدقاء", "people"),
        };

        // ليبل → أيقونة بالكود
        private static readonly (string key, Glyph glyph)[] GlyphRules =
        {
            ("leaderboard", Glyph.Trophy),
            ("متقدم",       Glyph.Trophy),
            ("settings",    Glyph.Sliders),
            ("إعداد",       Glyph.Sliders),
            ("quit",        Glyph.Power),
            ("خروج",        Glyph.Power),
            ("return",      Glyph.Door),
            ("join",        Glyph.Door),
            ("create",      Glyph.Plus),
            ("confirm",     Glyph.Check),
            ("sign up",     Glyph.Person),
            ("تسجيل",       Glyph.Person),
            ("تأكيد",       Glyph.Check),
            ("back",        Glyph.Back),
            ("رجوع",        Glyph.Back),
            ("cancel",      Glyph.Close),
            ("إلغاء",       Glyph.Close),
            ("x",           Glyph.Close),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Apply();
        }

        public static void Apply()
        {
            var buttons = Object.FindObjectsOfType<Button>(true);
            int framed = 0, icons = 0, png = 0, glyph = 0, onDefault = 0, noGraphic = 0;
            var misses = new List<string>();

            for (int i = 0; i < buttons.Length; i++)
            {
                var b = buttons[i];
                if (b == null) continue;

                var skin = b.GetComponent<ButtonSkin>();
                if (skin == null) skin = b.gameObject.AddComponent<ButtonSkin>();

                // زرار SET ليبل قصير في النص — أيقونة فوقه = تراكب
                if (!skin.HasIcon && b.name != "SettingsButton")
                {
                    string label = (b.name + " " + TextOf(b.transform)).ToLowerInvariant();
                    string pngName = MatchPng(label);
                    if (pngName != null) { skin.SetIconByName(pngName); png++; }
                    else { skin.SetGlyph(MatchGlyph(label)); glyph++; }
                }

                skin.Apply();

                var img = b.targetGraphic as Image;
                if (img == null) { noGraphic++; continue; }

                if (img.sprite != null && img.sprite.name == "ButtonFrame") framed++;
                else onDefault++;

                if (skin.HasIcon) icons++;
                else misses.Add(b.name);
            }

            Awlamy.Core.Mark.Line($"BUTTON_SKIN total={buttons.Length} framed={framed} icons={icons} png={png} glyph={glyph} default={onDefault} no_graphic={noGraphic}");

            if (misses.Count > 0)
                Awlamy.Core.Mark.Line($"BUTTON_SKIN_ICON_MISS count={misses.Count} names={string.Join(",", misses.ToArray())}");
        }

        private static string MatchPng(string hay)
        {
            for (int i = 0; i < PngRules.Length; i++)
                if (hay.Contains(PngRules[i].key)) return PngRules[i].icon;
            return null;
        }

        private static Glyph MatchGlyph(string hay)
        {
            for (int i = 0; i < GlyphRules.Length; i++)
                if (hay.Contains(GlyphRules[i].key)) return GlyphRules[i].glyph;

            return Glyph.Check;   // زر من غير ليبل — علامة محايدة
        }

        private static string TextOf(Transform t)
        {
            var tmp = t.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (tmp != null) return tmp.text;

            var legacy = t.GetComponentInChildren<Text>(true);
            return legacy != null ? legacy.text : string.Empty;
        }
    }
}

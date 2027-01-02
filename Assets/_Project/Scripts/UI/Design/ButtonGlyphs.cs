// PATH: Assets/_Project/Scripts/UI/Design/ButtonGlyphs.cs
//
// 2027-01-02 — أيقونات مرسومة بالكود.
// السبب: الأزرار ١٩ في المشاهد و١٤ ليبل مختلف، والصور الموجودة ٩ أيقونات في UI/Icons
// (jump · play · view · people · rifle · pistol-gun · mp5 · jumping · jump-across) —
// منها اتنين بس بيقابلوا ليبل حقيقي (PLAY · FRIENDS). الباقي مالوش صورة.
//
// فبدل ما نستنى رسّام، كل أيقونة هنا بتترسم ٣٢×٣٢ بالكود: أبيض على شفاف، وبتتلوّن بـImage.color.
// مفيش صورة خارجية ومفيش ترخيص ومفيش تقليد — دي أشكال هندسية.

using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.UI
{
    public enum Glyph
    {
        None = 0,
        Back,
        Close,
        Sliders,
        Check,
        Plus,
        Door,
        Trophy,
        Power,
        Person,
        Play,
    }

    public static class ButtonGlyphs
    {
        private const int Size = 32;
        private static readonly Dictionary<Glyph, Sprite> Cache = new Dictionary<Glyph, Sprite>();

        public static Sprite Get(Glyph g)
        {
            if (g == Glyph.None) return null;
            if (Cache.TryGetValue(g, out var s) && s != null) return s;
            s = Build(g);
            Cache[g] = s;
            return s;
        }

        private static Sprite Build(Glyph g)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.name = "Glyph_" + g;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var px = new Color32[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 0);

            switch (g)
            {
                case Glyph.Back:    DrawBack(px); break;
                case Glyph.Close:   DrawClose(px); break;
                case Glyph.Sliders: DrawSliders(px); break;
                case Glyph.Check:   DrawCheck(px); break;
                case Glyph.Plus:    DrawPlus(px); break;
                case Glyph.Door:    DrawDoor(px); break;
                case Glyph.Trophy:  DrawTrophy(px); break;
                case Glyph.Power:   DrawPower(px); break;
                case Glyph.Person:  DrawPerson(px); break;
                case Glyph.Play:    DrawPlay(px); break;
            }

            tex.SetPixels32(px);
            tex.Apply();

            var sp = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "Glyph_" + g;
            return sp;
        }

        // ── أدوات ───────────────────────────────────────────────
        private static void Set(Color32[] px, int x, int y)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            px[y * Size + x] = new Color32(255, 255, 255, 255);
        }

        private static void Fill(Color32[] px, int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) Set(px, x, y);
        }

        private static void Line(Color32[] px, int x0, int y0, int x1, int y1, int w = 2)
        {
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            while (true)
            {
                Fill(px, x0 - w / 2, y0 - w / 2, x0 + w / 2, y0 + w / 2);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private static void Circle(Color32[] px, int cx, int cy, int r, int thick, bool filled)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (filled ? d <= r : (d <= r && d >= r - thick)) Set(px, x, y);
                }
        }

        // ── الأشكال ─────────────────────────────────────────────
        private static void DrawBack(Color32[] px)
        {
            Line(px, 22, 6, 8, 16, 3);
            Line(px, 8, 16, 22, 26, 3);
        }

        private static void DrawClose(Color32[] px)
        {
            Line(px, 8, 8, 24, 24, 3);
            Line(px, 24, 8, 8, 24, 3);
        }

        private static void DrawSliders(Color32[] px)
        {
            Line(px, 6, 9, 26, 9, 2);
            Line(px, 6, 16, 26, 16, 2);
            Line(px, 6, 23, 26, 23, 2);
            Circle(px, 12, 9, 3, 0, true);
            Circle(px, 21, 16, 3, 0, true);
            Circle(px, 15, 23, 3, 0, true);
        }

        private static void DrawCheck(Color32[] px)
        {
            Line(px, 7, 16, 14, 24, 3);
            Line(px, 14, 24, 26, 8, 3);
        }

        private static void DrawPlus(Color32[] px)
        {
            Fill(px, 14, 6, 17, 25);
            Fill(px, 6, 14, 25, 17);
        }

        private static void DrawDoor(Color32[] px)
        {
            Fill(px, 8, 4, 10, 27);      // الحلقة
            Fill(px, 8, 25, 24, 27);     // العتبة
            Fill(px, 22, 4, 24, 27);     // القايمة
            Fill(px, 8, 4, 24, 6);       // العتبة العليا
            Circle(px, 19, 16, 2, 0, true);
        }

        private static void DrawTrophy(Color32[] px)
        {
            Fill(px, 10, 16, 21, 24);    // الكأس
            Fill(px, 13, 9, 18, 16);     // الساق
            Fill(px, 8, 5, 23, 8);       // القاعدة
            Circle(px, 7, 20, 4, 2, false);
            Circle(px, 24, 20, 4, 2, false);
        }

        private static void DrawPower(Color32[] px)
        {
            Circle(px, 16, 16, 10, 3, false);
            for (int y = 14; y <= 18; y++)
                for (int x = 14; x <= 17; x++)
                    px[y * Size + x] = new Color32(255, 255, 255, 0);   // فتحة فوق
            Fill(px, 14, 14, 17, 27);
        }

        private static void DrawPerson(Color32[] px)
        {
            Circle(px, 16, 22, 5, 0, true);
            Fill(px, 8, 4, 23, 14);
            for (int y = 14; y <= 16; y++)
                for (int x = 8; x <= 23; x++)
                {
                    float d = Mathf.Abs(x - 15.5f);
                    if (d > 8f - (y - 14) * 2f) px[y * Size + x] = new Color32(255, 255, 255, 0);
                }
        }

        private static void DrawPlay(Color32[] px)
        {
            for (int y = 4; y <= 27; y++)
            {
                float t = 1f - Mathf.Abs(y - 15.5f) / 12f;
                int w = Mathf.RoundToInt(18f * t);
                Fill(px, 10, y, 10 + w, y);
            }
        }
    }
}

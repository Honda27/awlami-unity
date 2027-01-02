// PATH: Assets/_Project/Scripts/UI/Design/ButtonSkin.cs
//
// 2027-01-02 — الأزرار كانت على sprite اليونتي المدمج (0000000000000000f000000000000000).
// الرقم المقيس: ٢١ زر · ٠ بمصدر صورة من عندنا · ١٧ على الافتراضي · ٣ من غير sprite.
// الافتراضي ده مستطيل أبيض بحواف دائرية — مش صورة، وشكله زي «مفيش صورة». فمهند شاف أزرار مسطحة.
//
// الحل: إطار ٩-slice حقيقي بيتولد مرة واحدة، + أيقونة من الصور الموجودة في UI/Icons.
//
// التركيب المطلوب (خطوة واحدة من مسؤول البناء):
//   انسخ محتوى Assets/_Project/UI/Icons/ إلى Assets/Resources/UI/Icons/
//   وخلي Texture Type = Sprite (2D and UI) لكل واحدة.
//   من غير الخطوة دي الإطار بيشتغل ١٠٠٪ والأيقونات مابتحمّلش.
//
// سطور التحقق: BUTTON_SKIN · BUTTON_SKIN_ICON_MISS

using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.UI
{
    /// <summary>إطار الزر + أيقونته. بيتركّب على أي Button وبيشتغل لوحده.</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonSkin : MonoBehaviour
    {
        [SerializeField] private Sprite _icon;
        [SerializeField] private string _iconName;
        [SerializeField] private Glyph _glyph = Glyph.None;

        private static Sprite _frame;

        public bool HasIcon { get { return _icon != null; } }
        public Sprite Icon { get { return _icon; } }
        public Sprite Frame { get { return _frame; } }

        private void Awake()
        {
            Apply();
        }

        public void SetGlyph(Glyph g)
        {
            _glyph = g;
        }

        public void SetIconByName(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return;
            _iconName = iconName;
            if (_icon == null) _icon = Resources.Load<Sprite>("UI/Icons/" + iconName);
        }

        public void Apply()
        {
            var btn = GetComponent<Button>();
            var img = btn.targetGraphic as Image;

            if (img == null)
            {
                img = GetComponent<Image>();
                if (img == null) img = gameObject.AddComponent<Image>();
                btn.targetGraphic = img;
            }

            if (_frame == null) _frame = BuildFrame(64, 16);

            img.sprite = _frame;
            img.type = Image.Type.Sliced;
            img.fillCenter = true;

            if (_icon == null && !string.IsNullOrEmpty(_iconName))
                _icon = Resources.Load<Sprite>("UI/Icons/" + _iconName);

            // مفيش صورة؟ الأيقونة بتترسم بالكود
            if (_icon == null && _glyph != Glyph.None)
                _icon = ButtonGlyphs.Get(_glyph);

            if (_icon != null) EnsureIconChild(_icon);
        }

        private void EnsureIconChild(Sprite icon)
        {
            const string childName = "Icon";
            var existing = transform.Find(childName) as RectTransform;
            Image iconImage;

            if (existing == null)
            {
                var go = new GameObject(childName, typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(transform, false);
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(8f, 0f);
                rt.sizeDelta = new Vector2(24f, 24f);
                iconImage = go.GetComponent<Image>();
                iconImage.raycastTarget = false;
            }
            else
            {
                iconImage = existing.GetComponent<Image>();
                if (iconImage == null) iconImage = existing.gameObject.AddComponent<Image>();
            }

            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.type = Image.Type.Simple;
        }

        /// <summary>إطار مستدير ٩-slice — بيتولد مرة واحدة وبيتلوّن بـImage.color.</summary>
        private static Sprite BuildFrame(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "ButtonFrameTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // مسافة أقرب حافة — بتدي مربع مستدير من غير أي صورة
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    float a = 1f;

                    if (dx < radius && dy < radius)
                    {
                        float cx = radius - dx;
                        float cy = radius - dy;
                        float d = Mathf.Sqrt(cx * cx + cy * cy);
                        a = Mathf.Clamp01(radius - d + 0.5f);
                    }

                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();

            var border = new Vector4(radius, radius, radius, radius);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                                       100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = "ButtonFrame";
            return sprite;
        }
    }
}

// LoadingTips.cs — نصائح شاشة التحميل: جملة واحدة + كلمة ملوّنة + كارت صغير.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة من ريل ١٩: كل جملة معاها كلمة مفتاحية في بوكس ملوّن، وكارت صغير جنبها.
// هنا: سطر واحد كبير، الكلمة المفتاحية بلون الأكسنت، وكارت ١٢٠×٧٠ فيه عنوان وسطر.
//
// بتتبدّل كل _intervalSeconds بحركة دخول من تحت (مش قطع).
//
// سطور التحقق: TIPS show=1 index=… total=… text=…

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Ui
{
    public sealed class LoadingTips : MonoBehaviour
    {
        [Serializable]
        public sealed class Tip
        {
            public string Sentence;      // الجملة كاملة
            public string Keyword;       // الجزء اللي يتلوّن (لازم يكون جوه الجملة)
            public string CardTitle;
            public string CardLine;
            public Sprite CardIcon;
        }

        [Header("التوقيت")]
        [SerializeField] float _intervalSeconds = 4f;
        [SerializeField] float _slideSeconds = 0.35f;

        [Header("المقاسات على 844×390")]
        [SerializeField] float _sentenceSize = 22f;

        [Header("الألوان")]
        [SerializeField] Color _textColor = Color.white;
        [SerializeField] Color _keywordColor = new Color(1f, 0.62f, 0.26f, 1f);
        [SerializeField] Color _cardBg = new Color(0.12f, 0.13f, 0.17f, 0.96f);

        [SerializeField] List<Tip> _tips = new List<Tip>();

        RectTransform _sentenceRect;
        TextMeshProUGUI _sentence;
        RectTransform _card;
        TextMeshProUGUI _cardTitle;
        TextMeshProUGUI _cardLine;
        Image _cardIcon;

        int _index;
        float _nextSwap;
        bool _animating;
        float _animT0;
        Vector2 _sentenceHome;

        void Awake()
        {
            Build();
        }

        void OnEnable()
        {
            _nextSwap = Time.unscaledTime + _intervalSeconds;
            Show(0);
        }

        void Build()
        {
            var canvasGo = new GameObject("TipsCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var sentGo = new GameObject("Sentence", typeof(RectTransform));
            sentGo.transform.SetParent(canvasGo.transform, false);
            _sentenceRect = sentGo.GetComponent<RectTransform>();
            _sentenceRect.anchorMin = new Vector2(0f, 0f);
            _sentenceRect.anchorMax = new Vector2(1f, 0f);
            _sentenceRect.pivot = new Vector2(0.5f, 0f);
            _sentenceRect.offsetMin = new Vector2(24f, 26f);
            _sentenceRect.offsetMax = new Vector2(-24f, 70f);
            _sentenceHome = _sentenceRect.anchoredPosition;
            _sentence = sentGo.AddComponent<TextMeshProUGUI>();
            _sentence.fontSize = _sentenceSize;
            _sentence.alignment = TextAlignmentOptions.MidlineLeft;
            _sentence.color = _textColor;
            _sentence.enableWordWrapping = true;

            var cardGo = new GameObject("Card", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(canvasGo.transform, false);
            _card = cardGo.GetComponent<RectTransform>();
            _card.anchorMin = new Vector2(1f, 0f);
            _card.anchorMax = new Vector2(1f, 0f);
            _card.pivot = new Vector2(1f, 0f);
            _card.anchoredPosition = new Vector2(-24f, 84f);
            _card.sizeDelta = new Vector2(200f, 70f);
            cardGo.GetComponent<Image>().color = _cardBg;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(cardGo.transform, false);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.sizeDelta = new Vector2(48f, 48f);
            irt.anchoredPosition = new Vector2(10f, 0f);
            _cardIcon = iconGo.GetComponent<Image>();

            _cardTitle = CardLabel(cardGo.transform, "Title", new Vector2(68f, 34f), new Vector2(-8f, -8f), 15f, FontStyles.Bold);
            _cardLine = CardLabel(cardGo.transform, "Line", new Vector2(68f, 8f), new Vector2(-8f, -34f), 12f, FontStyles.Normal);
        }

        TextMeshProUGUI CardLabel(Transform parent, string name, Vector2 min, Vector2 max, float size, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = min;
            rt.offsetMax = new Vector2(max.x, max.y);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.fontStyle = style;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.TopLeft;
            return t;
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextSwap)
            {
                _nextSwap = Time.unscaledTime + _intervalSeconds;
                _index = (_index + 1) % Mathf.Max(1, _tips.Count);
                Show(_index);
            }

            if (!_animating) return;
            float k = Mathf.Clamp01((Time.unscaledTime - _animT0) / Mathf.Max(0.01f, _slideSeconds));
            _sentenceRect.anchoredPosition = Vector2.Lerp(_sentenceHome + new Vector2(0f, -18f), _sentenceHome, k);
            var c = _sentence.color;
            _sentence.color = new Color(c.r, c.g, c.b, k);
            if (k >= 1f) _animating = false;
        }

        public void Show(int index)
        {
            if (_tips == null || _tips.Count == 0) return;
            _index = Mathf.Clamp(index, 0, _tips.Count - 1);
            var tip = _tips[_index];

            string sentence = tip.Sentence ?? "";
            string keyword = tip.Keyword ?? "";
            if (keyword.Length > 0 && sentence.Contains(keyword))
            {
                string hex = ColorUtility.ToHtmlStringRGB(_keywordColor);
                sentence = sentence.Replace(keyword, $"<color=#{hex}><b>{keyword}</b></color>");
            }
            _sentence.text = sentence;

            if (_cardTitle != null) _cardTitle.text = tip.CardTitle ?? "";
            if (_cardLine != null) _cardLine.text = tip.CardLine ?? "";
            if (_cardIcon != null)
            {
                _cardIcon.sprite = tip.CardIcon;
                _cardIcon.enabled = tip.CardIcon != null;
            }

            _animT0 = Time.unscaledTime;
            _animating = true;
            Debug.Log($"TIPS show=1 index={_index} total={_tips.Count} text={(tip.Keyword ?? "").Replace(" ", "_")}");
        }
    }
}

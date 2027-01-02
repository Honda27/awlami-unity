// LobbyBottomBar.cs — الشريط السفلي بمساحات اللوبي + مؤشّر واحد بيتحرك + شارة الدعوات.
// ملف جديد. بيتحط على GameObject فاضي جوه مشهد اللوبي (أو على اللوبي نفسه).
// بيبني الشريط بكوده — مش محتاج تعديل في LobbyController ولا في المشهد.
//
// القاعدة من الريل: مؤشّر واحد هو اللي بيتحرك بين الأيقونات، والباقي ثابت.
// والشارة رقم على مساحة «الاجتماعي» — بتختفي لو صفر.
//
// سطور التحقق: LOBBY_BAR space=… idx=… badge=… indicator_x=…

using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Lobby
{
    public sealed class LobbyBottomBar : MonoBehaviour
    {
        public enum Space { Main = 0, Social = 1, Shop = 2 }

        static readonly string[] Labels = { "الرئيسية", "الاجتماعي", "المتجر" };

        [Header("المقاسات (بالبكسل على 844×390)")]
        [SerializeField] float _barHeight = 56f;
        [SerializeField] float _sideMargin = 24f;
        [SerializeField] float _indicatorSpeed = 12f;

        [Header("الألوان")]
        [SerializeField] Color _bg = new Color(0.07f, 0.08f, 0.10f, 0.92f);
        [SerializeField] Color _idle = new Color(0.62f, 0.65f, 0.70f, 1f);
        [SerializeField] Color _active = Color.white;
        [SerializeField] Color _accent = new Color(1f, 0.62f, 0.26f, 1f);

        public Space Selected { get; private set; } = Space.Main;
        public event Action<Space> OnSpaceChanged;

        RectTransform _indicator;
        readonly RectTransform[] _slots = new RectTransform[3];
        readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[3];
        RectTransform _badge;
        TextMeshProUGUI _badgeText;
        int _badgeCount;
        float _indicatorX;
        bool _indicatorPlaced;

        void Awake()
        {
            Build();
        }

        void Build()
        {
            var canvasGo = new GameObject("LobbyBarCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;   // نفس قاعدة اللوبي

            var barGo = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(canvasGo.transform, false);
            var bar = barGo.GetComponent<RectTransform>();
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(_sideMargin, 8f);
            bar.offsetMax = new Vector2(-_sideMargin, 8f + _barHeight);
            barGo.GetComponent<Image>().color = _bg;

            // المؤشّر: مستطيل واحد رفيع تحت المساحة النشطة
            var indGo = new GameObject("Indicator", typeof(RectTransform), typeof(Image));
            indGo.transform.SetParent(barGo.transform, false);
            _indicator = indGo.GetComponent<RectTransform>();
            _indicator.sizeDelta = new Vector2(64f, 3f);
            _indicator.anchorMin = new Vector2(0f, 0f);
            _indicator.anchorMax = new Vector2(0f, 0f);
            _indicator.pivot = new Vector2(0.5f, 0f);
            _indicator.anchoredPosition = new Vector2(0f, 6f);
            indGo.GetComponent<Image>().color = _accent;

            float slotW = 1f / 3f;
            for (int i = 0; i < 3; i++)
            {
                var slotGo = new GameObject("Slot" + i, typeof(RectTransform), typeof(Button));
                slotGo.transform.SetParent(barGo.transform, false);
                var rt = slotGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(slotW * i, 0f);
                rt.anchorMax = new Vector2(slotW * (i + 1), 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _slots[i] = rt;

                var textGo = new GameObject("Label", typeof(RectTransform));
                textGo.transform.SetParent(slotGo.transform, false);
                var trt = textGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                var tmp = textGo.AddComponent<TextMeshProUGUI>();
                tmp.text = Labels[i];
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 20f;
                tmp.color = _idle;
                _labels[i] = tmp;

                int captured = i;
                slotGo.GetComponent<Button>().onClick.AddListener(() => Select((Space)captured));
            }

            BuildBadge(barGo.transform);
            Select(Space.Main, silent: true);
        }

        void BuildBadge(Transform parent)
        {
            var go = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            _badge = go.GetComponent<RectTransform>();
            _badge.sizeDelta = new Vector2(22f, 22f);
            _badge.anchorMin = new Vector2(0f, 1f);
            _badge.anchorMax = new Vector2(0f, 1f);
            _badge.pivot = new Vector2(0.5f, 0.5f);
            go.GetComponent<Image>().color = new Color(0.9f, 0.22f, 0.22f, 1f);

            var t = new GameObject("Count", typeof(RectTransform));
            t.transform.SetParent(go.transform, false);
            var trt = t.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _badgeText = t.AddComponent<TextMeshProUGUI>();
            _badgeText.alignment = TextAlignmentOptions.Center;
            _badgeText.fontSize = 13f;
            _badgeText.color = Color.white;
            go.SetActive(false);
        }

        public void Select(Space space, bool silent = false)
        {
            Selected = space;
            for (int i = 0; i < 3; i++)
                if (_labels[i] != null) _labels[i].color = (i == (int)space) ? _active : _idle;
            PlaceIndicator();
            Debug.Log($"LOBBY_BAR space={space.ToString().ToLowerInvariant()} idx={(int)space} badge={_badgeCount} indicator_x={(int)_indicatorX}");
            if (!silent) OnSpaceChanged?.Invoke(space);
        }

        public void SetBadge(int count)
        {
            _badgeCount = Mathf.Max(0, count);
            if (_badge == null) return;
            _badge.gameObject.SetActive(_badgeCount > 0);
            if (_badgeText != null) _badgeText.text = _badgeCount > 99 ? "99+" : _badgeCount.ToString();
            // مكان الشارة فوق مساحة «الاجتماعي»
            if (_slots[(int)Space.Social] != null)
            {
                var social = _slots[(int)Space.Social];
                _badge.anchorMin = new Vector2(0.5f, 1f);
                _badge.anchorMax = new Vector2(0.5f, 1f);
                _badge.anchoredPosition = new Vector2(social.rect.width * 0.18f, -4f);
            }
            Debug.Log($"LOBBY_BAR badge_set count={_badgeCount}");
        }

        void PlaceIndicator()
        {
            var slot = _slots[(int)Selected];
            if (slot == null || _indicator == null) return;
            _indicatorX = slot.anchoredPosition.x + (slot.rect.width * 0.5f);
        }

        void Update()
        {
            if (_indicator == null || _slots[(int)Selected] == null) return;
            PlaceIndicator();
            var p = _indicator.anchoredPosition;
            p.x = Mathf.Lerp(p.x, _indicatorX, Time.deltaTime * _indicatorSpeed);
            _indicator.anchoredPosition = p;
        }
    }
}

// CardCatalogGrid.cs — شبكة كروت متساوية، والمختار بيكبر.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة من الريل: الكتالوج كله قدام اللاعب مرة واحدة، كروت بنفس المقاس،
// والمختار بس بيكبر ١٫١× وبياخد إطار أكسنت — فمفيش «تمرير» ولا صفحات.
//
// بيستخدم في: الأسلحة · السكنات · الأثاث. نفس الملف للتلاتة.
//
// سطور التحقق: CATALOG_GRID items=… selected=… cols=…

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Ui
{
    public sealed class CardCatalogGrid : MonoBehaviour
    {
        [Serializable]
        public sealed class Item
        {
            public string Id;
            public string Name;
            public Color Tint = Color.white;
            public Sprite Icon;
            public bool Locked;
        }

        [Header("الشبكة على 844×390")]
        [SerializeField] int _columns = 4;
        [SerializeField] float _cardSize = 92f;
        [SerializeField] float _gap = 10f;
        [SerializeField] float _selectedScale = 1.1f;
        [Tooltip("ارتفاع منطقة العرض — اللي فوقه بيتمرر")]
        [SerializeField] float _viewportHeight = 300f;

        [Header("الألوان")]
        [SerializeField] Color _cardColor = new Color(0.16f, 0.17f, 0.21f, 1f);
        [SerializeField] Color _lockedColor = new Color(0.10f, 0.11f, 0.13f, 1f);
        [SerializeField] Color _accent = new Color(1f, 0.62f, 0.26f, 1f);

        [SerializeField] List<Item> _items = new List<Item>();
        [SerializeField] int _selected;

        public event Action<int> OnSelect;

        RectTransform _grid;
        readonly List<RectTransform> _cards = new List<RectTransform>();

        void Awake()
        {
            Build();
        }

        void Build()
        {
            var canvasGo = new GameObject("CatalogCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(canvasGo.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(_columns * (_cardSize + _gap), _viewportHeight);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var vrt = viewportGo.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            viewportGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);

            var gridGo = new GameObject("Grid", typeof(RectTransform));
            gridGo.transform.SetParent(viewportGo.transform, false);
            _grid = gridGo.GetComponent<RectTransform>();
            _grid.anchorMin = new Vector2(0f, 1f);
            _grid.anchorMax = new Vector2(1f, 1f);
            _grid.pivot = new Vector2(0.5f, 1f);
            _grid.offsetMin = new Vector2(0f, 0f);
            _grid.offsetMax = new Vector2(0f, 0f);
            _grid.sizeDelta = new Vector2(0f, _viewportHeight);

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = vrt;
            sr.content = _grid;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.1f;
            sr.scrollSensitivity = 24f;
        }

        public void SetItems(List<Item> items, int selected = 0)
        {
            _items = items ?? new List<Item>();
            _selected = Mathf.Clamp(selected, 0, Mathf.Max(0, _items.Count - 1));
            Rebuild();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            if (_items[index].Locked)
            {
                Debug.Log($"CATALOG_GRID locked index={index} id={_items[index].Id}");
                return;
            }
            _selected = index;
            ApplySelection();
            Debug.Log($"CATALOG_GRID items={_items.Count} selected={_selected} cols={_columns}");
            OnSelect?.Invoke(index);
        }

        void Rebuild()
        {
            foreach (var c in _cards) if (c != null) Destroy(c.gameObject);
            _cards.Clear();

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                int col = i % _columns;
                int row = i / _columns;

                var go = new GameObject("Card_" + item.Id, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(_grid, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(_cardSize, _cardSize);
                rt.anchoredPosition = new Vector2(col * (_cardSize + _gap), -row * (_cardSize + _gap));

                go.GetComponent<Image>().color = item.Locked ? _lockedColor : _cardColor;

                if (item.Icon != null)
                {
                    var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(go.transform, false);
                    var irt = iconGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.1f, 0.3f);
                    irt.anchorMax = new Vector2(0.9f, 0.95f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                    var img = iconGo.GetComponent<Image>();
                    img.sprite = item.Icon;
                    img.color = item.Locked ? new Color(1f, 1f, 1f, 0.25f) : item.Tint;
                }

                var labelGo = new GameObject("Name", typeof(RectTransform));
                labelGo.transform.SetParent(go.transform, false);
                var lrt = labelGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0f, 0f);
                lrt.anchorMax = new Vector2(1f, 0.3f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                var t = labelGo.AddComponent<TextMeshProUGUI>();
                t.text = item.Locked ? "🔒" : item.Name;
                t.fontSize = 12f;
                t.alignment = TextAlignmentOptions.Center;
                t.color = item.Locked ? new Color(0.5f, 0.5f, 0.55f) : Color.white;

                int captured = i;
                go.GetComponent<Button>().onClick.AddListener(() => Select(captured));
                _cards.Add(rt);
            }

            ApplySelection();

            int rows = Mathf.CeilToInt(_items.Count / (float)Mathf.Max(1, _columns));
            float contentHeight = Mathf.Max(_viewportHeight, rows * (_cardSize + _gap));
            _grid.sizeDelta = new Vector2(0f, contentHeight);

            Debug.Log($"CATALOG_GRID items={_items.Count} selected={_selected} cols={_columns} rows={rows} scroll={(contentHeight > _viewportHeight ? 1 : 0)}");
        }

        void ApplySelection()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                var rt = _cards[i];
                if (rt == null) continue;
                bool sel = i == _selected;
                rt.localScale = Vector3.one * (sel ? _selectedScale : 1f);

                var outline = rt.GetComponent<Outline>();
                if (sel && outline == null) outline = rt.gameObject.AddComponent<Outline>();
                if (outline != null)
                {
                    outline.enabled = sel;
                    outline.effectColor = _accent;
                    outline.effectDistance = new Vector2(2f, -2f);
                }
            }
        }
    }
}

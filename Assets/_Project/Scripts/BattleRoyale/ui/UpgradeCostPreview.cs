// UpgradeCostPreview.cs — معاينة التكلفة قبل الدفع.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة من ريل ١٧: عدّاد خطوات + تكلفة جنب بعض، قبل ما اللاعب يدفع.
// الشكل: نقاط الخطوات (٢/٥) · التكلفة الكلية · رصيده · زرار بيتقفل لو مش كافي.
//
// سطور التحقق: UPGRADE step=…/… cost=… balance=… can=0/1

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Ui
{
    public sealed class UpgradeCostPreview : MonoBehaviour
    {
        [Header("المقاسات على 844×390")]
        [SerializeField] float _width = 260f;
        [SerializeField] float _stepDot = 12f;

        [Header("الألوان")]
        [SerializeField] Color _panel = new Color(0.08f, 0.09f, 0.12f, 0.94f);
        [SerializeField] Color _ok = new Color(0.36f, 0.86f, 0.52f, 1f);
        [SerializeField] Color _no = new Color(0.55f, 0.58f, 0.62f, 1f);
        [SerializeField] Color _accent = new Color(1f, 0.62f, 0.26f, 1f);

        public event Action OnConfirm;

        RectTransform _root;
        RectTransform _dotsRoot;
        TextMeshProUGUI _title;
        TextMeshProUGUI _cost;
        TextMeshProUGUI _balance;
        Button _confirm;

        int _step;
        int _steps;
        int _totalCost;
        int _balanceValue;

        void Awake()
        {
            Build();
            gameObject.SetActive(false);
        }

        void Build()
        {
            var canvasGo = new GameObject("UpgradeCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 43;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            _root = panel.GetComponent<RectTransform>();
            _root.anchorMin = new Vector2(0.5f, 0f);
            _root.anchorMax = new Vector2(0.5f, 0f);
            _root.pivot = new Vector2(0.5f, 0f);
            _root.anchoredPosition = new Vector2(0f, 14f);
            _root.sizeDelta = new Vector2(_width, 120f);
            panel.GetComponent<Image>().color = _panel;

            _title = Label(panel.transform, "Title", new Vector2(10f, -26f), new Vector2(-10f, -6f), 16f, TextAlignmentOptions.MidlineLeft);

            var dotsGo = new GameObject("Dots", typeof(RectTransform));
            dotsGo.transform.SetParent(panel.transform, false);
            _dotsRoot = dotsGo.GetComponent<RectTransform>();
            _dotsRoot.anchorMin = new Vector2(0f, 1f);
            _dotsRoot.anchorMax = new Vector2(0f, 1f);
            _dotsRoot.pivot = new Vector2(0f, 1f);
            _dotsRoot.anchoredPosition = new Vector2(10f, -34f);
            _dotsRoot.sizeDelta = new Vector2(_width - 20f, _stepDot);

            _cost = Label(panel.transform, "Cost", new Vector2(10f, -62f), new Vector2(-10f, -40f), 15f, TextAlignmentOptions.MidlineLeft);
            _balance = Label(panel.transform, "Balance", new Vector2(10f, -84f), new Vector2(-10f, -62f), 13f, TextAlignmentOptions.MidlineLeft);

            var btnGo = new GameObject("Confirm", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(panel.transform, false);
            var brt = btnGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.offsetMin = new Vector2(10f, 8f);
            brt.offsetMax = new Vector2(-10f, 32f);
            btnGo.GetComponent<Image>().color = _accent;
            _confirm = btnGo.GetComponent<Button>();
            _confirm.onClick.AddListener(() => OnConfirm?.Invoke());

            var btnLabel = Label(btnGo.transform, "Label", new Vector2(0f, 0f), new Vector2(0f, 0f), 15f, TextAlignmentOptions.Center);
            var lrt = btnLabel.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            btnLabel.text = "ترقية";
        }

        TextMeshProUGUI Label(Transform parent, string name, Vector2 topLeft, Vector2 bottomRight, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(topLeft.x, bottomRight.y);
            rt.offsetMax = new Vector2(bottomRight.x, topLeft.y);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = align;
            t.color = Color.white;
            return t;
        }

        /// <summary>قبل الدفع: الخطوة كام من كام، والتكلفة، ورصيد اللاعب.</summary>
        public void Show(string title, int step, int steps, int totalCost, int balance)
        {
            gameObject.SetActive(true);
            _step = Mathf.Clamp(step, 1, steps);
            _steps = Mathf.Max(1, steps);
            _totalCost = Mathf.Max(0, totalCost);
            _balanceValue = balance;

            if (_title != null) _title.text = title;

            foreach (Transform child in _dotsRoot) Destroy(child.gameObject);
            for (int i = 0; i < _steps; i++)
            {
                var dot = new GameObject("Dot" + i, typeof(RectTransform), typeof(Image));
                dot.transform.SetParent(_dotsRoot, false);
                var rt = dot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(_stepDot, _stepDot);
                rt.anchoredPosition = new Vector2(i * (_stepDot + 6f), 0f);
                dot.GetComponent<Image>().color = i < _step ? _accent : new Color(0.28f, 0.30f, 0.35f, 1f);
            }

            bool can = _balanceValue >= _totalCost;
            if (_cost != null)
            {
                _cost.text = $"خطوة {_step}/{_steps}  ·  التكلفة {_totalCost} عملة";
                _cost.color = can ? _ok : _no;
            }
            if (_balance != null)
            {
                _balance.text = can
                    ? $"عندك {_balanceValue} — كافي"
                    : $"عندك {_balanceValue} — ناقص {_totalCost - _balanceValue}";
                _balance.color = can ? _ok : _no;
            }
            if (_confirm != null)
            {
                _confirm.interactable = can;
                _confirm.GetComponent<Image>().color = can ? _accent : new Color(0.3f, 0.32f, 0.36f, 1f);
            }

            Debug.Log($"UPGRADE step={_step}/{_steps} cost={_totalCost} balance={_balanceValue} can={(can ? 1 : 0)}");
        }

        public void Hide() => gameObject.SetActive(false);
    }
}

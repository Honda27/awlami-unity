// VerdictBox.cs — بوكس حكم ✓/✗ في نهاية الماتش.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة من ريل ١٤: بدل شاشة أرقام صامتة، بوكس فيه قايمة بنود كل واحد ✓ أو ✗،
// فالمشاهد عارف هو عمل إيه بالظبط.
//
// سطور التحقق: VERDICT show=1 rows=… passed=…

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Results
{
    public sealed class VerdictBox : MonoBehaviour
    {
        [Serializable]
        public struct Check
        {
            public string Label;
            public bool Passed;
            public string Detail;
        }

        [Header("المقاسات على 844×390")]
        [SerializeField] float _width = 300f;
        [SerializeField] float _rowHeight = 26f;
        [SerializeField] float _titleSize = 20f;
        [SerializeField] float _rowSize = 15f;

        [Header("الألوان")]
        [SerializeField] Color _panel = new Color(0.08f, 0.09f, 0.12f, 0.94f);
        [SerializeField] Color _pass = new Color(0.36f, 0.86f, 0.52f, 1f);
        [SerializeField] Color _fail = new Color(0.92f, 0.36f, 0.36f, 1f);

        RectTransform _root;
        RectTransform _rowsRoot;
        TextMeshProUGUI _title;

        void Awake()
        {
            Build();
            gameObject.SetActive(false);
        }

        void Build()
        {
            var canvasGo = new GameObject("VerdictCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 36;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            _root = panel.GetComponent<RectTransform>();
            _root.anchorMin = new Vector2(1f, 0.5f);
            _root.anchorMax = new Vector2(1f, 0.5f);
            _root.pivot = new Vector2(1f, 0.5f);
            _root.anchoredPosition = new Vector2(-16f, 0f);
            _root.sizeDelta = new Vector2(_width, 200f);
            panel.GetComponent<Image>().color = _panel;

            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(panel.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.offsetMin = new Vector2(10f, -34f);
            trt.offsetMax = new Vector2(-10f, -6f);
            _title = titleGo.AddComponent<TextMeshProUGUI>();
            _title.fontSize = _titleSize;
            _title.color = Color.white;
            _title.alignment = TextAlignmentOptions.MidlineLeft;
            _title.text = "الحكم";

            var rowsGo = new GameObject("Rows", typeof(RectTransform));
            rowsGo.transform.SetParent(panel.transform, false);
            _rowsRoot = rowsGo.GetComponent<RectTransform>();
            _rowsRoot.anchorMin = new Vector2(0f, 0f);
            _rowsRoot.anchorMax = new Vector2(1f, 1f);
            _rowsRoot.offsetMin = new Vector2(10f, 10f);
            _rowsRoot.offsetMax = new Vector2(-10f, -38f);
        }

        public void Show(string title, List<Check> checks)
        {
            gameObject.SetActive(true);
            if (_title != null) _title.text = title;

            foreach (Transform child in _rowsRoot) Destroy(child.gameObject);

            int passed = 0;
            int n = checks == null ? 0 : checks.Count;
            for (int i = 0; i < n; i++)
            {
                var c = checks[i];
                if (c.Passed) passed++;

                var go = new GameObject("Row" + i, typeof(RectTransform));
                go.transform.SetParent(_rowsRoot, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(0f, -(i + 1) * _rowHeight);
                rt.offsetMax = new Vector2(0f, -i * _rowHeight);

                var t = go.AddComponent<TextMeshProUGUI>();
                t.fontSize = _rowSize;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                t.color = c.Passed ? _pass : _fail;
                string detail = string.IsNullOrEmpty(c.Detail) ? "" : "  ·  " + c.Detail;
                t.text = $"{(c.Passed ? "✓" : "✗")}  {c.Label}{detail}";
            }

            _root.sizeDelta = new Vector2(_width, 44f + n * _rowHeight + 12f);
            Debug.Log($"VERDICT show=1 rows={n} passed={passed}");
        }

        public void Hide() => gameObject.SetActive(false);
    }
}

// ResultsHero.cs — الرقم البطل في شاشة النهاية، والباقي جدول صغير تحته.
// ملف جديد. بيتحط على GameObject فاضي جوه مشهد النتائج.
//
// الفكرة من الريل: رقم واحد ضخم في النص هو البطل، وباقي الأرقام جدول صغير.
// الرقم بيطلع من صفر لقمته في ٠٫٩ ثانية مع نبضة حجم في الآخر.
//
// سطور التحقق: RESULTS_HERO value=… label=… rows=… anim_ms=900

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Results
{
    public sealed class ResultsHero : MonoBehaviour
    {
        [Header("المقاسات على 844×390")]
        [SerializeField] float _heroFontSize = 96f;
        [SerializeField] float _rowFontSize = 18f;
        [SerializeField] float _countUpSeconds = 0.9f;

        [Header("الألوان")]
        [SerializeField] Color _heroColor = new Color(1f, 0.62f, 0.26f, 1f);
        [SerializeField] Color _labelColor = new Color(0.75f, 0.78f, 0.82f, 1f);

        TextMeshProUGUI _hero;
        TextMeshProUGUI _heroLabel;
        RectTransform _rowsRoot;
        int _target;
        float _t0;
        bool _animating;

        void Awake()
        {
            Build();
        }

        void Build()
        {
            var canvasGo = new GameObject("ResultsCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var heroGo = new GameObject("Hero", typeof(RectTransform));
            heroGo.transform.SetParent(canvasGo.transform, false);
            var hrt = heroGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.5f, 0.5f);
            hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.anchoredPosition = new Vector2(0f, 40f);
            hrt.sizeDelta = new Vector2(500f, 120f);
            _hero = heroGo.AddComponent<TextMeshProUGUI>();
            _hero.fontSize = _heroFontSize;
            _hero.alignment = TextAlignmentOptions.Center;
            _hero.color = _heroColor;
            _hero.text = "0";

            var labelGo = new GameObject("HeroLabel", typeof(RectTransform));
            labelGo.transform.SetParent(canvasGo.transform, false);
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 0.5f);
            lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = new Vector2(0f, -30f);
            lrt.sizeDelta = new Vector2(500f, 32f);
            _heroLabel = labelGo.AddComponent<TextMeshProUGUI>();
            _heroLabel.fontSize = 22f;
            _heroLabel.alignment = TextAlignmentOptions.Center;
            _heroLabel.color = _labelColor;
            _heroLabel.text = "";

            var rowsGo = new GameObject("Rows", typeof(RectTransform));
            rowsGo.transform.SetParent(canvasGo.transform, false);
            _rowsRoot = rowsGo.GetComponent<RectTransform>();
            _rowsRoot.anchorMin = new Vector2(0f, 0f);
            _rowsRoot.anchorMax = new Vector2(1f, 0f);
            _rowsRoot.pivot = new Vector2(0.5f, 0f);
            _rowsRoot.offsetMin = new Vector2(0f, 12f);
            _rowsRoot.offsetMax = new Vector2(0f, 12f + 28f * 5);
        }

        /// <summary>hero = الرقم اللي يستاهل، rows = (اسم, قيمة) للباقي.</summary>
        public void Show(int heroValue, string heroLabel, (string name, string value)[] rows)
        {
            _target = heroValue;
            _heroLabel.text = heroLabel;
            _t0 = Time.time;
            _animating = true;
            _hero.text = "0";

            foreach (Transform child in _rowsRoot) Destroy(child.gameObject);
            if (rows != null)
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    var go = new GameObject("Row" + i, typeof(RectTransform));
                    go.transform.SetParent(_rowsRoot, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(1f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.offsetMin = new Vector2(0f, i * 28f);
                    rt.offsetMax = new Vector2(0f, i * 28f + 24f);
                    var tmp = go.AddComponent<TextMeshProUGUI>();
                    tmp.fontSize = _rowFontSize;
                    tmp.color = _labelColor;
                    tmp.alignment = TextAlignmentOptions.Midline;
                    tmp.text = $"{rows[i].name}   ·   {rows[i].value}";
                }
            }

            Debug.Log($"RESULTS_HERO value={heroValue} label={heroLabel} rows={(rows == null ? 0 : rows.Length)} anim_ms={(int)(_countUpSeconds * 1000f)}");
        }

        void Update()
        {
            if (!_animating) return;
            float k = Mathf.Clamp01((Time.time - _t0) / _countUpSeconds);
            _hero.text = Mathf.RoundToInt(Mathf.Lerp(0f, _target, Mathf.SmoothStep(0f, 1f, k))).ToString();

            if (k >= 1f)
            {
                _animating = false;
                _hero.text = _target.ToString();
                // نبضة حجم في الآخر
                var t = _hero.rectTransform;
                t.localScale = Vector3.one * 1.08f;
                StartCoroutine(Shrink(t));
            }
        }

        System.Collections.IEnumerator Shrink(RectTransform t)
        {
            float s = 1.08f;
            while (s > 1f)
            {
                s = Mathf.MoveTowards(s, 1f, Time.deltaTime * 0.5f);
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one;
            Debug.Log($"RESULTS_HERO settled value={_target}");
        }
    }
}

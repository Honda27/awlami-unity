// MissionScreen.cs — شاشة المهام: عقد مربوطة، وعقدة واحدة بس بتنوّر.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة من الريل: الشاشة ثابتة، والحركة الوحيدة إن العقدة الجاية تنوّر —
// فالعين بتمشي في المسار بدل ما كل حاجة تتحرك.
//
// يسار: ٥ مهام يومية في عمود مربوط بخط.
// يمين: ٧ مهام أسبوعية في عمودين.
// العقدة اللي بعدها = مضيئة + إطار أكسنت. الباقي رمادي. المكتمل = ✓.
//
// سطور التحقق: MISSION_UI open=1 nodes=… next=… done=…

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Awlamy.BattleRoyale.Missions;

namespace Awlamy.BattleRoyale.Missions
{
    public sealed class MissionScreen : MonoBehaviour
    {
        [Header("المقاسات على 844×390")]
        [SerializeField] float _nodeWidth = 200f;
        [SerializeField] float _nodeHeight = 44f;
        [SerializeField] float _gap = 10f;

        [Header("الألوان")]
        [SerializeField] Color _idle = new Color(0.24f, 0.26f, 0.31f, 1f);
        [SerializeField] Color _active = new Color(0.30f, 0.33f, 0.42f, 1f);
        [SerializeField] Color _done = new Color(0.18f, 0.34f, 0.24f, 1f);
        [SerializeField] Color _accent = new Color(1f, 0.62f, 0.26f, 1f);

        RectTransform _dailyRoot;
        RectTransform _weeklyRoot;
        readonly List<RectTransform> _dailyNodes = new List<RectTransform>();
        readonly List<RectTransform> _weeklyNodes = new List<RectTransform>();
        readonly List<RectTransform> _sparks = new List<RectTransform>();
        readonly List<Image> _sparkImgs = new List<Image>();
        readonly List<Vector2> _sparkFrom = new List<Vector2>();
        readonly List<Vector2> _sparkTo = new List<Vector2>();

        [Header("النور المتحرك على الوصلة")]
        [SerializeField] float _sparkSpeed = 90f;      // بكسل/ثانية
        [SerializeField] float _sparkSize = 7f;
        [SerializeField] float _sparkPause = 0.35f;

        void Awake()
        {
            Build();
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (MissionService.Instance != null) MissionService.Instance.OnProgress += OnMissionChanged;
            Refresh();
        }

        void OnDisable()
        {
            if (MissionService.Instance != null) MissionService.Instance.OnProgress -= OnMissionChanged;
        }

        void OnMissionChanged(MissionService.Mission m) => Refresh();

        void Build()
        {
            var canvasGo = new GameObject("MissionCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 46;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            var bgrt = bg.GetComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero;
            bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.08f, 0.94f);

            _dailyRoot = Column(canvasGo.transform, "Daily", new Vector2(28f, 0f), new Vector2(28f + _nodeWidth, 0f));
            _weeklyRoot = Column(canvasGo.transform, "Weekly", new Vector2(280f, 0f), new Vector2(280f + _nodeWidth, 0f));

            Header(canvasGo.transform, "اليومي", new Vector2(28f, -18f));
            Header(canvasGo.transform, "الأسبوعي", new Vector2(280f, -18f));
        }

        RectTransform Column(Transform parent, string name, Vector2 minX, Vector2 maxX)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(minX.x, -44f);
            rt.sizeDelta = new Vector2(maxX.x - minX.x, 300f);
            return rt;
        }

        void Header(Transform parent, string text, Vector2 pos)
        {
            var go = new GameObject("Header", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(200f, 22f);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = 18f;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.MidlineLeft;
        }

        void Refresh()
        {
            var svc = MissionService.Instance;
            if (svc == null) return;

            BuildColumn(_dailyRoot, svc.List(MissionService.Period.Daily), _dailyNodes, vertical: true);
            BuildColumn(_weeklyRoot, svc.List(MissionService.Period.Weekly), _weeklyNodes, vertical: true);

            var next = NextIncomplete(svc);
            int done = svc.CompletedCount(MissionService.Period.Daily) + svc.CompletedCount(MissionService.Period.Weekly);
            Debug.Log($"MISSION_UI open=1 nodes={_dailyNodes.Count + _weeklyNodes.Count} next={(next != null ? next.id : "-")} done={done}");
        }

        MissionService.Mission NextIncomplete(MissionService svc)
        {
            foreach (var m in svc.List(MissionService.Period.Daily))
                if (m.progress < m.target) return m;
            foreach (var m in svc.List(MissionService.Period.Weekly))
                if (m.progress < m.target) return m;
            return null;
        }

        void BuildColumn(RectTransform root, List<MissionService.Mission> list, List<RectTransform> cache, bool vertical)
        {
            foreach (var rt in cache) if (rt != null) Destroy(rt.gameObject);
            cache.Clear();
            _sparks.Clear();
            _sparkImgs.Clear();
            _sparkFrom.Clear();
            _sparkTo.Clear();

            var next = NextIncomplete(MissionService.Instance);
            float y = 0f;

            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                bool complete = m.progress >= m.target;
                bool isNext = next != null && next.id == m.id;

                var node = new GameObject("Node_" + m.id, typeof(RectTransform), typeof(Image));
                node.transform.SetParent(root, false);
                var rt = node.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(_nodeWidth, _nodeHeight);
                rt.anchoredPosition = new Vector2(0f, -y);

                var img = node.GetComponent<Image>();
                img.color = complete ? _done : (isNext ? _active : _idle);

                if (isNext)
                {
                    var outline = node.AddComponent<Outline>();
                    outline.effectColor = _accent;
                    outline.effectDistance = new Vector2(2f, -2f);
                }

                var label = new GameObject("Label", typeof(RectTransform));
                label.transform.SetParent(node.transform, false);
                var lrt = label.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(8f, 0f);
                lrt.offsetMax = new Vector2(-8f, 0f);
                var t = label.AddComponent<TextMeshProUGUI>();
                t.fontSize = 13f;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                t.color = complete ? new Color(0.7f, 0.95f, 0.75f) : (isNext ? Color.white : new Color(0.6f, 0.63f, 0.68f));
                t.text = $"{(complete ? "✓ " : "")}{m.title}  {m.progress}/{m.target}";

                cache.Add(rt);

                // الوصلة للمهمة اللي بعدها — خط + نور بيمشي عليه لو دي الوصلة الجاية
                if (i < list.Count - 1)
                {
                    var link = new GameObject("Link", typeof(RectTransform), typeof(Image));
                    link.transform.SetParent(root, false);
                    var krt = link.GetComponent<RectTransform>();
                    krt.anchorMin = new Vector2(0f, 1f);
                    krt.anchorMax = new Vector2(0f, 1f);
                    krt.pivot = new Vector2(0f, 1f);
                    krt.sizeDelta = new Vector2(2f, _gap);
                    krt.anchoredPosition = new Vector2(_nodeWidth * 0.5f, -(y + _nodeHeight));
                    bool travelled = complete;
                    link.GetComponent<Image>().color = travelled
                        ? new Color(0.55f, 0.85f, 0.60f, 0.9f)
                        : new Color(0.35f, 0.37f, 0.42f, 0.8f);
                    cache.Add(krt);

                    if (isNext)
                    {
                        var spark = new GameObject("Spark", typeof(RectTransform), typeof(Image));
                        spark.transform.SetParent(root, false);
                        var srt = spark.GetComponent<RectTransform>();
                        srt.anchorMin = new Vector2(0f, 1f);
                        srt.anchorMax = new Vector2(0f, 1f);
                        srt.pivot = new Vector2(0.5f, 0.5f);
                        srt.sizeDelta = new Vector2(_sparkSize, _sparkSize);
                        spark.GetComponent<Image>().color = _accent;
                        _sparks.Add(srt);
                        _sparkImgs.Add(srt.GetComponent<Image>());
                        _sparkFrom.Add(new Vector2(_nodeWidth * 0.5f, -(y + _nodeHeight)));
                        _sparkTo.Add(new Vector2(_nodeWidth * 0.5f, -(y + _nodeHeight + _gap)));
                        cache.Add(srt);
                    }
                }

                y += _nodeHeight + _gap;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        void Update()
        {
            if (_sparks.Count == 0) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _sparks.Count; i++)
            {
                var srt = _sparks[i];
                if (srt == null) continue;

                float dist = Vector2.Distance(_sparkFrom[i], _sparkTo[i]);
                float travelTime = Mathf.Max(0.05f, dist / Mathf.Max(1f, _sparkSpeed));
                float cycle = travelTime + _sparkPause;
                float k = Mathf.Repeat(t, cycle);

                float travel = Mathf.Clamp01(k / travelTime);
                srt.anchoredPosition = Vector2.Lerp(_sparkFrom[i], _sparkTo[i], travel);

                float alpha = k <= travelTime ? 1f : Mathf.Clamp01(1f - (k - travelTime) / Mathf.Max(0.0001f, _sparkPause));
                var img = i < _sparkImgs.Count ? _sparkImgs[i] : null;
                if (img == null) continue;
                var c = img.color;
                img.color = new Color(c.r, c.g, c.b, alpha);
            }
        }

        public void Close() => gameObject.SetActive(false);
    }
}

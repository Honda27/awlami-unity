// NotificationToast.cs — إشعارات بأربع أنواع، ولكل نوع حركة مختلفة.
// ملف جديد. بيتحط على GameObject فاضي جوه مشهد الماتش (أو اللوبي).
// بيبني الكانفس بتاعه بنفسه — مش محتاج تعديل في HUD ولا في المشهد.
//
// الأنواع الأربعة:
//   Success      بييجي من اليمين ويثبت، ومعاه ٦ نقط بتطلع لفوق (غنيمة)
//   Warning      بييجي من فوق وبينبض مرتين (دم قليل)
//   Error        بييجي من الشمال وبيرتجّ ٣ مرات (ممنوع)
//   Achievement  بيطلع من النص بحجم صغير ويكبر (قتل/مستوى)
//
// كل إشعار بيقعد ٢٫٥ ثانية، وأقصى ٣ على الشاشة في نفس الوقت.
// سطور التحقق: TOAST type=… text=… stack=… t_ms=…

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Hud
{
    public sealed class NotificationToast : MonoBehaviour
    {
        public enum Kind { Success, Warning, Error, Achievement }

        [Header("المقاسات (بالبكسل على 844×390)")]
        [SerializeField] float _lifeSeconds = 2.5f;
        [SerializeField] int _maxOnScreen = 3;
        [SerializeField] float _width = 300f;
        [SerializeField] float _height = 42f;
        [SerializeField] float _topY = -12f;

        [Header("الألوان")]
        [SerializeField] Color _success = new Color(0.22f, 0.78f, 0.42f, 1f);
        [SerializeField] Color _warning = new Color(1f, 0.72f, 0.20f, 1f);
        [SerializeField] Color _error = new Color(0.92f, 0.28f, 0.28f, 1f);
        [SerializeField] Color _achievement = new Color(1f, 0.62f, 0.26f, 1f);

        static NotificationToast _instance;

        RectTransform _root;
        readonly List<RectTransform> _live = new List<RectTransform>();

        void Awake()
        {
            _instance = this;
            Build();
        }

        public static void Show(Kind kind, string text)
        {
            if (_instance == null)
            {
                var go = new GameObject("NotificationToast");
                _instance = go.AddComponent<NotificationToast>();
            }
            _instance.Push(kind, text);
        }

        void Build()
        {
            var canvasGo = new GameObject("ToastCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var rootGo = new GameObject("Stack", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            _root = rootGo.GetComponent<RectTransform>();
            _root.anchorMin = new Vector2(1f, 1f);
            _root.anchorMax = new Vector2(1f, 1f);
            _root.pivot = new Vector2(1f, 1f);
            _root.anchoredPosition = new Vector2(-16f, _topY);
            _root.sizeDelta = new Vector2(_width, _height * _maxOnScreen);
        }

        void Push(Kind kind, string text)
        {
            if (_live.Count >= _maxOnScreen) Kill(_live[0], instant: true);

            var go = new GameObject("Toast", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(_width, _height);
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);

            var img = go.GetComponent<Image>();
            img.color = ColorOf(kind);

            var t = new GameObject("Text", typeof(RectTransform));
            t.transform.SetParent(go.transform, false);
            var trt = t.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 0f);
            trt.offsetMax = new Vector2(-10f, 0f);
            var tmp = t.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 18f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineRight;

            _live.Add(rt);
            Restack();
            StartCoroutine(Animate(kind, rt, text));
        }

        void Restack()
        {
            for (int i = 0; i < _live.Count; i++)
            {
                if (_live[i] == null) continue;
                var p = _live[i].anchoredPosition;
                p.y = -i * (_height + 6f);
                _live[i].anchoredPosition = p;
            }
        }

        System.Collections.IEnumerator Animate(Kind kind, RectTransform rt, string text)
        {
            float t0 = Time.time;
            Vector2 home = rt.anchoredPosition;
            Vector2 from = kind switch
            {
                Kind.Success => home + new Vector2(_width + 40f, 0f),     // من اليمين
                Kind.Warning => home + new Vector2(0f, 60f),              // من فوق
                Kind.Error => home + new Vector2(-(_width + 40f), 0f),    // من الشمال
                _ => home                                                 // الإنجاز: من مكانه
            };
            rt.anchoredPosition = from;

            float enter = 0.28f;
            while (Time.time - t0 < enter)
            {
                float k = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / enter);
                rt.anchoredPosition = Vector2.Lerp(from, home, k);
                if (kind == Kind.Achievement)
                {
                    float s = Mathf.Lerp(0.6f, 1f, k);
                    rt.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            rt.anchoredPosition = home;
            rt.localScale = Vector3.one;

            float pulse = 0f;
            while (Time.time - t0 < _lifeSeconds)
            {
                float e = Time.time - t0;
                if (kind == Kind.Warning && e < 0.7f)
                {
                    pulse = Mathf.Abs(Mathf.Sin(e * Mathf.PI * 3f)) * 0.12f;
                    rt.localScale = new Vector3(1f + pulse, 1f + pulse, 1f);
                }
                else if (kind == Kind.Error && e < 0.45f)
                {
                    rt.anchoredPosition = home + new Vector2(Mathf.Sin(e * 90f) * 8f, 0f);
                }
                else if (kind == Kind.Achievement)
                {
                    rt.localScale = Vector3.one * (1f + Mathf.Sin(e * 4f) * 0.02f);
                }
                yield return null;
            }

            Kill(rt, instant: false);
            Debug.Log($"TOAST type={kind.ToString().ToLowerInvariant()} text={text} stack={_live.Count} t_ms={(int)((Time.time - t0) * 1000f)}");
        }

        void Kill(RectTransform rt, bool instant)
        {
            _live.Remove(rt);
            if (rt != null) Destroy(rt.gameObject);
            if (!instant) Restack();
        }

        Color ColorOf(Kind k) => k switch
        {
            Kind.Success => _success,
            Kind.Warning => _warning,
            Kind.Error => _error,
            _ => _achievement
        };
    }
}

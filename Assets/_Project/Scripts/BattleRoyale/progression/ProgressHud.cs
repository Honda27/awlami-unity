// ProgressHud.cs — شريط XP ورقم مستوى. ملف لوحده.
// ملف جديد. بيتحط على GameObject فاضي جوه اللوبي (أو الماتش).
// بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// بيسمع ProgressionService.OnXpChanged و OnLevelUp.
// عند الصعود: الرقم بيقفز، شريط الخبرة بيرجع صفر، وتحته سطر «مستوى جديد» ٢ ثانية.
//
// سطور التحقق: PROGRESS_UI ready=1 · PROGRESS_UI level=… xp=…/… · PROGRESS_UI levelup=…

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Progression
{
    public sealed class ProgressHud : MonoBehaviour
    {
        [Header("المقاسات على 844×390")]
        [SerializeField] Vector2 _barSize = new Vector2(150f, 8f);
        [SerializeField] Vector2 _anchorOffset = new Vector2(-16f, -12f);
        [SerializeField] float _levelFontSize = 20f;

        [Header("الألوان")]
        [SerializeField] Color _fill = new Color(1f, 0.62f, 0.26f, 1f);
        [SerializeField] Color _back = new Color(0.16f, 0.17f, 0.21f, 1f);
        [SerializeField] Color _text = Color.white;

        RectTransform _fillRect;
        TextMeshProUGUI _levelText;
        TextMeshProUGUI _xpText;
        TextMeshProUGUI _levelUpFlash;
        float _flashUntil;

        void Awake()
        {
            Build();
        }

        void OnEnable()
        {
            var svc = ProgressionService.Instance;
            if (svc == null) return;
            svc.OnXpChanged += OnXp;
            svc.OnLevelUp += OnLevelUp;
            Refresh(svc.Level, svc.Xp, svc.XpForNext);
        }

        void OnDisable()
        {
            var svc = ProgressionService.Instance;
            if (svc == null) return;
            svc.OnXpChanged -= OnXp;
            svc.OnLevelUp -= OnLevelUp;
        }

        void Build()
        {
            var canvasGo = new GameObject("ProgressCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 22;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            // رقم المستوى
            var lvlGo = new GameObject("Level", typeof(RectTransform));
            lvlGo.transform.SetParent(canvasGo.transform, false);
            var lrt = lvlGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(1f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(1f, 1f);
            lrt.anchoredPosition = _anchorOffset + new Vector2(0f, 18f);
            lrt.sizeDelta = new Vector2(_barSize.x, 26f);
            _levelText = lvlGo.AddComponent<TextMeshProUGUI>();
            _levelText.fontSize = _levelFontSize;
            _levelText.color = _text;
            _levelText.alignment = TextAlignmentOptions.MidlineRight;
            _levelText.text = "مستوى 1";

            // خلفية الشريط
            var backGo = new GameObject("BarBack", typeof(RectTransform), typeof(Image));
            backGo.transform.SetParent(canvasGo.transform, false);
            var brt = backGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = _anchorOffset;
            brt.sizeDelta = _barSize;
            backGo.GetComponent<Image>().color = _back;

            // التعبئة
            var fillGo = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(backGo.transform, false);
            _fillRect = fillGo.GetComponent<RectTransform>();
            _fillRect.anchorMin = new Vector2(0f, 0f);
            _fillRect.anchorMax = new Vector2(0f, 1f);
            _fillRect.pivot = new Vector2(0f, 0.5f);
            _fillRect.offsetMin = Vector2.zero;
            _fillRect.offsetMax = Vector2.zero;
            _fillRect.sizeDelta = new Vector2(0f, 0f);
            fillGo.GetComponent<Image>().color = _fill;

            // رقم الخبرة
            var xpGo = new GameObject("XpText", typeof(RectTransform));
            xpGo.transform.SetParent(canvasGo.transform, false);
            var xrt = xpGo.GetComponent<RectTransform>();
            xrt.anchorMin = new Vector2(1f, 1f);
            xrt.anchorMax = new Vector2(1f, 1f);
            xrt.pivot = new Vector2(1f, 1f);
            xrt.anchoredPosition = _anchorOffset + new Vector2(0f, -14f);
            xrt.sizeDelta = new Vector2(_barSize.x, 18f);
            _xpText = xpGo.AddComponent<TextMeshProUGUI>();
            _xpText.fontSize = 12f;
            _xpText.color = new Color(0.72f, 0.75f, 0.80f, 1f);
            _xpText.alignment = TextAlignmentOptions.MidlineRight;
            _xpText.text = "0 / 100";

            // وميض الصعود
            var flashGo = new GameObject("LevelUp", typeof(RectTransform));
            flashGo.transform.SetParent(canvasGo.transform, false);
            var frt = flashGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(1f, 1f);
            frt.anchorMax = new Vector2(1f, 1f);
            frt.pivot = new Vector2(1f, 1f);
            frt.anchoredPosition = _anchorOffset + new Vector2(0f, -34f);
            frt.sizeDelta = new Vector2(_barSize.x, 20f);
            _levelUpFlash = flashGo.AddComponent<TextMeshProUGUI>();
            _levelUpFlash.fontSize = 14f;
            _levelUpFlash.color = _fill;
            _levelUpFlash.alignment = TextAlignmentOptions.MidlineRight;
            _levelUpFlash.text = "";
            flashGo.SetActive(false);

            Debug.Log("PROGRESS_UI ready=1");
        }

        void OnXp(int xp, int xpForNext)
        {
            var svc = ProgressionService.Instance;
            if (svc == null) return;
            Refresh(svc.Level, xp, xpForNext);
        }

        void OnLevelUp(int level)
        {
            if (_levelUpFlash != null)
            {
                _levelUpFlash.text = $"مستوى {level}";
                _levelUpFlash.transform.parent.gameObject.SetActive(true);
                _levelUpFlash.gameObject.SetActive(true);
            }
            _flashUntil = Time.unscaledTime + 2f;
            Debug.Log($"PROGRESS_UI levelup={level}");
        }

        void Refresh(int level, int xp, int xpForNext)
        {
            if (_levelText != null) _levelText.text = $"مستوى {level}";
            if (_xpText != null) _xpText.text = $"{xp} / {xpForNext}";

            if (_fillRect != null)
            {
                float k = xpForNext <= 0 ? 1f : Mathf.Clamp01((float)xp / xpForNext);
                var parent = _fillRect.parent as RectTransform;
                float w = parent != null ? parent.rect.width : _barSize.x;
                _fillRect.sizeDelta = new Vector2(w * k, 0f);
            }

            Debug.Log($"PROGRESS_UI level={level} xp={xp}/{xpForNext}");
        }

        void Update()
        {
            if (_flashUntil > 0f && Time.unscaledTime > _flashUntil)
            {
                _flashUntil = 0f;
                if (_levelUpFlash != null) _levelUpFlash.gameObject.SetActive(false);
            }
        }
    }
}

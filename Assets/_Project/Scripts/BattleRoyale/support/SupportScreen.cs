// SupportScreen.cs — شاشة الإبلاغ: تصنيف + وصف + إرسال + كود.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة: اللاعب بيدوس تصنيف، بيكتب في خانة، بيدوس «إرسال»، وبيطلعله كود ينسخه.
// كل حاجة بتروح لـSupportReporter اللي بيلقط اللوج وبيانات الجهاز.
//
// سطور التحقق: SUPPORT_UI open=1 cat=… · SUPPORT_UI sent=1 code=…

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Support
{
    public sealed class SupportScreen : MonoBehaviour
    {
        [SerializeField] SupportReporter _reporter;

        RectTransform _root;
        TMP_InputField _input;
        TextMeshProUGUI _result;
        Button _send;
        SupportReporter.Category _category = SupportReporter.Category.Bug;

        void Awake()
        {
            if (_reporter == null) _reporter = FindObjectOfType<SupportReporter>(true);
            Build();
            gameObject.SetActive(false);
        }

        void Build()
        {
            var canvasGo = new GameObject("SupportCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 48;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            _root = panel.GetComponent<RectTransform>();
            _root.anchorMin = new Vector2(0.5f, 0.5f);
            _root.anchorMax = new Vector2(0.5f, 0.5f);
            _root.pivot = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = new Vector2(520f, 300f);
            panel.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.10f, 0.97f);

            Title(panel.transform, "الإبلاغ", new Vector2(12f, -34f));

            // تصنيفات
            string[] names = { "مشكلة", "لاعب", "إساءة", "تاني" };
            for (int i = 0; i < names.Length; i++)
            {
                int captured = i;
                var b = Button(panel.transform, names[i],
                    new Vector2(12f + i * 124f, -70f), new Vector2(120f, 30f),
                    () => SetCategory((SupportReporter.Category)captured));
                if (i == 0) b.GetComponent<Image>().color = new Color(0.9f, 0.55f, 0.2f, 1f);
            }

            // خانة الوصف
            var inputGo = new GameObject("Input", typeof(RectTransform), typeof(Image));
            inputGo.transform.SetParent(panel.transform, false);
            var irt = inputGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 1f);
            irt.anchorMax = new Vector2(1f, 1f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.offsetMin = new Vector2(12f, -220f);
            irt.offsetMax = new Vector2(-12f, -110f);
            inputGo.GetComponent<Image>().color = new Color(0.15f, 0.16f, 0.20f, 1f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(inputGo.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 6f);
            trt.offsetMax = new Vector2(-8f, -6f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.fontSize = 15f;
            text.color = Color.white;
            text.enableWordWrapping = true;
            _input = inputGo.AddComponent<TMP_InputField>();
            _input.textComponent = text;
            _input.placeholder = text;
            _input.lineType = TMP_InputField.LineType.MultiLineNewline;

            _send = Button(panel.transform, "إرسال", new Vector2(12f, 12f), new Vector2(140f, 34f), OnSend);
            _send.GetComponent<Image>().color = new Color(0.24f, 0.52f, 0.86f, 1f);

            Button(panel.transform, "نسخ الكود", new Vector2(160f, 12f), new Vector2(120f, 34f), () =>
            {
                if (_reporter != null) _reporter.CopyCodeToClipboard();
            });

            Button(panel.transform, "إغلاق", new Vector2(420f, 12f), new Vector2(88f, 34f), Close);

            _result = Label(panel.transform, "Result", new Vector2(290f, 12f), new Vector2(200f, 34f), 14f);
        }

        void Title(Transform parent, string text, Vector2 pos)
        {
            var t = Label(parent, "Title", pos, new Vector2(300f, 26f), 20f);
            t.text = text;
        }

        TextMeshProUGUI Label(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = fontSize;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            return t;
        }

        Button Button(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.30f, 1f);
            go.GetComponent<Button>().onClick.AddListener(onClick);

            var t = Label(go.transform, "Label", Vector2.zero, size, 14f);
            t.alignment = TextAlignmentOptions.Center;
            t.text = label;
            var lrt = t.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }

        void SetCategory(SupportReporter.Category c)
        {
            _category = c;
            Debug.Log($"SUPPORT_UI open=1 cat={c}");
        }

        void OnSend()
        {
            if (_reporter == null)
            {
                Debug.LogWarning("SUPPORT_UI no_reporter");
                return;
            }
            string text = _input != null ? _input.text : "";
            string code = _reporter.Report(_category, text);
            if (_result != null)
            {
                _result.text = code.Length > 0 ? "تم · " + code : "فشل — اكتب وصف";
                _result.color = code.Length > 0 ? new Color(0.4f, 0.9f, 0.55f) : new Color(0.9f, 0.4f, 0.4f);
            }
            Debug.Log($"SUPPORT_UI sent={(code.Length > 0 ? 1 : 0)} code={code}");
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Debug.Log("SUPPORT_UI open=1");
        }

        public void Close() => gameObject.SetActive(false);
    }
}

// ResultsScreen.cs — شاشة النتائج. بتبني واجهتها بالكود على مفاتيح DS الموجودة (مفيش لون جديد)،
// بتقرا ResultsManager.Current، وبتعرض ١٠ صفوف + صفّي مثبّت فوق بلون Primary، وزر رجوع للوبي.
using System.Text;
using Awlamy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class ResultsScreen : MonoBehaviour
{
    [SerializeField] private int _visibleRows = 10;

    private void Start()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();   // مع Input System 1.14.2 القديم بيقفل كل زر في سكوت
        }
        Build();
    }

    private void Build()
    {
        var canvasGo = new GameObject("ResultsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(844f, 390f);
        scaler.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

        // خلفية
        var bg = Panel(canvasGo.transform, "Bg", DS.Color.Bg);
        Stretch(bg);

        bool has = ResultsManager.HasResult;
        var r = ResultsManager.Current;

        // كارت
        var card = Panel(canvasGo.transform, "Card", DS.Color.Surface);
        var crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.06f, 0.08f);
        crt.anchorMax = new Vector2(0.94f, 0.92f);
        crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

        // العنوان
        bool won = has && r.MyPlacement == 1;
        string title = !has ? "اتقطعت" : (won ? "فوز" : "انتهى الماتش");
        var t = Text(card.transform, "Title", title, DS.Type.H1, won ? DS.Color.Success : DS.Color.Danger);
        var trt = t.rectTransform;
        trt.anchorMin = new Vector2(0f, 0.88f); trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(DS.Space.LG, 0f); trt.offsetMax = new Vector2(-DS.Space.LG, -DS.Space.MD);

        // المركز + إحصاءاتي
        string mine = has
            ? $"مركزي {r.MyPlacement} · قتل {r.MyKills} · ضرر {r.MyDamage:F0} · {r.MySurvivalSeconds:F0}ث"
            : "مفيش نتيجة متزامنة — ارجع للوبي";
        var mt = Text(card.transform, "Mine", mine, DS.Type.H3, DS.Color.Primary);
        var mrt = mt.rectTransform;
        mrt.anchorMin = new Vector2(0f, 0.80f); mrt.anchorMax = new Vector2(1f, 0.88f);
        mrt.offsetMin = new Vector2(DS.Space.LG, 0f); mrt.offsetMax = new Vector2(-DS.Space.LG, 0f);

        // جدول ١٠ صفوف
        if (has && r.Rows != null)
        {
            var sb = new StringBuilder();
            int n = Mathf.Min(_visibleRows, r.Rows.Count);
            for (int i = 0; i < n; i++)
            {
                var row = r.Rows[i];
                sb.Append(i + 1).Append(". ").Append(row.PlayerName)
                  .Append("  —  ").Append(row.Kills).Append(" قتل · ").Append(row.Score).Append(" نقطة\n");
            }
            if (r.Rows.Count > n) sb.Append("+").Append(r.Rows.Count - n).Append(" لاعب كمان\n");

            var rowsText = Text(card.transform, "Rows", sb.ToString(), DS.Type.Body, DS.Color.TextDim);
            var rrt = rowsText.rectTransform;
            rrt.anchorMin = new Vector2(0f, 0.18f); rrt.anchorMax = new Vector2(1f, 0.78f);
            rrt.offsetMin = new Vector2(DS.Space.LG, 0f); rrt.offsetMax = new Vector2(-DS.Space.LG, 0f);
        }

        // زر الرجوع
        var btnGo = new GameObject("BackButton", typeof(Image), typeof(Button));
        btnGo.transform.SetParent(card.transform, false);
        btnGo.GetComponent<Image>().color = DS.Color.Primary;
        var brt = btnGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.08f, 0.03f); brt.anchorMax = new Vector2(0.92f, 0.14f);
        brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
        var label = Text(btnGo.transform, "Label", "رجوع للوبي", DS.Type.BodyLg, DS.Color.Bg);
        Stretch(label.gameObject);
        label.alignment = TextAlignmentOptions.Center;
        btnGo.GetComponent<Button>().onClick.AddListener(() => Guard.Or(ResultsManager.Instance, "ResultsManager")?.BackToLobby());

        Debug.Log($"GATE_RESULTS_SCREEN built=true has={has} rows={(r.Rows != null ? r.Rows.Count : 0)} myPlacement={r.MyPlacement}");
    }

    private static GameObject Panel(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = c;
        return go;
    }

    private static TextMeshProUGUI Text(Transform parent, string name, string body, int size, Color c)
    {
        var go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = body;
        t.fontSize = size;
        t.color = c;
        t.enableWordWrapping = true;
        return t;
    }

    private static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) return;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}

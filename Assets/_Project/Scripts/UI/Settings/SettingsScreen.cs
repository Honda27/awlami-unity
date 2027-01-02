// PATH: Assets/_Project/Scripts/UI/Settings/SettingsScreen.cs
// بيتحقق منه: شاشة إعدادات بتفتح وتقفل، وبتغيّر الحساسية والصوت والجودة وتحفظهم في SettingsManager.
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// شاشة الإعدادات — بتتبني من الكود، مش محتاجة بريفاب ولا تعديل في المشهد.
/// بتقرا وتكتب على SettingsManager الموجود، وبتنادي Save() بتاعه.
/// سطور التحقق: SETTINGS_OPEN · SETTINGS_CLOSE · SETTINGS_APPLY · SETTINGS_SAVE
/// </summary>
public class SettingsScreen : MonoBehaviour
{
    public static SettingsScreen Instance { get; private set; }

    [SerializeField] private Key _toggleKey = Key.Escape;   // Input System الجديد — المشروع مش على القديم

    private GameObject _root;
    private Slider _sensitivity;
    private Slider _music;
    private Slider _sfx;
    private TMP_Dropdown _quality;
    private bool _built;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb[_toggleKey].wasPressedThisFrame) Toggle();
    }

    public void Toggle()
    {
        if (_root != null && _root.activeSelf) Close(); else Open();
    }

    public void Open()
    {
        if (!_built) Build();
        _root.SetActive(true);
        SyncFromSettings();
        Debug.Log("SETTINGS_OPEN");
    }

    public void Close()
    {
        if (_root != null) _root.SetActive(false);
        Debug.Log("SETTINGS_CLOSE");
    }

    // ── البناء ──────────────────────────────────────────────────────
    private void Build()
    {
        var canvasGo = new GameObject("SettingsCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(844f, 390f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        _root = new GameObject("Panel");
        _root.transform.SetParent(canvasGo.transform, false);
        var img = _root.AddComponent<Image>();
        img.color = new Color(0.06f, 0.07f, 0.09f, 0.96f);
        var rt = _root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(560f, 320f);

        AddLabel(_root.transform, "الإعدادات", new Vector2(0f, 130f), 26);

        _sensitivity = AddSlider(_root.transform, "حساسية الكاميرا", new Vector2(0f, 80f), 0.2f, 3f, v =>
        {
            if (SettingsManager.Instance == null) return;
            SettingsManager.Instance.CameraSensitivity = v;
            Debug.Log($"SETTINGS_APPLY sensitivity={v:F2}");
        });

        _music = AddSlider(_root.transform, "الموسيقى", new Vector2(0f, 30f), 0f, 1f, v =>
        {
            if (SettingsManager.Instance == null) return;
            SettingsManager.Instance.MusicVolume = v;
            Debug.Log($"SETTINGS_APPLY music={v:F2}");
        });

        _sfx = AddSlider(_root.transform, "المؤثرات", new Vector2(0f, -20f), 0f, 1f, v =>
        {
            if (SettingsManager.Instance == null) return;
            SettingsManager.Instance.SFXVolume = v;
            Debug.Log($"SETTINGS_APPLY sfx={v:F2}");
        });

        _quality = AddDropdown(_root.transform, "الجودة", new Vector2(0f, -75f), new[] { "منخفضة", "متوسطة", "عالية" }, i =>
        {
            if (SettingsManager.Instance == null) return;
            SettingsManager.Instance.GraphicsQuality = i;
            QualitySettings.SetQualityLevel(i, true);
            Debug.Log($"SETTINGS_APPLY quality={i}");
        });

        AddButton(_root.transform, "حفظ وإغلاق", new Vector2(0f, -130f), () =>
        {
            SettingsManager.Instance?.Save();
            Debug.Log("SETTINGS_SAVE");
            Close();
        });

        _built = true;
    }

    private void SyncFromSettings()
    {
        var s = SettingsManager.Instance;
        if (s == null) { Debug.Log("SETTINGS_APPLY reason=no_manager"); return; }
        _sensitivity.SetValueWithoutNotify(s.CameraSensitivity);
        _music.SetValueWithoutNotify(s.MusicVolume);
        _sfx.SetValueWithoutNotify(s.SFXVolume);
        _quality.SetValueWithoutNotify(Mathf.Clamp(s.GraphicsQuality, 0, 2));
    }

    // ── عناصر ───────────────────────────────────────────────────────
    private static void AddLabel(Transform parent, string text, Vector2 pos, float size)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(520f, 34f);
        rt.anchoredPosition = pos;
    }

    private static Slider AddSlider(Transform parent, string label, Vector2 pos, float min, float max, UnityEngine.Events.UnityAction<float> onChange)
    {
        AddLabel(parent, label, pos + new Vector2(0f, 18f), 16);

        var go = new GameObject("Slider_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 18f);
        rt.anchoredPosition = pos;

        var bg = new GameObject("BG").AddComponent<Image>();
        bg.transform.SetParent(go.transform, false);
        bg.color = new Color(0.2f, 0.22f, 0.26f);
        bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        bg.rectTransform.anchoredPosition = Vector2.zero;
        bg.rectTransform.sizeDelta = new Vector2(420f, 6f);

        var fillArea = new GameObject("Fill Area").AddComponent<RectTransform>();
        fillArea.SetParent(go.transform, false);
        fillArea.anchorMin = fillArea.anchorMax = new Vector2(0.5f, 0.5f);
        fillArea.pivot = new Vector2(0.5f, 0.5f);
        fillArea.anchoredPosition = Vector2.zero;
        fillArea.sizeDelta = new Vector2(420f, 6f);
        var fill = new GameObject("Fill").AddComponent<Image>();
        fill.transform.SetParent(fillArea, false);
        fill.color = new Color(0.25f, 0.75f, 1f);
        fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        fill.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        fill.rectTransform.anchoredPosition = Vector2.zero;
        fill.rectTransform.sizeDelta = new Vector2(420f, 6f);

        var handleArea = new GameObject("Handle Slide Area").AddComponent<RectTransform>();
        handleArea.SetParent(go.transform, false);
        handleArea.anchorMin = handleArea.anchorMax = new Vector2(0.5f, 0.5f);
        handleArea.pivot = new Vector2(0.5f, 0.5f);
        handleArea.anchoredPosition = Vector2.zero;
        handleArea.sizeDelta = new Vector2(420f, 48f);
        var handle = new GameObject("Handle").AddComponent<Image>();
        handle.transform.SetParent(handleArea, false);
        handle.color = Color.white;
        handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        handle.rectTransform.anchoredPosition = Vector2.zero;
        handle.rectTransform.sizeDelta = new Vector2(24f, 24f);

        var slider = go.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min;
        slider.maxValue = max;
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }

    private static TMP_Dropdown AddDropdown(Transform parent, string label, Vector2 pos, string[] options, UnityEngine.Events.UnityAction<int> onChange)
    {
        AddLabel(parent, label, pos + new Vector2(0f, 18f), 16);

        var go = new GameObject("Dropdown_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(240f, 48f);
        rt.anchoredPosition = pos;

        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.18f, 0.2f, 0.24f);

        var dd = go.AddComponent<TMP_Dropdown>();
        dd.options.Clear();
        foreach (var o in options) dd.options.Add(new TMP_Dropdown.OptionData(o));
        dd.onValueChanged.AddListener(onChange);

        // كابشن مرئي — من غيره الـdropdown مستطيل فاضي
        var capGo = new GameObject("Caption");
        capGo.transform.SetParent(go.transform, false);
        var cap = capGo.AddComponent<TextMeshProUGUI>();
        cap.text = options.Length > 0 ? options[0] : "";
        cap.fontSize = 18;
        cap.alignment = TextAlignmentOptions.Center;
        cap.rectTransform.anchorMin = Vector2.zero;
        cap.rectTransform.anchorMax = Vector2.one;
        cap.rectTransform.offsetMin = Vector2.zero;
        cap.rectTransform.offsetMax = Vector2.zero;
        dd.captionText = cap;
        return dd;
    }

    private static void AddButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(200f, 48f);
        rt.anchoredPosition = pos;

        var img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.55f, 0.9f);

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        var txtGo = new GameObject("Text");
        txtGo.transform.SetParent(go.transform, false);
        var t = txtGo.AddComponent<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = 18;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = Vector2.zero;
        t.rectTransform.offsetMax = Vector2.zero;
    }
}

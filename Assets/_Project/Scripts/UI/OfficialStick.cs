// OfficialStick.cs — عصا الحركة بمكوّن يونتي الرسمي OnScreenStick (Input System 1.14.2).
// بديل VirtualJoystick المكتوب بإيدنا. القديم بيتنقل لـVendor~/legacy/ في نفس الكوميت.
//
// بيبني الواجهة بالكود (صفر أصول): كانفس + خلفية + مقبض + OnScreenStick.
// وبيقرأ القيمة من الجهاز الافتراضي <Gamepad>/leftStick>، ولو الجهاز مش موجود بيضيفه.
// أي فشل بيتكتب STICK_FAIL والحركة بترجع للعصا القديمة.
//
// سطور التحقق: STICK_READY · STICK_FAIL

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;

public sealed class OfficialStick : MonoBehaviour
{
    public static OfficialStick Instance { get; private set; }
    static bool _destroying;

    [SerializeField] private float _size = 260f;
    [SerializeField] private float _handleSize = 110f;
    [SerializeField] private float _margin = 140f;

    private OnScreenStick _stick;
    private RectTransform _handle;
    private Vector2 _last;

    public Vector2 InputDirection { get; private set; }
    public bool IsPressed { get; private set; }
    public bool Ready => _stick != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    // الجويستيك للماتش بس — اللوبي مالوش فيه حاجة.
    static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        bool arena = SceneGate.IsArena(scene.name);
        Debug.Log("UI_GATE stick scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
        if (_destroying) { _destroying = false; return; }   // مفيش إنشاء في نفس فريم الـDestroy
        if (!arena)
        {
            if (Instance != null)
            {
                _destroying = true;
                Instance.gameObject.SetActive(false);   // مفيش فريم يظهر فيه
                Destroy(Instance.gameObject);           // بيتنفّذ آخر الفريم
                Instance = null;
            }
            return;
        }
        if (Instance != null) { Instance.gameObject.SetActive(true); return; }
        var go = new GameObject("OfficialStick");
        Instance = go.AddComponent<OfficialStick>();
        DontDestroyOnLoad(go);
    }

    // الكائن ممكن يموت مع المشهد — لازم Instance يتصفّر معاه.
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        try { Build(); }
        catch (System.Exception e) { Debug.Log("STICK_FAIL " + e.GetType().Name + " " + e.Message); }
    }

    void Build()
    {
        // لازم EventSystem بموديول Input System عشان اللمس يوصل
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        if (Gamepad.current == null) InputSystem.AddDevice<Gamepad>();

        var canvasGo = new GameObject("StickCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = canvasGo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(844f, 390f);
        sc.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

        // الخلفية (منطقة اللمس)
        var bg = new GameObject("StickArea", typeof(Image), typeof(OnScreenStick));
        bg.transform.SetParent(canvasGo.transform, false);
        var bgImg = bg.GetComponent<Image>();
        bgImg.color = new Color(1f, 1f, 1f, 0.08f);
        var rt = bgImg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(_margin, _margin);
        rt.sizeDelta = new Vector2(_size, _size);

        // المقبض
        var h = new GameObject("Handle", typeof(Image));
        h.transform.SetParent(bg.transform, false);
        var hImg = h.GetComponent<Image>();
        hImg.color = new Color(1f, 1f, 1f, 0.35f);
        _handle = hImg.rectTransform;
        _handle.anchorMin = _handle.anchorMax = new Vector2(0.5f, 0.5f);
        _handle.sizeDelta = new Vector2(_handleSize, _handleSize);
        _handle.anchoredPosition = Vector2.zero;

        _stick = bg.GetComponent<OnScreenStick>();
        _stick.controlPath = "<Gamepad>/leftStick";
        _stick.movementRange = (_size - _handleSize) * 0.5f;

        Debug.Log($"STICK_READY controlPath={_stick.controlPath} range={_stick.movementRange} gamepad={(Gamepad.current != null)}");
    }

    void Update()
    {
        if (_stick == null) { InputDirection = Vector2.zero; IsPressed = false; return; }
        var gp = Gamepad.current;
        if (gp == null) { InputDirection = Vector2.zero; IsPressed = false; return; }

        var v = gp.leftStick.ReadValue();
        InputDirection = v;
        IsPressed = v.sqrMagnitude > 0.0004f;

        if (_handle != null)
            _handle.anchoredPosition = v * (_stick.movementRange);

        if ((v - _last).sqrMagnitude > 0.01f)
        {
            _last = v;
            Debug.Log($"STICK_MOVE x={v.x:F2} y={v.y:F2}");
        }
    }
}

// DamageNumbers.cs — أرقام الضرر الطايرة فوق اللي اتضرب (جزء من HUD جودت ٨٦–١٤٦).
// بيسمع PlayerStateMachine.OnAnyDamage، وبيحوّل مكان اللي اتضرب من العالم للشاشة.
// تركيب ذاتي وقت التشغيل — مفيش حاجة في المشهد ومفيش مكوّن بيتنسى.
// سطور التحقق: DAMAGENUM_READY · DAMAGENUM n=…

using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public sealed class DamageNumbers : MonoBehaviour
{
    public static DamageNumbers Instance { get; private set; }
    static bool _destroying;

    [SerializeField] private float _lifeSeconds = 0.9f;
    [SerializeField] private float _risePixels = 120f;
    [SerializeField] private int _maxAtOnce = 24;

    private sealed class Item { public Text text; }

    private readonly List<Item> _items = new List<Item>();
    private readonly Dictionary<string, PlayerStateMachine> _victims = new Dictionary<string, PlayerStateMachine>();
    private Canvas _canvas;
    private int _spawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    // أرقام الضرر للماتش بس.
    static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        bool arena = SceneGate.IsArena(scene.name);
        Debug.Log("UI_GATE dmgnum scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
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
        var go = new GameObject("DamageNumbers");
        Instance = go.AddComponent<DamageNumbers>();
        DontDestroyOnLoad(go);
    }

    // الكائن ممكن يموت مع المشهد — لازم Instance يتصفّر معاه.
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Awake()
    {
        var go = new GameObject("DamageNumbersCanvas", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        _canvas = go.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 90;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(844f, 390f);
        sc.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج
    }

    void OnEnable() { PlayerStateMachine.OnAnyDamage += Handle; }
    void OnDisable() { PlayerStateMachine.OnAnyDamage -= Handle; }

    // مكان الإصابة: بنلاقي PlayerStateMachine بتاع اللي اتضرب بالـnetId
    Vector2 VictimScreenPoint(string victimId)
    {
        PlayerStateMachine ph;
        if (_victims.TryGetValue(victimId, out ph) && ph != null) return Project(ph.transform);

        foreach (var p in FindObjectsOfType<PlayerStateMachine>())
        {
            if (p == null) continue;
            string id = p.netId.ToString();
            _victims[id] = p;
            if (id == victimId) return Project(p.transform);
        }
        return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    static Vector2 Project(Transform t)
    {
        var fallback = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        var cam = Camera.main;
        if (cam == null || t == null) return fallback;
        var v = cam.WorldToScreenPoint(t.position + Vector3.up * 1.6f);
        if (v.z < 0f) return fallback;
        return new Vector2(v.x, v.y);
    }

    void Handle(string victimId, string attackerId, float amount, bool isZone)
    {
        if (_canvas == null) return;
        if (_items.Count >= _maxAtOnce) return;

        var go = new GameObject("Dmg", typeof(Text));
        go.transform.SetParent(_canvas.transform, false);
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (t.font == null) t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = 42;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = isZone ? new Color(0.75f, 0.55f, 1f) : new Color(1f, 0.35f, 0.3f);
        t.text = Mathf.RoundToInt(amount).ToString();
        t.raycastTarget = false;

        var rt = t.rectTransform;
        rt.position = VictimScreenPoint(victimId);
        rt.localScale = Vector3.one * 0.6f;

        rt.DOAnchorPos(rt.anchoredPosition + new Vector2(Random.Range(-40f, 40f), _risePixels), _lifeSeconds)
          .SetEase(Ease.OutQuad);
        rt.DOScale(1.15f, _lifeSeconds * 0.35f).SetEase(Ease.OutBack);
        t.DOFade(0f, _lifeSeconds * 0.55f).SetDelay(_lifeSeconds * 0.45f).SetEase(Ease.InQuad)
         .OnComplete(() => { if (t != null) Destroy(t.gameObject); });

        _items.Add(new Item { text = t });
        _spawned++;
        if (_spawned <= 3 || _spawned % 25 == 0)
            Debug.Log($"DAMAGENUM n={_spawned} amount={amount:F0} zone={isZone} victim={victimId}");
    }

    void Update()
    {
        for (int i = _items.Count - 1; i >= 0; i--)
            if (_items[i].text == null) _items.RemoveAt(i);
    }
}

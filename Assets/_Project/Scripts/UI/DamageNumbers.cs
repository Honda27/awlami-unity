// DamageNumbers.cs — أرقام الضرر الطايرة فوق اللي اتضرب (جزء من HUD جودت ٨٦–١٤٦).
// بتسمع PlayerHealth.OnAnyDamage وبتطلع رقم في مكان الإصابة.

using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public sealed class DamageNumbers : MonoBehaviour
{
    [SerializeField] private float _lifeSeconds = 0.9f;
    [SerializeField] private float _riseSpeed = 1.4f;
    [SerializeField] private int _maxAtOnce = 24;

    private sealed class Item
    {
        public Text text;
        public RectTransform rt;
    }

    private readonly List<Item> _items = new List<Item>();
    private Canvas _canvas;
    private Camera _cam;

    void Awake()
    {
        _cam = Camera.main;
        var go = new GameObject("DamageNumbersCanvas", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        _canvas = go.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
    }

    void OnEnable() => PlayerHealth.OnAnyDamage += Handle;
    void OnDisable() => PlayerHealth.OnAnyDamage -= Handle;

    void Handle(string victimId, string attackerId, float amount, bool isZone)
    {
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

        // الحركة بـDOTween: تطلع وتختفي
        var rt = t.rectTransform;
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one * 0.6f;
        var col = t.color;
        rt.DOAnchorPos(new Vector2(Random.Range(-40f, 40f), 120f), _lifeSeconds).SetEase(Ease.OutQuad);
        rt.DOScale(1.15f, _lifeSeconds * 0.35f).SetEase(Ease.OutBack);
        t.DOFade(0f, _lifeSeconds * 0.55f).SetDelay(_lifeSeconds * 0.45f).SetEase(Ease.InQuad)
            .OnComplete(() => { if (t != null) Destroy(t.gameObject); });

        _items.Add(new Item { text = t, rt = rt });
    }

    void Update()
    {
        // التنظيف بقى على DOTween (OnComplete) — بس بنشيل الميت من القايمة
        for (int i = _items.Count - 1; i >= 0; i--)
            if (_items[i].text == null) _items.RemoveAt(i);
    }
}

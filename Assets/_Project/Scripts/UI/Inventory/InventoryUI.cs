// InventoryUI.cs — واجهة الحقيبة. المنطق (InventoryCore) كان كامل ومفيش واجهة بتقراه.
// قواعد من المواصفة: ٢٠ خانة (٥ تجهيز + ١٥ حقيبة) · تحديث الصفوف الموجودة مش إعادة بناء ·
// بتقفل عند الموت · وبتتأكد من InputSystemUIInputModule (وإلا كل زر ميت في سكوت).
using System.Collections.Generic;
using Awlamy.BattleRoyale.Inventory;
using Awlamy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    // القرار: ٢٠ = ٥ مجهّز + ١٥ في الشنطة
    public const int EquippedSlots = 5;
    public const int BagSlots = 15;
    public const int Capacity = EquippedSlots + BagSlots;

    [SerializeField] private int _visibleRows = 6;

    private InventoryCore _core;
    private readonly List<InventorySlotView> _rows = new List<InventorySlotView>();
    private readonly List<string> _knownItems = new List<string>();
    private GameObject _root;
    private bool _built;

    public bool IsOpen => _root != null && _root.activeSelf;
    public int RowCount => _rows.Count;

    private void OnEnable()  => EventBus.OnPlayerDied += HandleDeath;
    private void OnDisable() => EventBus.OnPlayerDied -= HandleDeath;

    private void HandleDeath()
    {
        if (IsOpen) Close();
        Debug.Log("GATE_INVENTORY closed=death");
    }

    public void Bind(InventoryCore core, IEnumerable<string> knownItemIds = null)
    {
        if (_core != null) _core.OnChanged -= Refresh;
        _core = core;
        if (_core == null) return;
        _core.OnChanged += Refresh;

        _knownItems.Clear();
        if (knownItemIds != null) _knownItems.AddRange(knownItemIds);

        Debug.Log($"GATE_INVENTORY bound capacity={_core.Capacity} expected={Capacity} known={_knownItems.Count}");
        Refresh();
    }

    public void Open()
    {
        EnsureEventSystem();
        BuildOnce();
        if (_root != null) _root.SetActive(true);
        Refresh();
        Debug.Log("GATE_INVENTORY open=true rows=" + _rows.Count);
    }

    public void Close()
    {
        if (_root != null) _root.SetActive(false);
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
        Debug.Log("GATE_INVENTORY eventsystem=added");
    }

    private void BuildOnce()
    {
        if (_built) return;
        _built = true;

        var canvasGo = new GameObject("InventoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(844f, 390f);
        scaler.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

        _root = new GameObject("Panel", typeof(Image));
        _root.transform.SetParent(canvasGo.transform, false);
        _root.GetComponent<Image>().color = DS.Color.Surface;
        var prt = _root.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.05f, 0.1f);
        prt.anchorMax = new Vector2(0.95f, 0.9f);
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;

        var title = new GameObject("Title", typeof(TextMeshProUGUI));
        title.transform.SetParent(_root.transform, false);
        var tt = title.GetComponent<TextMeshProUGUI>();
        tt.text = $"الحقيبة — {Capacity} خانة ({EquippedSlots} مجهّز + {BagSlots} شنطة)";
        tt.color = DS.Color.Text;
        tt.fontSize = DS.Type.H3;
        var trt = title.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.9f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(DS.Space.LG, 0f);
        trt.offsetMax = new Vector2(-DS.Space.LG, 0f);

        // الصفوف: بتتبني مرة واحدة بعدد الخانات — وبعدها بتتحدّث في مكانها
        for (int i = 0; i < Capacity; i++)
        {
            var go = new GameObject("Row" + i, typeof(RectTransform));
            var view = go.AddComponent<InventorySlotView>();
            view.Build(_root.transform, i < EquippedSlots ? DS.Color.SurfaceAlt : DS.Color.Bg, DS.Color.Text, DS.Color.Primary);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(DS.Space.XXL + i * (DS.Space.MD * 3f)));
            rt.sizeDelta = new Vector2(-DS.Space.LG * 2f, DS.Space.MD * 3f);
            if (i >= _visibleRows) go.SetActive(false);   // ٦ مرئية + الباقي عند التمرير
            _rows.Add(view);
        }
        Debug.Log("GATE_INVENTORY built rows=" + _rows.Count + " visible=" + Mathf.Min(_visibleRows, _rows.Count));
    }

    private void Refresh()
    {
        if (_core == null) return;
        for (int i = 0; i < _rows.Count; i++)
        {
            string id = i < _knownItems.Count ? _knownItems[i] : null;
            int amount = string.IsNullOrEmpty(id) ? 0 : _core.CountOf(id);
            _rows[i].Set(id, amount);
        }
        Debug.Log("GATE_INVENTORY refresh rows=" + _rows.Count + " capacity=" + _core.Capacity);
    }
}

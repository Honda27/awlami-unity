// InventorySlotView.cs — صف واحد في الحقيبة: اسم + عدد + زر استخدام/تجهيز.
// الصف بيتحدّث في مكانه — مش بيتعمل من جديد كل تغيير.
using System;
using Awlamy.BattleRoyale.Inventory;
using Awlamy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlotView : MonoBehaviour
{
    private TextMeshProUGUI _label;
    private TextMeshProUGUI _count;
    private Button _action;
    private string _itemId;

    public string ItemId => _itemId;
    public event Action<string> OnAction;

    public void Build(Transform parent, Color bg, Color textColor, Color accent)
    {
        transform.SetParent(parent, false);
        var rt = GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(0f, DS.Space.MD * 3f);

        var img = gameObject.AddComponent<Image>();
        img.color = bg;

        _label = MakeText("Name", textColor, DS.Type.BodyLg, TextAlignmentOptions.MidlineLeft);
        _label.rectTransform.anchorMin = new Vector2(0f, 0f);
        _label.rectTransform.anchorMax = new Vector2(0.65f, 1f);
        _label.rectTransform.offsetMin = new Vector2(DS.Space.MD, 0f);
        _label.rectTransform.offsetMax = Vector2.zero;

        _count = MakeText("Count", textColor, DS.Type.Body, TextAlignmentOptions.Center);
        _count.rectTransform.anchorMin = new Vector2(0.65f, 0f);
        _count.rectTransform.anchorMax = new Vector2(0.8f, 1f);
        _count.rectTransform.offsetMin = Vector2.zero;
        _count.rectTransform.offsetMax = Vector2.zero;

        var btnGo = new GameObject("Action", typeof(Image), typeof(Button));
        btnGo.transform.SetParent(transform, false);
        btnGo.GetComponent<Image>().color = accent;
        var brt = btnGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.82f, 0.15f);
        brt.anchorMax = new Vector2(0.98f, 0.85f);
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        _action = btnGo.GetComponent<Button>();
        _action.onClick.AddListener(() => { Debug.Log("[InventoryUI] action on " + _itemId); OnAction?.Invoke(_itemId); });

        var btnLabel = MakeText("L", DS.Color.Bg, DS.Type.Small, TextAlignmentOptions.Center, btnGo.transform);
        btnLabel.text = "استخدم";
        btnLabel.rectTransform.anchorMin = Vector2.zero;
        btnLabel.rectTransform.anchorMax = Vector2.one;
        btnLabel.rectTransform.offsetMin = Vector2.zero;
        btnLabel.rectTransform.offsetMax = Vector2.zero;
    }

    public void Set(string itemId, int amount)
    {
        _itemId = itemId;
        if (_label != null) _label.text = string.IsNullOrEmpty(itemId) ? "—" : itemId;
        if (_count != null) _count.text = amount > 0 ? "×" + amount : "";
        if (_action != null) _action.interactable = amount > 0;
    }

    private TextMeshProUGUI MakeText(string name, Color c, int size, TextAlignmentOptions align, Transform parent = null)
    {
        var go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent != null ? parent : transform, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.color = c;
        t.fontSize = size;
        t.alignment = align;
        return t;
    }
}

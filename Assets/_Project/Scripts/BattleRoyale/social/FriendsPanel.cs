// FriendsPanel.cs — شاشة الأصدقاء: قايمة + إضافة + دعوة + قبول/حجب/حذف.
// ملف جديد. بيتحط على GameObject فاضي جوه مشهد اللوبي.
// بيبني الواجهة بكوده، ومابيعتمدش على أي بريفاب.
//
// سطور التحقق: FRIENDS_UI open=1 rows=… · FRIENDS_UI action=… id=…

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Social
{
    public sealed class FriendsPanel : MonoBehaviour
    {
        [SerializeField] Vector2 _size = new Vector2(520f, 300f);

        RectTransform _root;
        RectTransform _list;
        TMP_InputField _input;
        TextMeshProUGUI _summary;
        bool _open;

        void Awake()
        {
            Build();
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (FriendsService.Instance != null)
                FriendsService.Instance.OnChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (FriendsService.Instance != null)
                FriendsService.Instance.OnChanged -= Refresh;
        }

        void Build()
        {
            var canvasGo = new GameObject("FriendsCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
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
            _root.sizeDelta = _size;
            panel.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 0.96f);

            _summary = Label(panel.transform, "Summary", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -34f), new Vector2(-12f, -6f), 18f, TextAlignmentOptions.MidlineLeft);

            _input = MakeInput(panel.transform);

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(panel.transform, false);
            _list = listGo.GetComponent<RectTransform>();
            _list.anchorMin = new Vector2(0f, 0f);
            _list.anchorMax = new Vector2(1f, 1f);
            _list.offsetMin = new Vector2(12f, 12f);
            _list.offsetMax = new Vector2(-12f, -76f);
        }

        TMP_InputField MakeInput(Transform parent)
        {
            var go = new GameObject("AddInput", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(12f, -70f);
            rt.offsetMax = new Vector2(-120f, -38f);
            go.GetComponent<Image>().color = new Color(0.16f, 0.17f, 0.21f, 1f);

            var field = go.AddComponent<TMP_InputField>();
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 0f);
            trt.offsetMax = new Vector2(-8f, 0f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.fontSize = 16f;
            text.color = Color.white;
            field.textComponent = text;
            field.placeholder = text;

            var btnGo = new GameObject("AddButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);
            var brt = btnGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(-104f, -70f);
            brt.offsetMax = new Vector2(-12f, -38f);
            btnGo.GetComponent<Image>().color = new Color(0.24f, 0.52f, 0.86f, 1f);
            btnGo.GetComponent<Button>().onClick.AddListener(OnAddClicked);

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(btnGo.transform, false);
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var lt = label.AddComponent<TextMeshProUGUI>();
            lt.text = "إضافة";
            lt.fontSize = 16f;
            lt.alignment = TextAlignmentOptions.Center;
            lt.color = Color.white;

            return field;
        }

        TextMeshProUGUI Label(Transform parent, string name, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = align;
            t.color = Color.white;
            return t;
        }

        void OnAddClicked()
        {
            if (FriendsService.Instance == null || _input == null) return;
            var id = _input.text != null ? _input.text.Trim() : "";
            if (id.Length == 0) return;
            bool ok = FriendsService.Instance.Add(id);
            Debug.Log($"FRIENDS_UI action=add id={id} ok={(ok ? 1 : 0)}");
            _input.text = "";
        }

        public void Open()
        {
            _open = true;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            _open = false;
            gameObject.SetActive(false);
        }

        void Refresh()
        {
            var svc = FriendsService.Instance;
            if (svc == null || _list == null) return;

            foreach (Transform child in _list) Destroy(child.gameObject);

            if (_summary != null) _summary.text = svc.Summary();

            var friends = svc.All();
            int row = 0;
            foreach (var f in friends)
            {
                BuildRow(f.id, f.name, f.state, row);
                row++;
            }

            var invites = svc.PendingInvitesFor(svc.LocalPlayerId());
            foreach (var inv in invites)
            {
                BuildInviteRow(inv.id, inv.from, row);
                row++;
            }

            Debug.Log($"FRIENDS_UI open={(_open ? 1 : 0)} rows={row}");
        }

        void BuildRow(string id, string name, string state, int index)
        {
            float h = 28f;
            var rowGo = new GameObject("Row", typeof(RectTransform));
            rowGo.transform.SetParent(_list, false);
            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -(index + 1) * (h + 4f));
            rt.offsetMax = new Vector2(0f, -index * (h + 4f) - 4f);

            var t = rowGo.AddComponent<TextMeshProUGUI>();
            t.fontSize = 16f;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.text = $"{name}   ·   {StateLabel(state)}";

            float x = -8f;
            if (state == FriendsService.ST_IN || state == FriendsService.ST_OUT)
                x = Button(rowGo.transform, "قبول", x, () => Act("accept", id, FriendsService.Instance.Accept(id)));
            if (state == FriendsService.ST_BLOCKED)
                x = Button(rowGo.transform, "رفع الحجب", x, () => Act("unblock", id, FriendsService.Instance.Unblock(id)));
            else
                x = Button(rowGo.transform, "حجب", x, () => Act("block", id, FriendsService.Instance.Block(id)));
            if (state == FriendsService.ST_FRIEND)
                x = Button(rowGo.transform, "دعوة", x, () => Act("invite", id, !string.IsNullOrEmpty(FriendsService.Instance.SendInvite(FriendsService.Instance.LocalPlayerId(), id, "party_local"))));
            Button(rowGo.transform, "حذف", x, () => Act("delete", id, FriendsService.Instance.Remove(id)));
        }

        void BuildInviteRow(string inviteId, string from, int index)
        {
            float h = 28f;
            var rowGo = new GameObject("Invite", typeof(RectTransform));
            rowGo.transform.SetParent(_list, false);
            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -(index + 1) * (h + 4f));
            rt.offsetMax = new Vector2(0f, -index * (h + 4f) - 4f);

            var t = rowGo.AddComponent<TextMeshProUGUI>();
            t.fontSize = 16f;
            t.color = new Color(1f, 0.72f, 0.28f, 1f);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.text = $"دعوة من {from}";

            float x = Button(rowGo.transform, "انضمام", -8f, () => Act("invite_accept", inviteId, FriendsService.Instance.AcceptInvite(inviteId)));
            Button(rowGo.transform, "رفض", x, () => Act("invite_decline", inviteId, FriendsService.Instance.DeclineInvite(inviteId)));
        }

        float Button(Transform parent, string text, float x, System.Action onClick)
        {
            var go = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(74f, 24f);
            rt.anchoredPosition = new Vector2(x, 0f);
            go.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.30f, 1f);
            go.GetComponent<Button>().onClick.AddListener(() => onClick());

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var lt = label.AddComponent<TextMeshProUGUI>();
            lt.text = text;
            lt.fontSize = 14f;
            lt.alignment = TextAlignmentOptions.Center;
            lt.color = Color.white;

            return x - 78f;
        }

        void Act(string action, string id, bool ok)
        {
            Debug.Log($"FRIENDS_UI action={action} id={id} ok={(ok ? 1 : 0)}");
        }

        static string StateLabel(string state)
        {
            switch (state)
            {
                case FriendsService.ST_FRIEND: return "صديق";
                case FriendsService.ST_OUT: return "طلب مرسل";
                case FriendsService.ST_IN: return "طلب جاي";
                case FriendsService.ST_BLOCKED: return "محجوب";
                default: return state;
            }
        }
    }
}

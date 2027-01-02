// PATH: Assets/_Project/Scripts/UI/StoreScreen.cs
// ٢ يناير: شاشة المتجر. IapService.Purchase كان صفر مستدعي — يعني مفيش زر شراء في اللعبة.
// الشاشة بتتبني بالكود (زي AwlamyCombatHud) وبتحط IapService.CoinsPerDollar جنب كل سعر.
//
// سطور القياس: STORE_OPEN · STORE_BUY · STORE_RESULT · STORE_CLOSE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Awlamy.Economy;

namespace Awlamy.UI
{
    public sealed class StoreScreen : MonoBehaviour
    {
        static StoreScreen _instance;

        Canvas _canvas;
        RectTransform _list;
        Text _balance;
        bool _busy;

        /// <summary>بيفتح الشاشة. بيناديها أي زر — من غير ما تحتاج مرجع مسبق.</summary>
        public static void Show()
        {
            if (_instance == null)
            {
                var go = new GameObject("StoreScreen");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<StoreScreen>();
            }
            _instance.Open();
        }

        public static void Hide()
        {
            if (_instance != null) _instance.Close();
        }

        void Awake()
        {
            Build();
            Close();
        }

        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var bg = NewRect("BG", canvasGo.transform);
            Stretch(bg);
            bg.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.86f);

            var title = NewText("Title", bg, "المتجر", 48, TextAnchor.MiddleCenter);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0, 1); trt.anchorMax = new Vector2(1, 1);
            trt.sizeDelta = new Vector2(0, 90); trt.anchoredPosition = new Vector2(0, -60);

            _balance = NewText("Balance", bg, "…", 32, TextAnchor.MiddleLeft);
            var brt = _balance.rectTransform;
            brt.anchorMin = new Vector2(0, 1); brt.anchorMax = new Vector2(0, 1);
            brt.sizeDelta = new Vector2(600, 60); brt.anchoredPosition = new Vector2(340, -160);

            var close = NewButton("Close", bg, "إغلاق", () => { Debug.Log("STORE_CLOSE"); Close(); });
            var crt = close.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1, 1); crt.anchorMax = new Vector2(1, 1);
            crt.sizeDelta = new Vector2(180, 70); crt.anchoredPosition = new Vector2(-120, -60);

            _list = NewRect("List", bg);
            _list.anchorMin = new Vector2(0.5f, 0.5f);
            _list.anchorMax = new Vector2(0.5f, 0.5f);
            _list.sizeDelta = new Vector2(900, 700);
            _list.anchoredPosition = new Vector2(0, -40);
            var vlg = _list.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;
        }

        void Open()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(true);
            Refresh();
            Debug.Log("STORE_OPEN products=" + IapService.Products.Count);
        }

        void Close()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void Refresh()
        {
            if (_balance != null)
                _balance.text = ServerWallet.Known ? ("رصيدك: " + ServerWallet.Balance) : "رصيدك: …";
            ServerWallet.Refresh();

            if (_list == null) return;
            for (int i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);

            for (int i = 0; i < IapService.Products.Count; i++)
            {
                var p = IapService.Products[i];
                float per = IapService.CoinsPerDollar(p);
                string label = p.Title + "   ·   $" + p.UsdPrice.ToString("0.00") + "   ·   " + per.ToString("0") + " عملة/دولار";
                string id = p.Id;
                var b = NewButton("Buy_" + id, _list, label, () => Buy(id));
                var rt = b.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(880, 96);
            }
        }

        void Buy(string productId)
        {
            if (_busy) return;
            _busy = true;
            Debug.Log("STORE_BUY product=" + productId);
            IapService.Purchase(productId, (ok, err) =>
            {
                _busy = false;
                Debug.Log($"STORE_RESULT product={productId} ok={(ok ? 1 : 0)} err={err ?? "-"}");
                Refresh();
            });
        }

        // ── مساعدات بناء ──────────────────────────────────────────
        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static Text NewText(string name, Transform parent, string s, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (t.font == null) t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = size; t.alignment = anchor; t.text = s; t.color = Color.white;
            return t;
        }

        static GameObject NewButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.16f, 0.20f, 0.28f, 0.95f);
            go.GetComponent<Button>().onClick.AddListener(onClick);
            var txt = NewText("Label", go.transform, label, 30, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            return go;
        }
    }
}

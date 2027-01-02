// InventoryUI.cs — شاشة المخزن الكاملة: كانفس + شبكة خانات + عدّاد + زر فتح/قفل.
// بتبني نفسها بالكود (صفر أصول) وبتشتغل في اللوبي وفي الماتش.
//
// سطور التحقق: INVUI_READY · INVUI_TOGGLE open=… · INVUI_RENDER slots=…

using System.Collections.Generic;
using Reshyl.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.Loot
{
    public sealed class InventoryUI : MonoBehaviour
    {
        public static InventoryUI Instance { get; private set; }
        static bool _destroying;

        Canvas _canvas;
        RectTransform _grid;
        Text _title;
        bool _open;
        int _lastCount = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        // مخزن اللوت للماتش بس.
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            bool arena = SceneGate.IsArena(scene.name);
            Debug.Log("UI_GATE lootinv scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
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
            var go = new GameObject("InventoryUI");
            Instance = go.AddComponent<InventoryUI>();
            DontDestroyOnLoad(go);
        }

        // الكائن ممكن يموت مع المشهد — لازم Instance يتصفّر معاه.
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Awake()
        {
            try { Build(); }
            catch (System.Exception e) { Debug.Log("INVUI_FAIL build :: " + e.GetType().Name + " " + e.Message); }
        }

        void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج
            gameObject.AddComponent<GraphicRaycaster>();

            // زر الفتح
            var btnGo = new GameObject("OpenBtn", typeof(Image), typeof(Button));
            btnGo.transform.SetParent(transform, false);
            var brt = btnGo.GetComponent<RectTransform>();
            brt.anchorMin = brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(-30f, -30f);
            brt.sizeDelta = new Vector2(230f, 90f);
            btnGo.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.16f, 0.9f);
            btnGo.GetComponent<Button>().onClick.AddListener(Toggle);
            var btxt = new GameObject("T", typeof(Text));
            btxt.transform.SetParent(btnGo.transform, false);
            var bt = btxt.GetComponent<Text>();
            bt.text = Rtl("المخزن");
            bt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bt.fontSize = 34;
            bt.alignment = TextAnchor.MiddleCenter;
            bt.color = Color.white;
            var trt = bt.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;

            // اللوحة
            var panel = new GameObject("Panel", typeof(Image));
            panel.transform.SetParent(transform, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.06f, 0.10f);
            prt.anchorMax = new Vector2(0.94f, 0.90f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.08f, 0.96f);

            var titleGo = new GameObject("Title", typeof(Text));
            titleGo.transform.SetParent(panel.transform, false);
            _title = titleGo.GetComponent<Text>();
            _title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _title.fontSize = 42;
            _title.alignment = TextAnchor.MiddleCenter;
            _title.color = Color.white;
            var trt2 = _title.rectTransform;
            trt2.anchorMin = new Vector2(0f, 1f); trt2.anchorMax = new Vector2(1f, 1f);
            trt2.pivot = new Vector2(0.5f, 1f);
            trt2.anchoredPosition = new Vector2(0f, -10f);
            trt2.sizeDelta = new Vector2(0f, 70f);

            var gridGo = new GameObject("Grid", typeof(RectTransform));
            gridGo.transform.SetParent(panel.transform, false);
            _grid = gridGo.GetComponent<RectTransform>();
            _grid.anchorMin = new Vector2(0f, 0f);
            _grid.anchorMax = new Vector2(1f, 1f);
            _grid.offsetMin = new Vector2(24f, 24f);
            _grid.offsetMax = new Vector2(-24f, -90f);

            panel.SetActive(false);
            _open = false;
            Debug.Log("INVUI_READY canvas=overlay sorting=100");
        }

        public void Toggle()
        {
            _open = !_open;
            var panel = transform.Find("Panel");
            if (panel != null) panel.gameObject.SetActive(_open);
            Debug.Log($"INVUI_TOGGLE open={_open}");
            if (_open) Render();
        }

        void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.I)) Toggle();
#endif
            if (_open && PlayerInventory.Local != null && FilledCount() != _lastCount) Render();
        }

        int FilledCount()
        {
            var inv = PlayerInventory.Local;
            if (inv == null || inv.Core == null) return 0;
            int n = 0;
            foreach (var sl in inv.Core.Slots) if (!string.IsNullOrEmpty(sl.ItemId) && sl.Amount > 0) n++;
            return n;
        }

        void Render()
        {
            var inv = PlayerInventory.Local;
            var slots = new List<Awlamy.BattleRoyale.Inventory.InventoryCore.Slot>();
            if (inv != null && inv.Core != null)
            {
                foreach (var sl in inv.Core.Slots)
                    if (!string.IsNullOrEmpty(sl.ItemId) && sl.Amount > 0) slots.Add(sl);
            }
            _lastCount = slots.Count;
            if (_title != null) _title.text = Rtl($"المخزن — {slots.Count} نوع");

            for (int i = _grid.childCount - 1; i >= 0; i--) Destroy(_grid.GetChild(i).gameObject);

            int perRow = 3;
            float w = 216f, h = 90f, gap = 10f;
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i];
                var it = Resources.Load<Reshyl.Inventory.Item>("Items/" + sl.ItemId);
                if (it == null) continue;
                var cell = new GameObject("Slot", typeof(Image));
                cell.transform.SetParent(_grid, false);
                var rt = cell.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2((i % perRow) * (w + gap), -(i / perRow) * (h + gap));
                rt.sizeDelta = new Vector2(w, h);
                cell.GetComponent<Image>().color = new Color(it.color.r, it.color.g, it.color.b, 0.35f);

                var lab = new GameObject("L", typeof(Text));
                lab.transform.SetParent(cell.transform, false);
                var t = lab.GetComponent<Text>();
                t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                t.fontSize = 28;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = Color.white;
                t.text = $"{Rtl(it.displayName)}\n×{sl.Amount}";
                var lrt = t.rectTransform;
                lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            }
            Debug.Log($"INVUI_RENDER slots={slots.Count}");
        }

        // ── العربي: الـText القديم لا بيوصّل الحروف ولا بيرتبها من اليمين ──
        static string Rtl(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            bool arabic = false;
            foreach (var c in text) if (FormCount(c) > 0) { arabic = true; break; }
            if (!arabic) return text;

            var chars = Shape(text).ToCharArray();
            System.Array.Reverse(chars);
            // الأرقام والإنجليزي يفضلوا من الشمال لليمين
            for (int i = 0; i < chars.Length; i++)
            {
                if (!IsLtr(chars[i])) continue;
                int j = i;
                while (j + 1 < chars.Length && IsLtr(chars[j + 1])) j++;
                System.Array.Reverse(chars, i, j - i + 1);
                i = j;
            }
            return new string(chars);
        }

        static bool IsLtr(char c) => c < 128 && char.IsLetterOrDigit(c);

        // عدد أشكال كل حرف من U+0621 لحد U+064A (صفر = مش حرف عربي)
        private static readonly int[] Forms =
        {
            1,2,2,2,2,4,2,4,2,4,4,4,4,4,2,2,2,2,4,4,4,4,4,4,4,4,
            0,0,0,0,0,0,
            4,4,4,4,4,4,4,2,2,4
        };

        private static int FormCount(char c) => c >= 0x0621 && c <= 0x064A ? Forms[c - 0x0621] : 0;

        private static string Shape(string s)
        {
            var result = new System.Text.StringBuilder();
            bool joinPrevious = false;   // الحرف اللي فات بيتوصل باللي بعده؟
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                int count = FormCount(c);
                if (count == 0) { result.Append(c); joinPrevious = false; continue; }

                // لام + ألف = حرف واحد
                if (c == 0x0644 && i + 1 < s.Length)
                {
                    int lig = s[i + 1] == 0x0622 ? 0xFEF5 : s[i + 1] == 0x0623 ? 0xFEF7
                            : s[i + 1] == 0x0625 ? 0xFEF9 : s[i + 1] == 0x0627 ? 0xFEFB : 0;
                    if (lig != 0)
                    {
                        result.Append((char)(lig + (joinPrevious ? 1 : 0)));
                        joinPrevious = false;
                        i++;
                        continue;
                    }
                }

                int code = 0xFE80;
                for (int k = 0x0621; k < c; k++) code += Forms[k - 0x0621];

                bool prev = joinPrevious && count > 1;
                bool next = count == 4 && i + 1 < s.Length && FormCount(s[i + 1]) > 1;
                int form = prev ? (next ? 3 : 1) : (next ? 2 : 0);
                result.Append((char)(code + form));
                joinPrevious = next;
            }
            return result.ToString();
        }
    }
}

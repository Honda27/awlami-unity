// AwlamyCombatHud.cs — واجهة الدرع (٣ مربعات) وزر البينج.
// المربعات مربوطة بـArmorSystem.OnArmorChanged، والزر بينادي PingSystem.Ping.
//
// سطور التحقق: COMBATHUD_OK squares=3 · ARMOR_UI plates=… · PING_BTN kind=…

using Awlamy.BattleRoyale.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.UI
{
    public sealed class AwlamyCombatHud : MonoBehaviour
    {
        public static AwlamyCombatHud Instance { get; private set; }
        static bool _destroying;

        Image[] _squares;
        PingSystem _ping;
        ArmorSystem _armor;
        bool _bound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        // واجهة الماتش بس. اللوبي مش بيستدعيها: العنصر مش بيتعمل أصلًا بره مشهد Arena.
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            bool arena = SceneGate.IsArena(scene.name);
            Debug.Log("UI_GATE hud scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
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
            var go = new GameObject("AwlamyCombatHud");
            Instance = go.AddComponent<AwlamyCombatHud>();
            DontDestroyOnLoad(go);
        }

        // الكائن ممكن يموت مع المشهد — لازم Instance يتصفّر معاه.
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Awake() { Build(); }

        void Build()
        {
            var canvasGo = new GameObject("CombatCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 94;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

            // ٣ مربعات درع تحت الشاشة
            _squares = new Image[ArmorSystem.MaxPlates];
            for (int i = 0; i < _squares.Length; i++)
            {
                var sq = new GameObject("Plate" + i, typeof(RectTransform), typeof(Image));
                sq.transform.SetParent(canvasGo.transform, false);
                var rt = (RectTransform)sq.transform;
                rt.anchorMin = new Vector2(0.5f, 0.06f);
                rt.anchorMax = new Vector2(0.5f, 0.06f);
                rt.sizeDelta = new Vector2(64f, 64f);
                rt.anchoredPosition = new Vector2((i - 1) * 78f, 0f);

                _squares[i] = sq.GetComponent<Image>();
                _squares[i].color = new Color(0.35f, 0.35f, 0.35f, 0.85f);
            }

            // زر البينج
            var btnGo = new GameObject("PingButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(canvasGo.transform, false);
            var brt = (RectTransform)btnGo.transform;
            brt.anchorMin = new Vector2(0.86f, 0.62f);
            brt.anchorMax = new Vector2(0.86f, 0.62f);
            brt.sizeDelta = new Vector2(88f, 88f);
            btnGo.GetComponent<Image>().color = new Color(0.15f, 0.45f, 0.95f, 0.9f);
            var btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(OnPingPressed);
            AddCaption(btnGo.transform, "PING");

            // شراء بلاطة درع بالعملات — الصرف على السيرفر
            var buyGo = new GameObject("BuyPlateButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buyGo.transform.SetParent(canvasGo.transform, false);
            var brt2 = (RectTransform)buyGo.transform;
            brt2.anchorMin = new Vector2(0.86f, 0.36f);
            brt2.anchorMax = new Vector2(0.86f, 0.36f);
            brt2.sizeDelta = new Vector2(88f, 88f);
            buyGo.GetComponent<Image>().color = new Color(0.85f, 0.75f, 0.15f, 0.9f);
            buyGo.GetComponent<Button>().onClick.AddListener(OnBuyPlatePressed);
            AddCaption(buyGo.transform, "+ARMOR");

            Debug.Log("COMBATHUD_OK squares=" + _squares.Length + " ping=1");
        }

        static void AddCaption(Transform parent, string text)
        {
            var go = new GameObject("Caption", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TMPro.TextMeshProUGUI>();
            t.text = text;
            t.fontSize = 18;
            t.color = Color.white;
            t.alignment = TMPro.TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
        }

        void OnPingPressed()
        {
            if (_ping == null) { Debug.Log("PING_BTN noping"); return; }

            var cam = Camera.main;
            Vector3 point = cam != null ? cam.transform.position + cam.transform.forward * 25f : _ping.transform.position;
            _ping.Ping(point, PingSystem.PingKind.Enemy);
            Debug.Log("PING_BTN kind=Enemy pos=" + point.x.ToString("F1") + "," + point.z.ToString("F1"));
        }

        // شراء بلاطة: السيرفر بيخصم السعر من القايمة، وبعد الموافقة بس بتتضاف
        void OnBuyPlatePressed()
        {
            Debug.Log("BUY_PLATE pressed");
            Awlamy.Economy.ServerWallet.Spend("plate", 1, (ok, balance, err) =>
            {
                if (!ok) { Debug.Log("BUY_PLATE_DENIED err=" + err + " balance=" + balance); return; }
                Debug.Log("BUY_PLATE_OK balance=" + balance);
                if (_armor != null) _armor.CmdAddPlate();
            });
        }

        void Update()
        {
            if (_bound) return;

            if (_armor == null)
            {
                foreach (var a in FindObjectsOfType<ArmorSystem>())
                {
                    if (a != null && a.isLocalPlayer) { _armor = a; break; }
                }
                if (_armor != null)
                {
                    _armor.OnArmorUpdated += OnArmor;
                    OnArmor(_armor.Armor, _armor.MaxArmor);
                    Debug.Log("ARMOR_UI bound netId=" + _armor.netId);
                }
            }

            if (_ping == null)
            {
                foreach (var p in FindObjectsOfType<PingSystem>())
                {
                    if (p != null && p.isLocalPlayer) { _ping = p; break; }
                }
            }

            if (_armor != null && _ping != null)
            {
                _bound = true;
                // الرصيد من السيرفر أول ما اللاعب يتربط
                Awlamy.Economy.ServerWallet.Refresh();
                Debug.Log("WALLET_REFRESH_ON_BIND");
            }
        }

        void OnArmor(int current, int max)
        {
            int plates = Mathf.Clamp(Mathf.CeilToInt(current / 34f), 0, ArmorSystem.MaxPlates);
            for (int i = 0; i < _squares.Length; i++)
            {
                if (_squares[i] == null) continue;
                bool on = i < plates;
                _squares[i].color = on ? new Color(0.25f, 0.85f, 0.45f, 0.95f)
                                       : new Color(0.35f, 0.35f, 0.35f, 0.85f);
            }
            Debug.Log("ARMOR_UI plates=" + plates + " cur=" + current + " max=" + max);
        }
    }
}

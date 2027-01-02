// AwlamyDownedHud.cs — بينصّب شريط الإنعاش على الشاشة ويربطه باللاعب المحلي.
// المصدر PlayerStateMachine (هو اللي بيدير النزول فعلاً)، والرسم في DownedHud/DownedHudModel.
//
// سطور التحقق: DOWNEDHUD_OK canvas=1 bar=1 · DOWNEDHUD_BIND player=… · DOWNEDHUD_FAIL :: …

using Awlamy.BattleRoyale.Downed;
using Awlamy.BattleRoyale.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.UI
{
    public sealed class AwlamyDownedHud : MonoBehaviour
    {
    public static AwlamyDownedHud Instance { get; private set; }
    static bool _destroying;

        DownedHud _hud;
        GameObject _root;
        Image _bar;
        TMP_Text _countdown;
        TMP_Text _prompt;
        GameObject _reviveBtn;
        bool _bound;
        PlayerStateMachine _player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        // شاشة السقوط للماتش بس.
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            bool arena = SceneGate.IsArena(scene.name);
            Debug.Log("UI_GATE downed scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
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
            var go = new GameObject("AwlamyDownedHud");
            Instance = go.AddComponent<AwlamyDownedHud>();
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
            catch (System.Exception e) { Debug.Log("DOWNEDHUD_FAIL :: " + e.GetType().Name + " " + e.Message); }
        }

        void Build()
        {
            var canvasGo = new GameObject("DownedCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

            _root = new GameObject("DownedRoot", typeof(RectTransform));
            _root.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)_root.transform;
            rt.anchorMin = new Vector2(0.12f, 0.14f);
            rt.anchorMax = new Vector2(0.88f, 0.19f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgGo = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_root.transform, false);
            Stretch((RectTransform)bgGo.transform);
            bgGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(_root.transform, false);
            var fillRt = (RectTransform)fillGo.transform;
            Stretch(fillRt);
            _bar = fillGo.GetComponent<Image>();
            _bar.color = new Color(0.95f, 0.35f, 0.25f, 0.95f);
            _bar.type = Image.Type.Filled;
            _bar.fillMethod = Image.FillMethod.Horizontal;
            _bar.fillOrigin = (int)Image.OriginHorizontal.Left;
            _bar.fillAmount = 0f;

            _countdown = MakeText(_root.transform, "Countdown", new Vector2(0f, 0f), TextAlignmentOptions.Left);
            _prompt = MakeText(_root.transform, "Prompt", new Vector2(0f, 0f), TextAlignmentOptions.Center);

            // المكوّن على الكانفس مش على _root — لو حطيته على _root اللي بيتقفل،
            // الـUpdate بتاعه بيقف ومش بيرسم تاني أبداً.
            // زرار الإنعاش بالإعلان — بيظهر بس وهو نازل
            _reviveBtn = new GameObject("ReviveAdButton", typeof(RectTransform), typeof(Image), typeof(Button));
            _reviveBtn.transform.SetParent(canvasGo.transform, false);
            var rrt = (RectTransform)_reviveBtn.transform;
            rrt.anchorMin = new Vector2(0.5f, 0.26f);
            rrt.anchorMax = new Vector2(0.5f, 0.26f);
            rrt.sizeDelta = new Vector2(360f, 110f);
            _reviveBtn.GetComponent<Image>().color = new Color(0.95f, 0.55f, 0.15f, 0.95f);
            _reviveBtn.GetComponent<Button>().onClick.AddListener(OnReviveAdPressed);
            _reviveBtn.SetActive(false);

            _hud = canvasGo.AddComponent<DownedHud>();
            _hud.Bind(null, _root, _bar, _countdown, _prompt);
            _root.SetActive(false);

            Debug.Log("DOWNEDHUD_OK canvas=1 bar=1");
        }

        static TMP_Text MakeText(Transform parent, string name, Vector2 anchor, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Stretch(rt);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.alignment = align;
            tmp.fontSize = 44f;
            tmp.color = Color.white;
            tmp.text = string.Empty;
            return tmp;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // زرار الإنعاش: بينادي السيرفر الأول، والسيرفر هو اللي بيوافق
        void OnReviveAdPressed()
        {
            DownedReviveController ctl = null;
            foreach (var c in FindObjectsOfType<DownedReviveController>())
            {
                var ni = c != null ? c.GetComponent<Mirror.NetworkIdentity>() : null;
                if (ni != null && ni.isLocalPlayer) { ctl = c; break; }
            }
            if (ctl == null) { Debug.Log("REVIVE_BTN_NOCTRL"); return; }
            Debug.Log("REVIVE_BTN pressed");
            ctl.RequestAdRevive();
        }

        void Update()
        {
            if (_hud != null && _reviveBtn != null)
            {
                bool downed = _player != null && _player.IsDowned;
                if (_reviveBtn.activeSelf != downed) _reviveBtn.SetActive(downed);
            }

            if (_bound || _hud == null) return;

            PlayerStateMachine local = null;
            foreach (var p in FindObjectsOfType<PlayerStateMachine>())
            {
                if (p == null || !p.isOwned) continue;
                local = p;
                break;
            }
            if (local == null) return;

            _player = local;
            _hud.SetPlayer(local);
            _bound = true;
            Debug.Log("DOWNEDHUD_BIND player=local");
        }
    }
}

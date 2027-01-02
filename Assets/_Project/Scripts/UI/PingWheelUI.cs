// PATH: Assets/_Project/Scripts/UI/PingWheelUI.cs
//
// عجلة البينج — ٧ خيارات، زي المرجع بالحرف.
// مبنية من الكود بالكامل: مفيش prefab ومفيش صورة مطلوبة.
//
// الاستخدام:
//   • مسك زر البينج (لمس أو ماوس) → العجلة تفتح.
//   • اسحب ناحية الخيار → يتحدد.
//   • سيب → يتبعت. سيبت من غير ما تحدد → بينج عادي بيتحوّل حسب اللي قدامك.
//   • على الكمبيوتر: مسك F.
//
// سطور التحقق: WHEEL_OPEN · WHEEL_PICK · WHEEL_SEND · WHEEL_CANCEL

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Awlamy.UI
{
    public sealed class PingWheelUI : MonoBehaviour
    {
        public static PingWheelUI Instance { get; private set; }
        static bool _destroying;

        const int Count = 7;
        const float Radius = 190f;
        const float DeadZone = 55f;   // تحت كده = مفيش اختيار

        static readonly PingSystem.PingKind[] Kinds =
        {
            PingSystem.PingKind.Enemy,
            PingSystem.PingKind.Loot,
            PingSystem.PingKind.Attacking,
            PingSystem.PingKind.Going,
            PingSystem.PingKind.Defending,
            PingSystem.PingKind.Watching,
            PingSystem.PingKind.SomeoneHere
        };

        Image[] _buttons;
        RectTransform _root;
        PingSystem _ping;
        Vector3 _worldPoint;
        int _picked = -1;
        bool _open;
        Camera _cachedCam;   // 2027-01-02: الكاميرا الرئيسية كانت بتتبحث كل فريم
        static readonly Color AlertColor = new Color(1f, 0.24f, 0.24f);

        public bool IsOpen => _open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        // عجلة البينج للماتش بس.
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            bool arena = SceneGate.IsArena(scene.name);
            Debug.Log("UI_GATE pingwheel scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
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
            var go = new GameObject("PingWheelUI");
            Instance = go.AddComponent<PingWheelUI>();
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
            // من غير InputSystemUIInputModule كل زر بيموت في سكوت
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>();
                DontDestroyOnLoad(es);
            }

            var canvasGo = new GameObject("PingWheelCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 96;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;   // ٢ يناير: قاعدة واحدة لكل Canvas — كانت 1080×1920 بلا match

            _root = canvasGo.GetComponent<RectTransform>();
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;

            // خلفية شفافة بتقفل اللمس وقت الفتح
            var bg = NewImage("Backdrop", _root, new Color(0f, 0f, 0f, 0.35f));
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            _buttons = new Image[Count];

            for (int i = 0; i < Count; i++)
            {
                float ang = Mathf.PI / 2f - (i * Mathf.PI * 2f / Count); // يبدأ من فوق
                var pos = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Radius;

                var b = NewImage($"Ping_{Kinds[i]}", _root, PingSystem.ColorFor(Kinds[i]) * new Color(1f, 1f, 1f, 0.55f));
                b.rectTransform.sizeDelta = new Vector2(150f, 150f);
                b.rectTransform.anchoredPosition = pos;
                _buttons[i] = b;

                var label = NewText(PingSystem.LabelFor(Kinds[i]), b.rectTransform);
                label.fontSize = 26;
                label.color = Color.white;
            }

            SetVisible(false);
            Debug.Log($"WHEEL_BUILT buttons={Count} radius={Radius}");
        }

        // ── الفتح والقفل ────────────────────────────────────────────────
        public void HoldOpen(Vector3 worldPoint)
        {
            _ping = FindLocalPing();
            if (_ping == null) { Debug.Log("WHEEL_OPEN noping"); return; }

            _worldPoint = worldPoint;
            _picked = -1;
            _open = true;
            SetVisible(true);
            Highlight(-1);
            Debug.Log($"WHEEL_OPEN pos={worldPoint.x:F1},{worldPoint.z:F1}");
        }

        /// <summary>اسحب — بيحدد أقرب خيار للاتجاه.</summary>
        public void Drag(Vector2 screenPoint)
        {
            if (!_open) return;

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 d = screenPoint - center;

            if (d.magnitude < DeadZone) { _picked = -1; Highlight(-1); return; }

            float ang = Mathf.Atan2(d.y, d.x);
            // نطابق ترتيب الرسم: من فوق، عكس عقارب الساعة
            float fromTop = Mathf.PI / 2f - ang;
            if (fromTop < 0f) fromTop += Mathf.PI * 2f;
            int idx = Mathf.RoundToInt(fromTop / (Mathf.PI * 2f / Count)) % Count;

            if (idx != _picked)
            {
                _picked = idx;
                Highlight(idx);
                Debug.Log($"WHEEL_PICK kind={Kinds[idx]}");
            }
        }

        public void Release()
        {
            if (!_open) return;
            _open = false;
            SetVisible(false);

            if (_ping == null) { Debug.Log("WHEEL_SEND noping"); return; }

            if (_picked < 0)
            {
                // سيبت من غير اختيار → بينج عادي
                _ping.PingContextual(_worldPoint);
                Debug.Log("WHEEL_SEND kind=contextual");
            }
            else
            {
                _ping.Ping(_worldPoint, Kinds[_picked]);
                Debug.Log($"WHEEL_SEND kind={Kinds[_picked]}");
            }

            _picked = -1;
        }

        public void Cancel()
        {
            if (!_open) return;
            _open = false;
            _picked = -1;
            SetVisible(false);
            Debug.Log("WHEEL_CANCEL");
        }

        // ── إدخال الكيبورد (كمبيوتر) ─────────────────────────────────────
        // المشروع بيستخدم Input System الجديد — Input.GetKey القديمة بترمي استثناء هنا.
        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            if (kb.fKey.wasPressedThisFrame)
            {
                if (_cachedCam == null) _cachedCam = Camera.main;
                var cam = _cachedCam;
                var p = cam != null ? cam.transform.position + cam.transform.forward * 25f : transform.position;
                HoldOpen(p);
            }

            if (_open)
            {
                if (mouse != null && mouse.leftButton.isPressed) Drag(mouse.position.ReadValue());
                else Drag(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + MouseDir(kb) * Radius * 1.2f);
            }

            if (_open && kb.fKey.wasReleasedThisFrame) Release();
        }

        /// <summary>لو مفيش ماوس (تاتش) — الأسهم بتحدد الاتجاه.</summary>
        static Vector2 MouseDir(Keyboard kb)
        {
            Vector2 d = Vector2.zero;
            if (kb.upArrowKey.isPressed) d.y += 1f;
            if (kb.downArrowKey.isPressed) d.y -= 1f;
            if (kb.leftArrowKey.isPressed) d.x -= 1f;
            if (kb.rightArrowKey.isPressed) d.x += 1f;
            return d.normalized;
        }

        // ── مساعدات ─────────────────────────────────────────────────────
        PingSystem FindLocalPing()
        {
            foreach (var p in FindObjectsOfType<PingSystem>())
                if (p != null && p.isLocalPlayer) return p;
            return null;
        }

        void SetVisible(bool v)
        {
            if (_root != null) _root.gameObject.SetActive(v);
        }

        void Highlight(int idx)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_buttons[i] == null) continue;
                bool on = i == idx;
                var c = PingSystem.ColorFor(Kinds[i]);
                c.a = on ? 1f : 0.55f;
                _buttons[i].color = c;
                _buttons[i].rectTransform.localScale = Vector3.one * (on ? 1.15f : 1f);
            }
        }

        static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        static Text NewText(string s, Transform parent)
        {
            var go = new GameObject("Label", typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = s;
            t.alignment = TextAnchor.MiddleCenter;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6f, 6f);
            rt.offsetMax = new Vector2(-6f, -6f);
            return t;
        }
    }
}

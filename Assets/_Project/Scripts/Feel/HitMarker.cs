// HitMarker.cs — علامة الإصابة على الشاشة + رقم الضرر.
// بتسمع ضرر اللاعب المحلي على غيره، وبتومض علامة في نص الشاشة.
// سطور التحقق: HITMARKER_READY · HITMARKER hit=…

using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.Feel
{
    public sealed class HitMarker : MonoBehaviour
    {
        public static HitMarker Instance { get; private set; }
        static bool _destroying;

        [SerializeField] float _flashSeconds = 0.18f;
        [SerializeField] float _size = 34f;

        Image _img;
        float _t = 1f;
        string _myId = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        // علامة الإصابة للماتش بس.
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            bool arena = SceneGate.IsArena(scene.name);
            Debug.Log("UI_GATE hitmarker scene=" + scene.name + " arena=" + (arena ? 1 : 0) + " existing=" + (Instance != null ? 1 : 0));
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
            var go = new GameObject("HitMarker");
            Instance = go.AddComponent<HitMarker>();
            Debug.Log("HITMARKER_READY");
        }

        // الكائن ممكن يموت مع المشهد — لازم Instance يتصفّر معاه.
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Awake()
        {
            var canvasGo = new GameObject("HitMarkerCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var c = canvasGo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = canvasGo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(844f, 390f);
            sc.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

            var xGo = new GameObject("X", typeof(Image));
            xGo.transform.SetParent(canvasGo.transform, false);
            _img = xGo.GetComponent<Image>();
            _img.color = new Color(1f, 1f, 1f, 0f);
            var rt = _img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(_size, _size);
        }

        void OnEnable() => PlayerStateMachine.OnAnyDamage += Handle;
        void OnDisable() => PlayerStateMachine.OnAnyDamage -= Handle;

        void ResolveMe()
        {
            if (!string.IsNullOrEmpty(_myId)) return;
            foreach (var ph in FindObjectsOfType<PlayerStateMachine>())
            {
                if (ph == null || !ph.isLocalPlayer) continue;
                _myId = ph.netId.ToString();
                return;
            }
        }

        void Handle(string victimId, string attackerId, float amount, bool isZone)
        {
            if (isZone) return;
            ResolveMe();
            if (string.IsNullOrEmpty(_myId)) return;
            if (attackerId != _myId) return;          // أنا اللي ضربت
            Flash();
            Debug.Log($"HITMARKER hit=1 amount={amount:F0}");
        }

        public void SetLocalId(string id) => _myId = id ?? "";

        void Flash()
        {
            if (_img == null) return;
            _img.DOKill();
            var col = _img.color; col.a = 1f; _img.color = col;
            _img.rectTransform.localScale = Vector3.one * 1.35f;
            _img.rectTransform.DOScale(1f, _flashSeconds).SetEase(Ease.OutQuad);
            _img.DOFade(0f, _flashSeconds).SetEase(Ease.InQuad);
        }

        // الحركة كلها على DOTween — مفيش Update يدوي
    }
}

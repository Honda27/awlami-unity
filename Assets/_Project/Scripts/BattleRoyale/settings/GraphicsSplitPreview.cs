// GraphicsSplitPreview.cs — معاينة جرافيك مقسومة: نص منخفض ونص عالي، بدل سلايدر أرقام.
// ملف جديد. بيتحط على GameObject فاضي جوه شاشة الإعدادات.
//
// الطريقة: نفس الكاميرا بترسم مرتين — مرة بإعدادات منخفضة ومرة عالية — في RenderTexture.
// النصين بيتعرضوا جنب بعض بخط فاصل، والكاميرا نفسها مابتتحركش.
//
// سطور التحقق: GFX_SPLIT low=… high=… rt=… ms=…

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Settings
{
    public sealed class GraphicsSplitPreview : MonoBehaviour
    {
        [Header("الكاميرا اللي بتتصور — ثابتة")]
        [SerializeField] Camera _sourceCamera;

        [Header("المقاس")]
        [SerializeField] int _rtWidth = 512;
        [SerializeField] int _rtHeight = 288;

        [Header("الإعدادات المنخفضة")]
        [SerializeField] float _lowShadowDistance = 0f;
        [SerializeField] int _lowPixelLights = 0;
        [SerializeField] int _lowAntiAliasing = 0;

        [Header("الإعدادات العالية")]
        [SerializeField] float _highShadowDistance = 60f;
        [SerializeField] int _highPixelLights = 4;
        [SerializeField] int _highAntiAliasing = 4;

        RectTransform _root;
        RawImage _left;
        RawImage _right;
        TextMeshProUGUI _leftLabel;
        TextMeshProUGUI _rightLabel;
        RenderTexture _rtLow;
        RenderTexture _rtHigh;
        bool _open;

        void Awake()
        {
            Build();
            gameObject.SetActive(false);
        }

        void Build()
        {
            var canvasGo = new GameObject("GfxCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            _root = panel.GetComponent<RectTransform>();
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

            _left = MakeHalf("Low", new Vector2(0f, 0f), new Vector2(0.5f, 1f), out _leftLabel);
            _right = MakeHalf("High", new Vector2(0.5f, 0f), new Vector2(1f, 1f), out _rightLabel);

            var divider = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divider.transform.SetParent(panel.transform, false);
            var drt = divider.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0f);
            drt.anchorMax = new Vector2(0.5f, 1f);
            drt.sizeDelta = new Vector2(2f, 0f);
            divider.GetComponent<Image>().color = Color.white;
        }

        RawImage MakeHalf(string label, Vector2 min, Vector2 max, out TextMeshProUGUI text)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(_root, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = new Vector2(8f, 40f);
            rt.offsetMax = new Vector2(-8f, -8f);

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 0f);
            lrt.offsetMin = new Vector2(0f, 6f);
            lrt.offsetMax = new Vector2(0f, 34f);
            text = labelGo.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 20f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;

            return go.GetComponent<RawImage>();
        }

        public void Open()
        {
            gameObject.SetActive(true);
            _open = true;
            Render();
        }

        public void Close()
        {
            _open = false;
            gameObject.SetActive(false);
        }

        void Render()
        {
            if (_sourceCamera == null)
            {
                Debug.LogWarning("GFX_SPLIT no_camera");
                return;
            }

            var t0 = Time.realtimeSinceStartup;
            var prevTarget = _sourceCamera.targetTexture;
            float prevShadow = QualitySettings.shadowDistance;
            int prevLights = QualitySettings.pixelLightCount;
            int prevAA = QualitySettings.antiAliasing;
            var prevActive = RenderTexture.active;

            try
            {
                _rtLow = RenderOnce(_rtLow, _lowShadowDistance, _lowPixelLights, _lowAntiAliasing);
                _rtHigh = RenderOnce(_rtHigh, _highShadowDistance, _highPixelLights, _highAntiAliasing);
                _left.texture = _rtLow;
                _right.texture = _rtHigh;
                _leftLabel.text = $"منخفض · ظل {_lowShadowDistance:0}m · {_lowPixelLights} لمبة · AA {_lowAntiAliasing}";
                _rightLabel.text = $"عالي · ظل {_highShadowDistance:0}m · {_highPixelLights} لمبة · AA {_highAntiAliasing}";
            }
            finally
            {
                _sourceCamera.targetTexture = prevTarget;
                QualitySettings.shadowDistance = prevShadow;
                QualitySettings.pixelLightCount = prevLights;
                QualitySettings.antiAliasing = prevAA;
                RenderTexture.active = prevActive;
            }

            int ms = (int)((Time.realtimeSinceStartup - t0) * 1000f);
            Debug.Log($"GFX_SPLIT low={_rtWidth}x{_rtHeight} high={_rtWidth}x{_rtHeight} rt={(_rtLow != null && _rtHigh != null)} ms={ms}");
        }

        RenderTexture RenderOnce(RenderTexture rt, float shadow, int lights, int aa)
        {
            if (rt == null)
            {
                rt = new RenderTexture(_rtWidth, _rtHeight, 24, RenderTextureFormat.Default);
                rt.Create();
            }
            QualitySettings.shadowDistance = shadow;
            QualitySettings.pixelLightCount = lights;
            QualitySettings.antiAliasing = aa;
            _sourceCamera.targetTexture = rt;
            _sourceCamera.Render();
            return rt;
        }

        void OnDestroy()
        {
            if (_rtLow != null) { _rtLow.Release(); Destroy(_rtLow); }
            if (_rtHigh != null) { _rtHigh.Release(); Destroy(_rtHigh); }
        }
    }
}

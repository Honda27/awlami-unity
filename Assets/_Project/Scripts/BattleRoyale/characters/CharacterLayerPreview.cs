// CharacterLayerPreview.cs — تخصيص الشخصية بطبقات، مش تابات.
// ملف جديد. بيتحط على GameObject فاضي جوه شاشة التخصيص.
//
// الفكرة من الريل: المشاهد بيفهم الشخصية من جوّه لبرّه.
// الطبقات بالترتيب: الجسم ← الهدوم ← اللون ← السكن.
// كل طبقة بتتفتح لوحدها، واللي قبلها بيفضل ظاهر تحتها.
//
// سطور التحقق: CHAR_LAYER layer=… idx=…/4 choice=… applied=1

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Characters
{
    public sealed class CharacterLayerPreview : MonoBehaviour
    {
        [Serializable]
        public sealed class Choice
        {
            public string Name;
            public Material Material;
        }

        [Serializable]
        public sealed class Layer
        {
            public string Name;
            [Tooltip("الريندررز اللي الطبقة بتتحكم فيهم")]
            public Renderer[] Targets;
            public Choice[] Choices;
        }

        [Header("الطبقات بالترتيب: الجسم · الهدوم · اللون · السكن")]
        [SerializeField] Layer[] _layers;

        [Header("كاميرا المعاينة — ثابتة")]
        [SerializeField] Camera _previewCamera;

        public int LayerIndex { get; private set; }
        public int ChoiceIndex { get; private set; }
        public event Action<int, int> OnChanged;   // (layer, choice)

        int[] _picked;
        RectTransform _stepLabel;
        TextMeshProUGUI _stepText;

        void Awake()
        {
            if (_layers == null || _layers.Length == 0)
            {
                Debug.LogWarning("CHAR_LAYER no_layers");
                return;
            }
            _picked = new int[_layers.Length];
            BuildStepCounter();
            Apply();
        }

        void BuildStepCounter()
        {
            var canvasGo = new GameObject("LayerCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var go = new GameObject("Step", typeof(RectTransform));
            go.transform.SetParent(canvasGo.transform, false);
            _stepLabel = go.GetComponent<RectTransform>();
            _stepLabel.anchorMin = new Vector2(0f, 1f);
            _stepLabel.anchorMax = new Vector2(0f, 1f);
            _stepLabel.pivot = new Vector2(0f, 1f);
            _stepLabel.anchoredPosition = new Vector2(16f, -12f);
            _stepLabel.sizeDelta = new Vector2(220f, 32f);

            _stepText = go.AddComponent<TextMeshProUGUI>();
            _stepText.fontSize = 18f;
            _stepText.color = Color.white;
            _stepText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        public void NextLayer() { LayerIndex = Mathf.Min(LayerIndex + 1, _layers.Length - 1); Apply(); }
        public void PrevLayer() { LayerIndex = Mathf.Max(LayerIndex - 1, 0); Apply(); }

        public void NextChoice()
        {
            var layer = _layers[LayerIndex];
            if (layer.Choices == null || layer.Choices.Length == 0) return;
            _picked[LayerIndex] = (_picked[LayerIndex] + 1) % layer.Choices.Length;
            ChoiceIndex = _picked[LayerIndex];
            Apply();
        }

        void Apply()
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                bool visible = i <= LayerIndex;            // الطبقات اللي اتفتحت بس
                if (layer.Targets == null) continue;
                var mat = (layer.Choices != null && layer.Choices.Length > 0)
                    ? layer.Choices[Mathf.Clamp(_picked[i], 0, layer.Choices.Length - 1)].Material
                    : null;

                foreach (var r in layer.Targets)
                {
                    if (r == null) continue;
                    r.enabled = visible;
                    if (visible && mat != null) r.sharedMaterial = mat;
                }
            }

            var current = _layers[LayerIndex];
            string choiceName = (current.Choices != null && current.Choices.Length > 0)
                ? current.Choices[Mathf.Clamp(_picked[LayerIndex], 0, current.Choices.Length - 1)].Name
                : "-";
            if (_stepText != null)
                _stepText.text = $"{LayerIndex + 1}/{_layers.Length}  ·  {current.Name}  ·  {choiceName}";

            Debug.Log($"CHAR_LAYER layer={current.Name} idx={LayerIndex + 1}/{_layers.Length} choice={choiceName} applied=1");
            OnChanged?.Invoke(LayerIndex, _picked[LayerIndex]);
        }

        // الكاميرا مابتتحركش — المعاينة بتلف هي، مش الكاميرا.
        public void Rotate(float degrees)
        {
            if (_previewCamera != null && _previewCamera.transform.parent != null)
                _previewCamera.transform.parent.Rotate(0f, degrees, 0f, Space.World);
        }
    }
}

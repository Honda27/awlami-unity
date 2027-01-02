// TeamRosterRows.cs — قايمة الفرق صفوف ملوّنة بعرض واحد.
// ملف جديد. بيبني الواجهة بكوده، ومابيعتمدش على بريفاب.
//
// الفكرة من ريل ٢٠: كل فريق صف كامل بعرض الشاشة بلونه، وتحته أعضاؤه.
// مش كروت مبعثرة — الصف بيفصل الفرق بصريًا من غير خطوط.
//
// سطور التحقق: ROSTER build=1 squads=… players=…

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.BattleRoyale.Ui
{
    public sealed class TeamRosterRows : MonoBehaviour
    {
        [Serializable]
        public struct Player
        {
            public string Name;
            public bool Alive;
            public bool Downed;
            public bool IsLocal;
        }

        [Serializable]
        public sealed class Squad
        {
            public string Name;
            public Color Tint;
            public List<Player> Players;
        }

        [Header("المقاسات على 844×390")]
        [SerializeField] float _rowHeight = 22f;
        [SerializeField] float _squadHeader = 18f;
        [SerializeField] float _gap = 6f;
        [SerializeField] float _width = 300f;

        [Header("الألوان")]
        [SerializeField] Color _rowAlpha = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] Color _dead = new Color(0.55f, 0.55f, 0.58f, 1f);
        [SerializeField] Color _local = new Color(1f, 0.62f, 0.26f, 1f);

        [SerializeField] List<Squad> _squads = new List<Squad>();

        RectTransform _root;

        void Awake()
        {
            Build();
        }

        void Build()
        {
            var canvasGo = new GameObject("RosterCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 24;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 0.5f;

            var rootGo = new GameObject("Rows", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            _root = rootGo.GetComponent<RectTransform>();
            _root.anchorMin = new Vector2(0f, 1f);
            _root.anchorMax = new Vector2(0f, 1f);
            _root.pivot = new Vector2(0f, 1f);
            _root.anchoredPosition = new Vector2(16f, -16f);
            _root.sizeDelta = new Vector2(_width, 360f);
        }

        public void SetSquads(List<Squad> squads)
        {
            _squads = squads ?? new List<Squad>();
            Rebuild();
        }

        void Rebuild()
        {
            foreach (Transform child in _root) Destroy(child.gameObject);

            float y = 0f;
            int players = 0;

            foreach (var squad in _squads)
            {
                // عنوان الفريق — صف كامل بلونه
                var head = new GameObject("Squad", typeof(RectTransform), typeof(Image));
                head.transform.SetParent(_root, false);
                var hrt = head.GetComponent<RectTransform>();
                hrt.anchorMin = new Vector2(0f, 1f);
                hrt.anchorMax = new Vector2(1f, 1f);
                hrt.pivot = new Vector2(0.5f, 1f);
                hrt.offsetMin = new Vector2(0f, -(y + _squadHeader));
                hrt.offsetMax = new Vector2(0f, -y);
                var img = head.GetComponent<Image>();
                var c = squad.Tint;
                img.color = new Color(c.r, c.g, c.b, 0.85f);

                var t = head.gameObject.AddComponent<TextMeshProUGUI>();
                t.text = squad.Name;
                t.fontSize = 13f;
                t.color = Color.black;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                t.margin = new Vector4(6f, 0f, 0f, 0f);

                y += _squadHeader + 2f;

                if (squad.Players == null) continue;
                foreach (var p in squad.Players)
                {
                    var row = new GameObject("Player", typeof(RectTransform), typeof(Image));
                    row.transform.SetParent(_root, false);
                    var rrt = row.GetComponent<RectTransform>();
                    rrt.anchorMin = new Vector2(0f, 1f);
                    rrt.anchorMax = new Vector2(1f, 1f);
                    rrt.pivot = new Vector2(0.5f, 1f);
                    rrt.offsetMin = new Vector2(0f, -(y + _rowHeight));
                    rrt.offsetMax = new Vector2(0f, -y);

                    var baseTint = squad.Tint;
                    row.GetComponent<Image>().color = new Color(baseTint.r, baseTint.g, baseTint.b, _rowAlpha.a);

                    var pt = row.AddComponent<TextMeshProUGUI>();
                    pt.fontSize = 12f;
                    pt.alignment = TextAlignmentOptions.MidlineLeft;
                    pt.margin = new Vector4(10f, 0f, 0f, 0f);
                    string state = !p.Alive ? "✗" : (p.Downed ? "◐" : "●");
                    pt.text = $"{state}  {p.Name}";
                    pt.color = !p.Alive ? _dead : (p.IsLocal ? _local : Color.white);

                    y += _rowHeight + 1f;
                    players++;
                }

                y += _gap;
            }

            Debug.Log($"ROSTER build=1 squads={_squads.Count} players={players}");
        }

        public string Summary()
        {
            int alive = 0;
            foreach (var s in _squads)
                if (s.Players != null) foreach (var p in s.Players) if (p.Alive) alive++;
            var txt = $"squads={_squads.Count} alive={alive}";
            Debug.Log($"ROSTER_STATE {txt}");
            return txt;
        }
    }
}

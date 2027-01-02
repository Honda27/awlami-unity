// PATH: Assets/Editor/HudWiring.cs
// HUDController فيه ٢٨ حقل، ١٥ مسندين و١٣ غايبين من الـYAML — يعني بانل الإنعاش وبار الدرع
// والأيقونات مش موجودين في اللي بيتشحن. السكربت ده بيعمل الكائنات الناقصة ويسند الـ١٣.
//
// سطور التحقق: HUD_FIELDS assigned=<n>/28 created=<n> sprites=<n>
//              HUD_FIELD_MISSING field=<name>     (لو فضل حقل فاضي)
//
// الملف ده بيفشل البناء لو الحقل مش ٢٨/٢٨ (BuildScript بينادي RequireForBuild).

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Awlamy.EditorTools
{
    public static class HudWiring
    {
        public const string PREFAB = "Assets/_Project/Prefabs/UI/HUD_Canvas.prefab";
        const string ICONS = "Assets/_Project/UI/Icons/";
        const int EXPECTED_FIELDS = 28;

        static readonly string[] Fields =
        {
            "_healthBar", "_healthText", "_zoneTimerText", "_deathScreen", "_statsText", "_deathReturnButton",
            "_downedPanel", "_downedTimerText", "_reviveProgressFill",
            "_victoryScreen", "_winnerNameText", "_winnerStatsText", "_victoryReturnButton",
            "_ammoText", "_playersAliveText", "_zoneWarningText",
            "_gameplayHUD", "_joystickCanvas",
            "_jumpIcon", "_weaponIcon", "_playersIcon", "_mapIcon",
            "_jumpIconImage", "_weaponIconImage", "_playersIconImage", "_mapIconImage",
            "_armorBar", "_armorText",
        };

        [MenuItem("Awlamy/UI/Wire HUD fields")]
        public static void Apply() { Wire(); }

        /// <summary>نسخة البناء: بترمي لو الحقل مش ٢٨/٢٨ — مش بتسيب HUD ناقص يتشحن.</summary>
        public static void RequireForBuild()
        {
            int assigned = Wire();
            if (assigned != EXPECTED_FIELDS)
                throw new Exception("hud_fields=" + assigned + "/" + EXPECTED_FIELDS);
        }

        static int Wire()
        {
            var root = PrefabUtility.LoadPrefabContents(PREFAB);
            if (root == null) throw new Exception("hud_prefab_missing path=" + PREFAB);

            int created = 0, sprites = 0;
            try
            {
                var hud = root.GetComponent<HUDController>();
                if (hud == null)
                {
                    hud = root.AddComponent<HUDController>();
                    Debug.Log("HUD_WIRE controller=added");
                }

                var so = new SerializedObject(hud);

                // ── بانل الإنعاش ──────────────────────────────────
                var downed = EnsurePanel(root.transform, "Downed_Panel", ref created);
                var downedTimer = EnsureText(downed.transform, "Downed_Timer", "…", 44, ref created);
                var reviveFill = EnsureSlider(downed.transform, "Revive_Bar", 34f, ref created);

                // ── الدرع ────────────────────────────────────────
                var armorBar = EnsureSlider(root.transform, "Armor_Bar", 26f, ref created);
                var armorText = EnsureText(root.transform, "Armor_Text", "100", 30, ref created);

                // ── الأيقونات ────────────────────────────────────
                var jumpImg   = EnsureIcon(root.transform, "Icon_Jump",    new Vector2(-80f, 250f), ref created);
                var weaponImg = EnsureIcon(root.transform, "Icon_Weapon",  new Vector2(-80f, 360f), ref created);
                var playersImg = EnsureIcon(root.transform, "Icon_Players", new Vector2(-80f, 470f), ref created);
                var mapImg    = EnsureIcon(root.transform, "Icon_Map",     new Vector2(-80f, 580f), ref created);

                Set(so, "_downedPanel", downed);
                Set(so, "_downedTimerText", downedTimer);
                Set(so, "_reviveProgressFill", reviveFill);
                Set(so, "_armorBar", armorBar);
                Set(so, "_armorText", armorText);

                Set(so, "_jumpIconImage", jumpImg);
                Set(so, "_weaponIconImage", weaponImg);
                Set(so, "_playersIconImage", playersImg);
                Set(so, "_mapIconImage", mapImg);

                if (SetSprite(so, "_jumpIcon", ICONS + "jump.png", jumpImg)) sprites++;
                if (SetSprite(so, "_weaponIcon", ICONS + "rifle.png", weaponImg)) sprites++;
                if (SetSprite(so, "_playersIcon", ICONS + "people.png", playersImg)) sprites++;
                if (SetSprite(so, "_mapIcon", ICONS + "view.png", mapImg)) sprites++;

                so.ApplyModifiedPropertiesWithoutUndo();

                // ── التحقق ───────────────────────────────────────
                var verify = new SerializedObject(hud);
                int assigned = 0;
                for (int i = 0; i < Fields.Length; i++)
                {
                    var p = verify.FindProperty(Fields[i]);
                    if (p != null && p.objectReferenceValue != null) assigned++;
                    else Debug.Log("HUD_FIELD_MISSING field=" + Fields[i]);
                }

                PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
                Debug.Log("HUD_FIELDS assigned=" + assigned + "/" + EXPECTED_FIELDS
                          + " created=" + created + " sprites=" + sprites);
                return assigned;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── مساعدات ─────────────────────────────────────────────────

        static void Set(SerializedObject so, string field, UnityEngine.Object value)
        {
            var p = so.FindProperty(field);
            if (p == null) { Debug.Log("HUD_FIELD_MISSING field=" + field + " reason=no_property"); return; }
            if (p.objectReferenceValue == null) p.objectReferenceValue = value;
        }

        static bool SetSprite(SerializedObject so, string field, string path, Image target)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) { Debug.Log("HUD_FIELD_MISSING field=" + field + " reason=sprite_missing path=" + path); return false; }

            var p = so.FindProperty(field);
            if (p != null && p.objectReferenceValue == null) p.objectReferenceValue = sprite;
            if (target != null && target.sprite == null) target.sprite = sprite;
            return true;
        }

        static GameObject EnsurePanel(Transform parent, string name, ref int created)
        {
            var t = parent.Find(name);
            if (t != null) return t.gameObject;

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.65f);
            img.raycastTarget = false;

            // مخفي في الأول — HUDController بيظهره لما اللاعب يقع
            go.SetActive(false);
            created++;
            return go;
        }

        static TextMeshProUGUI EnsureText(Transform parent, string name, string text, float size, ref int created)
        {
            var t = parent.Find(name);
            if (t != null) return t.GetComponent<TextMeshProUGUI>();

            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, 90f);
            rt.anchoredPosition = new Vector2(0f, 120f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            created++;
            return tmp;
        }

        static Image EnsureSlider(Transform parent, string name, float height, ref int created)
        {
            var t = parent.Find(name);
            if (t != null)
            {
                var fillExisting = t.Find("Fill");
                return fillExisting != null ? fillExisting.GetComponent<Image>() : null;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, height);
            rt.anchoredPosition = new Vector2(0f, 40f);

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var bgrt = bg.GetComponent<RectTransform>();
            bgrt.SetParent(rt, false);
            bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero; bgrt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var frt = fill.GetComponent<RectTransform>();
            frt.SetParent(rt, false);
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.color = new Color(0.85f, 0.25f, 0.25f, 0.9f);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = frt;
            slider.targetGraphic = fillImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            created++;
            return fillImg;
        }

        static Image EnsureIcon(Transform parent, string name, Vector2 anchored, ref int created)
        {
            var t = parent.Find(name);
            if (t != null) return t.GetComponent<Image>();

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(72f, 72f);
            rt.anchoredPosition = anchored;

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            created++;
            return img;
        }
    }
}
#endif

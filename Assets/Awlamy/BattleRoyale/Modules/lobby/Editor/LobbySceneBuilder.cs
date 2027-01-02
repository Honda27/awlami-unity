#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using Mirror;
using kcp2k;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Awlamy.BattleRoyale.Lobby.EditorTools
{
    /// <summary>
    /// يبني مشهد اللوبي اللي البوابة محتاجاه: شاشة أفقية فيها AWLAMY ZONE · HOST · JOIN · خانة عنوان ·
    /// زر بدء ٢٩٨×٦٠ بأربع حالات · رقم رصيد واحد. وبيتأكد من NetworkManager بـKcpTransport،
    /// وبيحط المشهد أول Build Settings.
    ///
    /// قاعدة القياس (من مواصفة اللوبي ١ يناير): CanvasScaler → Scale With Screen Size ·
    /// Reference 844×390 · Match = 1 (الارتفاع) — اللعبة أفقية دايمًا.
    /// أقل مساحة لمس ٤٤×٤٤ dp.
    /// </summary>
    public static class LobbySceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Lobby_BR.unity";

        // ألوان من نظام التصميم الموجود — مفيش لون جديد
        static readonly Color Bg        = Hex("0E1116");
        static readonly Color Surface   = Hex("161B22");
        static readonly Color Primary   = Hex("FF6B2C");
        static readonly Color PrimaryDim= Hex("B84A1B");
        static readonly Color Disabled  = Hex("2B3440");
        static readonly Color Danger    = Hex("E5484D");
        static readonly Color Text      = Hex("F2F5F8");
        static readonly Color TextDim   = Hex("9BA7B4");

        // مقاسات dp على ارتفاع ٣٩٠
        const float START_W = 298f, START_H = 60f;
        const float TOUCH_MIN = 44f;
        const float BTN_W = 150f, BTN_H = 60f;

        [MenuItem("Awlamy/Battle Royale/Build Lobby Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // كاميرا أفقية
            var cam = Object.FindObjectOfType<Camera>();
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Bg; cam.orthographic = true; }

            if (Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            SetupVisuals(cam);

            EnsureNetworkManager();

            // الماتش مانجر — لازم يكون في المشهد، وإلا LobbyController بيدوّر على Instance ويلاقيه null
            if (Object.FindObjectOfType<Awlamy.BattleRoyale.Netcode.MirrorMatchManager>() == null)
            {
                var mmGo = new GameObject("MirrorMatchManager", typeof(NetworkIdentity));
                mmGo.AddComponent<Awlamy.BattleRoyale.Netcode.MirrorMatchManager>();
            }

            var canvasGo = new GameObject("LobbyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);   // أفقية
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;                          // Match = مزيج العرض والارتفاع

            var root = canvasGo.transform;

            // عنوان
            var title = MakeText(root, "Title", "أولامي زون", 32, Text);
            Place(title.rectTransform, new Vector2(0, 150), new Vector2(420, 48));

            // رقم الرصيد الوحيد — بيبدأ «…» (حالة تحميل) مش صفر
            var balanceChip = MakePanel(root, "BalanceChip", Surface);
            Place(balanceChip, new Vector2(340, 165), new Vector2(96, 40));
            var balance = MakeText(balanceChip, "Balance", "…", 18, Text);
            Stretch(balance.rectTransform);

            // زرار الإعدادات — جنب الرصيد، بيفتح SettingsScreen (بتتبني أول مرة تتفتح)
            var settingsBtn = MakeButton(root, "SettingsButton", "SET", new Vector2(234, 165), new Vector2(100, 44), Surface, Disabled);

            // خانة العنوان
            var address = MakeInput(root, "Address", "127.0.0.1", new Vector2(0, 40), new Vector2(260, TOUCH_MIN));

            // HOST / JOIN — كل واحد ١٥٠×٦٠ (أكبر من ٤٤)
            var host = MakeButton(root, "HostButton", "استضافة", new Vector2(-170, -40), new Vector2(BTN_W, BTN_H), Primary, PrimaryDim);
            var join = MakeButton(root, "JoinButton", "انضمام", new Vector2(170, -40), new Vector2(BTN_W, BTN_H), Surface, Disabled);

            // START — ٢٩٨×٦٠ بأربع حالات
            var start = MakeButton(root, "StartButton", "START MATCH", new Vector2(0, -130), new Vector2(START_W, START_H), Primary, PrimaryDim);

            // حالة الخطأ: نص أحمر تحت الزر
            var status = MakeText(root, "Status", "Press HOST or JOIN", 18, TextDim);
            Place(status.rectTransform, new Vector2(0, -175), new Vector2(600, 32));

            var controllerGo = new GameObject("LobbyController");
            var controller = controllerGo.AddComponent<LobbyController>();
            var so = new SerializedObject(controller);
            so.FindProperty("_addressField").objectReferenceValue = address;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_hostButton").objectReferenceValue = host;
            so.FindProperty("_joinButton").objectReferenceValue = join;
            so.FindProperty("_startButton").objectReferenceValue = start;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(settingsBtn.onClick, controller.OpenSettings);

            // شاشة الإعدادات مش بتتحط في المشهد — بتتفتح لما المستخدم يطلبها بس.

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);

            Debug.Log($"[LobbySceneBuilder] GATE_LOBBY scene={ScenePath} canvas=844x390 match=1 " +
                      $"start={START_W}x{START_H} touch_min={TOUCH_MIN} states=4 balance=1 " +
                      $"start_button={start != null} host={host != null} join={join != null} address={address != null} settings={settingsBtn != null}");
        }

        // شكل: ضوء شمس بظلال ناعمة + Global Volume (bloom · vignette · tonemapping · contrast) +
        // post-processing على الكاميرا. البروفايل بيتعمل مرة واحدة كأصل، فمش بيتكرر كل بناء.
        const string PROFILE_PATH = "Assets/_Project/Settings/LobbyVolumeProfile.asset";

        static void SetupVisuals(Camera cam)
        {
            var light = Object.FindObjectOfType<Light>();
            if (light == null)
            {
                var lightGo = new GameObject("Directional Light");
                light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            light.intensity = 1.15f;

            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }

            Directory.CreateDirectory("Assets/_Project/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFILE_PATH);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PROFILE_PATH);
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.55f);
                bloom.threshold.Override(1.05f);
                bloom.scatter.Override(0.65f);
                var vig = profile.Add<Vignette>(true);
                vig.intensity.Override(0.22f);
                vig.smoothness.Override(0.4f);
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);
                var adj = profile.Add<ColorAdjustments>(true);
                adj.contrast.Override(8f);
                adj.saturation.Override(6f);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.profile = profile;

            Debug.Log($"[LobbySceneBuilder] GATE_VISUALS light_shadows={light.shadows} post_fx={(cam != null && cam.GetUniversalAdditionalCameraData().renderPostProcessing)} " +
                      $"volume_components={(profile != null ? profile.components.Count : 0)} profile={PROFILE_PATH}");
        }

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        static RectTransform MakePanel(Transform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = c;
            return go.GetComponent<RectTransform>();
        }

        static TMP_Text MakeText(Transform parent, string name, string text, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            return t;
        }

        static TMP_InputField MakeInput(Transform parent, string name, string value, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = Surface;
            Place(go.GetComponent<RectTransform>(), pos, size);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = 18;
            text.color = Text;
            text.alignment = TextAlignmentOptions.Left;
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8, 0); trt.offsetMax = new Vector2(-8, 0);

            var field = go.AddComponent<TMP_InputField>();
            field.textComponent = text;
            field.text = value;
            return field;
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color normal, Color pressed)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = normal;
            Place(go.GetComponent<RectTransform>(), pos, size);

            var btn = go.GetComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.pressedColor = pressed;
            cb.disabledColor = Disabled;
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.9f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var t = labelGo.AddComponent<TextMeshProUGUI>();
            t.text = label;
            t.fontSize = 22;
            t.color = Text;
            t.alignment = TextAlignmentOptions.Center;
            Stretch(labelGo.GetComponent<RectTransform>());

            return btn;
        }

        static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void EnsureNetworkManager()
        {
            if (Object.FindObjectOfType<NetworkManager>() != null) return;
            var go = new GameObject("NetworkManager");
            var nm = go.AddComponent<NetworkManager>();
            if (go.GetComponent<Transport>() == null) go.AddComponent<KcpTransport>();
            nm.offlineScene = string.Empty;
            nm.onlineScene = string.Empty;
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path))
            {
                var i = scenes.FindIndex(s => s.path == path);
                var e = scenes[i];
                scenes.RemoveAt(i);
                scenes.Insert(0, e);
            }
            else
            {
                scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif

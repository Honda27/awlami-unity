// CharSelectScreen.cs — شاشة اختيار الشخصية.
// بتبني واجهتها بالكود (نفس نمط ResultsScreen) عشان مفيش مشهد جديد بالـYAML.
// بتظهر في UserNameScreen. ممنوع ترمي استثناء: أي فشل بيتكتب CHAR_SELECT_FAIL واللعبة بتكمّل.

using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class CharSelectScreen : MonoBehaviour
{
    const string DataPath = "CharSelectData";   // تحت Resources
    CharSelectData _data;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "UserNameScreen") return;
        if (FindObjectOfType<CharSelectScreen>() != null) return;
        var go = new GameObject("CharSelectScreen");
        go.AddComponent<CharSelectScreen>();
        Debug.Log("CHAR_SELECT_MOUNT scene=" + scene.name);
    }

    void Start()
    {
        try { Build(); }
        catch (Exception e) { Debug.Log("CHAR_SELECT_FAIL " + e.GetType().Name + " " + e.Message); }
    }

    static Font UIFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    void Build()
    {
        _data = Resources.Load<CharSelectData>(DataPath);
        if (_data == null) { Debug.Log("CHAR_SELECT_FAIL data=missing"); return; }

        var canvasGo = new GameObject("CharSelectCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(844f, 390f);
        scaler.matchWidthOrHeight = 0.5f;   // قاعدة المشروع: مرجع 844×390 · مطابقة مزيج

        var font = UIFont();

        // الخلفية
        var bg = NewImage(canvasGo.transform, "BG", new Color(0.06f, 0.07f, 0.09f, 1f));
        Stretch(bg.rectTransform);

        // العنوان
        var title = NewText(canvasGo.transform, "Title", "اختر شخصيتك", font, 64, new Color(0.95f, 0.86f, 0.45f));
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(900f, 120f));

        // شارة الشخصية
        if (_data.badge != null)
        {
            var badge = NewImage(canvasGo.transform, "Badge", Color.white);
            badge.sprite = Sprite.Create(_data.badge, new Rect(0, 0, _data.badge.width, _data.badge.height), new Vector2(0.5f, 0.5f));
            Anchor(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(420f, 420f));
        }

        // اسم الشخصية
        var name = NewText(canvasGo.transform, "Name", _data.characterName, font, 52, Color.white);
        Anchor(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -700f), new Vector2(800f, 100f));

        // شريط مصغرات الخامات
        int shown = 0;
        if (_data.textures != null)
        {
            for (int i = 0; i < _data.textures.Length && i < 6; i++)
            {
                var t = _data.textures[i];
                if (t == null) continue;
                var th = NewImage(canvasGo.transform, "Tex" + i, Color.white);
                th.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
                Anchor(th.rectTransform, new Vector2(0.5f, 0f), new Vector2((i - 2.5f) * 150f, 420f), new Vector2(130f, 130f));
                shown++;
            }
        }

        // زرار الاختيار
        var btnGo = new GameObject("Choose", typeof(Image), typeof(Button));
        btnGo.transform.SetParent(canvasGo.transform, false);
        var img = btnGo.GetComponent<Image>();
        img.color = new Color(0.18f, 0.55f, 0.32f, 1f);
        Anchor(img.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(560f, 140f));
        var btn = btnGo.GetComponent<Button>();
        btn.onClick.AddListener(Choose);
        var label = NewText(btnGo.transform, "Label", "اختيار", font, 52, Color.white);
        Stretch(label.rectTransform);

        Debug.Log("CHAR_SELECT_READY name=" + _data.characterName + " textures=" + shown + " badge=" + (_data.badge != null));
    }

    void Choose()
    {
        PlayerPrefs.SetString("awlamy.character", "faris");
        PlayerPrefs.Save();
        Debug.Log("CHAR_SELECT_OK character=faris");
    }

    static Image NewImage(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var i = go.GetComponent<Image>();
        i.color = c;
        return i;
    }

    static Text NewText(Transform parent, string name, string txt, Font f, int size, Color c)
    {
        var go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = txt;
        t.font = f;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = c;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void Anchor(RectTransform rt, Vector2 pivotAnchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = pivotAnchor; rt.anchorMax = pivotAnchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}

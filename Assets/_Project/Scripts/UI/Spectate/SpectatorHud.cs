// PATH: Assets/_Project/Scripts/UI/Spectate/SpectatorHud.cs
// بيتحقق منه: لما اللاعب يموت بتظهر لوحة مشاهدة فيها عدد الأحياء وزر خروج، وبتختفي لما الماتش يخلص.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// لوحة المشاهدة — بتتبني من الكود. بتشتغل على حدث الموت وحدث عدد الأحياء الموجودين في EventBus.
/// مش بتتحكم في الكاميرا — SpectatorController هو اللي بيعمل كده. دي الطبقة البصرية بس.
/// سطور التحقق: SPECTATE_HUD_ON · SPECTATE_HUD_ALIVE · SPECTATE_HUD_OFF · SPECTATE_EXIT
/// </summary>
public class SpectatorHud : MonoBehaviour
{
    public static SpectatorHud Instance { get; private set; }

    private GameObject _root;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _alive;
    private bool _built;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        EventBus.OnPlayerDied += HandleDied;
        EventBus.OnPlayersRemainingChanged += HandleAlive;
        EventBus.OnPlayerWon += HandleMatchEnd;
    }

    private void OnDisable()
    {
        EventBus.OnPlayerDied -= HandleDied;
        EventBus.OnPlayersRemainingChanged -= HandleAlive;
        EventBus.OnPlayerWon -= HandleMatchEnd;
    }

    private void HandleDied()
    {
        Show();
        Debug.Log("SPECTATE_HUD_ON");
    }

    private void HandleAlive(int remaining)
    {
        if (_root == null || !_root.activeSelf) return;
        if (_alive != null) _alive.text = $"أحياء: {remaining}";
        Debug.Log($"SPECTATE_HUD_ALIVE remaining={remaining}");
    }

    private void HandleMatchEnd(string winnerId)
    {
        Hide();
        Debug.Log($"SPECTATE_HUD_OFF reason=match_end winner={winnerId}");
    }

    public void Show()
    {
        if (!_built) Build();
        _root.SetActive(true);
    }

    public void Hide()
    {
        if (_root != null) _root.SetActive(false);
    }

    public void ExitToLobby()
    {
        Debug.Log("SPECTATE_EXIT");
        Hide();
        if (Mirror.NetworkManager.singleton != null) Mirror.NetworkManager.singleton.StopClient();
        UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby");
    }

    // ── البناء ──────────────────────────────────────────────────────
    private void Build()
    {
        var canvasGo = new GameObject("SpectateCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(844f, 390f);
        scaler.matchWidthOrHeight = 0.5f;

        _root = new GameObject("SpectatePanel");
        _root.transform.SetParent(canvasGo.transform, false);
        var bg = _root.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        var rt = _root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(260f, 96f);
        rt.anchoredPosition = new Vector2(12f, -12f);

        _title = MakeText(_root.transform, "وضع المشاهدة", new Vector2(0f, -18f), 20);
        _alive = MakeText(_root.transform, "أحياء: —", new Vector2(0f, -46f), 16);

        var btnGo = new GameObject("ExitBtn");
        btnGo.transform.SetParent(_root.transform, false);
        var brt = btnGo.AddComponent<RectTransform>();
        brt.sizeDelta = new Vector2(150f, 30f);
        brt.anchoredPosition = new Vector2(0f, -76f);
        var img = btnGo.AddComponent<Image>();
        img.color = new Color(0.75f, 0.25f, 0.25f);
        var btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(ExitToLobby);
        var t = MakeText(btnGo.transform, "خروج للوبي", Vector2.zero, 15);
        t.rectTransform.sizeDelta = new Vector2(150f, 30f);

        _root.SetActive(false);
        _built = true;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string text, Vector2 pos, float size)
    {
        var go = new GameObject("T");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(240f, 26f);
        t.rectTransform.anchoredPosition = pos;
        return t;
    }
}

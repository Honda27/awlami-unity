using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Mirror;
using Awlamy.Net;

public class HUDController : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Slider _healthBar;
    [SerializeField] private TextMeshProUGUI _healthText;

    [Header("Zone Timer")]
    [SerializeField] private TextMeshProUGUI _zoneTimerText;
    private float _zoneTimer;
    private bool _zoneTimerActive;


    [Header("Death Screen")]
    [SerializeField] private GameObject _deathScreen;
    [SerializeField] private TextMeshProUGUI _statsText;
    [SerializeField] private Button _deathReturnButton;

    [Header("Victory Screen")]
    [SerializeField] private GameObject _victoryScreen;
    [SerializeField] private TextMeshProUGUI _winnerNameText;
    [SerializeField] private TextMeshProUGUI _winnerStatsText;
    [SerializeField] private Button _victoryReturnButton;

    [Header("Ammo")]
    [SerializeField] private TextMeshProUGUI _ammoText;

    [Header("Players Alive")]
    [SerializeField] private TextMeshProUGUI _playersAliveText;

    [Header("Zone Warning")]
    [SerializeField] private TextMeshProUGUI _zoneWarningText;
    private float _zoneWarningTimer;
    private bool _zoneWarningActive;

    private int _myKills = 0;
    private int _myPlacement = 0;
    private int _totalPlayers = 30;

    [Header("Gameplay HUD")]
    [SerializeField] private GameObject _gameplayHUD;
    [SerializeField] private GameObject _joystickCanvas;

    [Header("أيقونات")]
    [Tooltip("سبريتات الأيقونات — بتتحط على الصور لو موجودة")]
    [SerializeField] private Sprite _jumpIcon;
    [SerializeField] private Sprite _weaponIcon;
    [SerializeField] private Sprite _playersIcon;
    [SerializeField] private Sprite _mapIcon;
    [SerializeField] private Image _jumpIconImage;
    [SerializeField] private Image _weaponIconImage;
    [SerializeField] private Image _playersIconImage;
    [SerializeField] private Image _mapIconImage;

    [Header("الدرع")]
    [SerializeField] private Slider _armorBar;
    [SerializeField] private TextMeshProUGUI _armorText;
    private ArmorSystem _armor;
    private bool _isDead = false;
    private bool _hasWon = false;

    void Start()
    {
        // hide both screens on start
        _deathScreen?.SetActive(false);
        _victoryScreen?.SetActive(false);

        // wire buttons
        _deathReturnButton?.onClick.AddListener(ReturnToLobby);
        _victoryReturnButton?.onClick.AddListener(ReturnToLobby);

        ApplyIcons();
        BindArmor();
    }

    // الدرع: بيتربط بلاعب اللعبة المحلي
    void BindArmor()
    {
        var ph = FindObjectOfType<PlayerStateMachine>();
        if (ph == null) { Debug.Log("HUD_ARMOR nobind"); return; }
        _armor = ph.GetComponent<ArmorSystem>();
        if (_armor == null) { Debug.Log("HUD_ARMOR nosystem"); return; }
        _armor.OnArmorUpdated += OnArmor;
        OnArmor(_armor.Armor, _armor.MaxArmor);
        Debug.Log("HUD_ARMOR bound");
    }

    void OnArmor(int cur, int max)
    {
        if (_armorBar != null)
        {
            _armorBar.maxValue = Mathf.Max(1, max);
            // الشريط بيتحرك بـDOTween بدل ما ينط
            _armorBar.DOKill();
            _armorBar.DOValue(cur, 0.22f).SetEase(Ease.OutQuad);
        }
        if (_armorText != null) _armorText.text = cur + "/" + max;
    }

    // الأيقونات: بتتحط على الصور لو الحقل والسبريت الاتنين موجودين
    void ApplyIcons()
    {
        int n = 0;
        if (_jumpIconImage != null && _jumpIcon != null) { _jumpIconImage.sprite = _jumpIcon; n++; }
        if (_weaponIconImage != null && _weaponIcon != null) { _weaponIconImage.sprite = _weaponIcon; n++; }
        if (_playersIconImage != null && _playersIcon != null) { _playersIconImage.sprite = _playersIcon; n++; }
        if (_mapIconImage != null && _mapIcon != null) { _mapIconImage.sprite = _mapIcon; n++; }
        Debug.Log("HUD_ICONS applied=" + n);
    }

    void OnEnable()
    {
        EventBus.OnPlayerHealthChanged += UpdateHealth;
        EventBus.OnPlayerDied += ShowDeathScreen;
        EventBus.OnAmmoChanged += UpdateAmmo;
        EventBus.OnPlayerWon += ShowVictoryScreen;
        EventBus.OnBotKilled += OnBotKilled;
        EventBus.OnPlayerEliminated += OnPlayerEliminated;
        EventBus.OnPlayersAliveChanged += UpdatePlayersAlive;
        EventBus.OnZoneShrinkStarted += OnZoneShrinkStarted;
        EventBus.OnZoneWarning += OnZoneWarning;
        EventBus.OnMatchStarted += OnMatchStarted;
    }

    void OnDisable()
    {
        EventBus.OnPlayerHealthChanged -= UpdateHealth;
        EventBus.OnPlayerDied -= ShowDeathScreen;
        EventBus.OnAmmoChanged -= UpdateAmmo;
        EventBus.OnPlayerWon -= ShowVictoryScreen;
        EventBus.OnBotKilled -= OnBotKilled;
        EventBus.OnPlayerEliminated -= OnPlayerEliminated;
        EventBus.OnPlayersAliveChanged -= UpdatePlayersAlive;
        EventBus.OnZoneShrinkStarted -= OnZoneShrinkStarted;
        EventBus.OnZoneWarning -= OnZoneWarning;
        EventBus.OnMatchStarted -= OnMatchStarted;
    }


    void Update()
    {
        UpdateZoneTimer();
        UpdateZoneWarning();
    }

    //Health

    private void UpdateHealth(int current, int max)
    {
        if (_healthBar == null) return;
        _healthBar.value = current;

        // get fill image
        var fill = _healthBar.fillRect?.GetComponent<Image>();
        if (fill == null) return;

        float percent = (float)current / max;
        if (percent > 0.6f)
            fill.color = new Color(0f, 1f, 0.53f);      // green
        else if (percent > 0.3f)
            fill.color = new Color(1f, 0.85f, 0f);       // yellow
        else
            fill.color = new Color(1f, 0.24f, 0.24f);    // red

        
        if (_healthText != null)
            _healthText.text = $"{current}";
    }
    //Ammo

    private void UpdateAmmo(int current, int max)
    {
        if (_ammoText != null)
            _ammoText.text = $"{current}/{max}";
    }

    private void OnMatchStarted(int totalPlayers)
    {
        _totalPlayers = totalPlayers;
        UpdatePlayersAlive(totalPlayers);
    }

    //Kill tracking

    private void OnBotKilled(int botId)
    {
        _myKills++;
        Debug.Log($"[HUD] Kill registered. Total: {_myKills}");
    }

    private void ShowDeathScreen()
    {
        if (_hasWon) return;  

        _gameplayHUD?.SetActive(false);
        _joystickCanvas?.SetActive(false);

        if (_deathScreen == null) return;
        _deathScreen.SetActive(true);

        _isDead = true;
        RefreshDeathStats();

        Guard.Or(ScoreManager.Instance, "ScoreManager")?.SubmitLocalScoreToPlayFab();
    }

    private void RefreshDeathStats()
    {
        if (_statsText == null) return;

        string localId = Guard.Or(GameManager.Instance, "GameManager")?.LocalPlayerId ?? "";
        int kills = Guard.Or(ScoreManager.Instance, "ScoreManager")?.GetKills(localId) ?? 0;
        int score = Guard.Or(ScoreManager.Instance, "ScoreManager")?.GetScore(localId) ?? 0;

        _statsText.text = $"#{_myPlacement} out of {_totalPlayers}  |  Kills: {kills}  |  Score: {score}";
    }

    private void OnPlayerEliminated(string playerId, int placement)
    {
        if (playerId == Guard.Or(GameManager.Instance, "GameManager")?.LocalPlayerId)
        {
            _myPlacement = placement;
            
            if (_isDead)
                RefreshDeathStats();
        }
    }

    private string GetPlayerName(string userId)
    {
        foreach (var p in NetBridge.Players)
            if (p.userId == userId) return p.nickName;
        return userId; // fallback
    }

    private void HideDeathScreen(Vector3 pos)
    {
        _deathScreen?.SetActive(false);
    }



    //Victory Screen

    private void ShowVictoryScreen(string winnerId)
    {
        if (_isDead) return;
        if (_victoryScreen == null) return;
        _victoryScreen.SetActive(true);

        _hasWon = true;

        string localId = Guard.Or(GameManager.Instance, "GameManager")?.LocalPlayerId ?? "";
        bool isLocalWinner = winnerId == localId;

        if (_winnerNameText != null)
            _winnerNameText.text = isLocalWinner
                ? Guard.Or(GameManager.Instance, "GameManager")?.LocalPlayerName ?? "You"
                : GetPlayerName(winnerId);

        int kills = Guard.Or(ScoreManager.Instance, "ScoreManager")?.GetKills(winnerId) ?? 0;
        int score = Guard.Or(ScoreManager.Instance, "ScoreManager")?.GetScore(winnerId) ?? 0;

        if (_winnerStatsText != null)
            _winnerStatsText.text = $"Kills: {kills}  |  Score: {score}";

        Guard.Or(ScoreManager.Instance, "ScoreManager")?.SubmitLocalScoreToPlayFab();
    }

    //Return to Lobby

    private void ReturnToLobby()
    {
        Debug.Log("[HUD] Returning to lobby");

        
        if (NetworkClient.active)
            NetworkManager.singleton.StopClient();

        SceneManager.LoadScene("MainMenu");
    }

    //update alive players
    private void UpdatePlayersAlive(int count)
    {
        if (_playersAliveText != null)
            _playersAliveText.text = $"{count} ALIVE";
    }


    private void OnZoneShrinkStarted(Vector3 currentCenter, float currentRadius,
                                  Vector3 nextCenter, float nextRadius, float shrinkTime)
    {
        _zoneTimer = shrinkTime;
        _zoneTimerActive = true;
        _zoneTimerText?.gameObject.SetActive(true);

    }

    private void UpdateZoneTimer()
    {
        if (!_zoneTimerActive) return;
        _zoneTimer -= Time.deltaTime;

        if (_zoneTimerText != null)
        {
            _zoneTimerText.text = $"ZONE {Mathf.CeilToInt(_zoneTimer)}s";
            _zoneTimerText.color = _zoneTimer <= 10f
                ? new Color(1f, 0.24f, 0.24f)   // red
                : new Color(0f, 0.898f, 1f);     // cyan
        }

        if (_zoneTimer <= 0f)
        {
            _zoneTimerActive = false;
            _zoneTimerText?.gameObject.SetActive(false);
        }
    }


    private void OnZoneWarning(float waitTime)
    {
        _zoneWarningTimer = waitTime;
        _zoneWarningActive = true;
        _zoneWarningText?.gameObject.SetActive(true);
    }


    private void UpdateZoneWarning()
    {
        if (!_zoneWarningActive) return;
        _zoneWarningTimer -= Time.deltaTime;

        if (_zoneWarningText != null)
        {
            _zoneWarningText.text = $"ZONE CLOSING IN {Mathf.CeilToInt(_zoneWarningTimer)}s";
            _zoneWarningText.color = _zoneWarningTimer <= 10f
                ? new Color(1f, 0.24f, 0.24f)
                : new Color(1f, 0.85f, 0f); // yellow warning
        }

        if (_zoneWarningTimer <= 0f)
        {
            _zoneWarningActive = false;
            _zoneWarningText?.gameObject.SetActive(false);
        }
    }
}
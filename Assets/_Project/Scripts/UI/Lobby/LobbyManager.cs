using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Mirror;
using Awlamy.Net;

public class LobbyManager : MonoBehaviour
{
    // 2027-01-02: ألوان ثابتة بدل new Color كل فريم
    static readonly Color WarnRed = new Color(1f, 0.24f, 0.24f);
    static readonly Color CalmCyan = new Color(0f, 0.898f, 1f);

    private static NetMatchManager NM => NetMatchManager.Instance;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _playerCountText;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private TextMeshProUGUI _timerLabel;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Transform _playerListContent;
    [SerializeField] private TextMeshProUGUI _roomCodeText;

    [Header("Player List Item")]
    [SerializeField] private GameObject _playerListItemPrefab;

    [Header("Settings")]
    [SerializeField] private int _countdownSeconds = 20;
    [SerializeField] private int _minPlayers = 1;
    [SerializeField] private string _arenaScene = "Arena_01";
    [SerializeField] private string _mainMenuScene = "MainMenu";

    private float _timer;
    private bool _countingDown = false;
    private bool _matchStarting = false;

    void Start()
    {
        // بانر اللوبي — وحدة ZoneLobby، وبس هنا
        try { Awlamy.Ads.AdsController.ShowBanner("ZoneLobby"); }
        catch (System.Exception e) { Debug.Log("ADS_FAIL banner_hook :: " + e.GetType().Name); }
        _countingDown = false;
        _matchStarting = false;
        _timer = _countdownSeconds;
        _cancelButton?.onClick.AddListener(OnCancelClicked);

        if (NM.IsInRoom)
        {
 
            UpdateUI();
            RefreshPlayerList();
            Invoke(nameof(TryStartCountdown), 0.5f);
        }
        else if (!(NM != null && NM.IsConnected))
        {
            UpdateUI();
        }
        else
        {
            Guard.Or(PhotonNetworkManager.Instance, "PhotonNetworkManager")?.JoinOrCreateRoom();
        }
    }
    void Update()
    {
        if (!_countingDown || _matchStarting) return;

        _timer -= Time.deltaTime;
        _timerText.text = Mathf.CeilToInt(_timer).ToString();

        if (_timer <= 5f)
            _timerText.color = WarnRed;
        else
            _timerText.color = CalmCyan;

        if (_timer <= 0f)
            StartMatch();
    }

    // Photon Callbacks

    public void OnJoinedRoom()
    {
       
        UpdateUI();
        RefreshPlayerList();
        Invoke(nameof(TryStartCountdown), 0.5f);
    }

    public void OnPlayerEnteredRoom()
    {
        
        UpdateUI();
        RefreshPlayerList();

        if (NM.PlayerCount >= NM.MaxPlayers)
            StartMatch();

        TryStartCountdown();
    }

    public void OnPlayerLeftRoom()
    {
        UpdateUI();
        RefreshPlayerList();
    }

    // UI

    private void UpdateUI()
    {
        if (!NM.IsInRoom) return;
        int current = NM.PlayerCount;
        int max = NM.MaxPlayers;
        _playerCountText.text = $"{current}/{max}";

        if (_roomCodeText != null)
        {
            if (!!NM.IsPrivateRoom)
                _roomCodeText.text = $"Room Code: {NM.CurrentRoomCode}";
            else
                _roomCodeText.text = "";
        }
    }

    private void RefreshPlayerList()
    {
        if (_playerListContent == null) return;

        for (int i = _playerListContent.childCount - 1; i >= 0; i--)
            Destroy(_playerListContent.GetChild(i).gameObject);

        foreach (var player in NetBridge.Players)
        {
            if (_playerListItemPrefab != null)
            {
                var item = Instantiate(_playerListItemPrefab, _playerListContent);
                var text = item.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null)
                {
                    string name = string.IsNullOrEmpty(player.nickName) ? player.userId : player.nickName;
                    text.text = name;
                }
            }
        }
    }

    // Countdown

    private void TryStartCountdown()
    {
        
        if (_countingDown) return;
        if (!NetBridge.IsServer) return;
        if (NM.PlayerCount >= _minPlayers)
        {
            Debug.Log("[LobbyManager] الهوست بيبعت بداية العدّاد");
            Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.StartCountdown(NetworkTime.time);
        }
    }

    // بتتنادى من NetRpcRelay على كل جهاز (كانت [PunRPC] RpcTarget.AllBuffered)
    public void ApplyCountdown(double startTimestamp)
    {
        
        if (_countingDown) return;
        _countingDown = true;
        double elapsed = NetworkTime.time - startTimestamp;
        _timer = _countdownSeconds - (float)elapsed;
        _timerLabel.text = "MATCH STARTING IN";
    }

    // Match Start

    private void StartMatch()
    {
        // البانر في اللوبي بس — بيتشال أول ما الماتش يبدأ
        try { Awlamy.Ads.AdsController.HideBanner(); }
        catch (System.Exception e) { Debug.Log("ADS_FAIL banner_hide_hook :: " + e.GetType().Name); }
        if (_matchStarting) return;
        _matchStarting = true;

 
        _timerText.text = "GO!";
        _timerLabel.text = "";

        if (NetBridge.IsServer)
        {
            NM.CloseRoom();
            NetworkManager.singleton.ServerChangeScene(_arenaScene);
        }
    }

    // Buttons

    private void OnCancelClicked()
    {
        NM.LeaveRoom();
        
    }

    public void OnLeftRoom()
    {
        SceneManager.LoadScene(_mainMenuScene);
    }
}
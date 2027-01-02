using Mirror;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Awlamy.BattleRoyale.Lobby
{
    /// <summary>
    /// The only screen the gate needs: HOST, JOIN, and a player count.
    /// Talks to Mirror's NetworkManager directly; no other dependency.
    /// </summary>
    public sealed class LobbyController : MonoBehaviour
    {
        [SerializeField] TMP_InputField _addressField;
        [SerializeField] TMP_Text _status;
        [SerializeField] Button _hostButton;
        [SerializeField] Button _joinButton;
        [SerializeField] Button _startButton;

        readonly LobbyFlow _flow = new LobbyFlow();

        // GATE_ARENA: هل الملعب اتحمّل فعلًا بعد ServerChangeScene؟ (ستاتيك عشان يعيش بعد تدمير اللوبي)
        static bool _arenaRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void HookArenaLog()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= LogArenaLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += LogArenaLoaded;
        }

        static void LogArenaLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (!_arenaRequested) return;
            _arenaRequested = false;
            Debug.Log("GATE_ARENA loaded=" + (s.name == "Arena_01" ? 1 : 0) + " scene=" + s.name);
        }

        // شاشة الإعدادات — بتتعمل أول مرة تتفتح بس، مش في المشهد.
        public void OpenSettings()
        {
            // المدير مش موجود في اللوبي (كان في Boot بس) — بنعمله قبل أي شاشة إعدادات
            if (SettingsManager.Instance == null)
            {
                new GameObject("SettingsManager").AddComponent<SettingsManager>();
                Debug.Log("LOBBY_SETTINGS_MANAGER created");
            }
            if (SettingsScreen.Instance == null)
            {
                var go = new GameObject("SettingsScreen");
                go.AddComponent<SettingsScreen>();
            }
            SettingsScreen.Instance.Open();
            Debug.Log("LOBBY_SETTINGS_OPEN");
        }

        void Awake()
        {
            _flow.OnStateChanged += _ => Refresh();
            if (_hostButton) _hostButton.onClick.AddListener(OnHost);
            if (_joinButton) _joinButton.onClick.AddListener(OnJoin);
            if (_startButton) _startButton.onClick.AddListener(OnStart);
        }

        void Update()
        {
            var nm = NetworkManager.singleton;
            if (nm == null) return;

            if (_flow.State == LobbyState.Hosting && NetworkServer.active)
                _flow.OnConnected(NetworkServer.connections.Count);
            else if (_flow.State == LobbyState.Joining && NetworkClient.isConnected)
                _flow.OnConnected(1);

            if (_flow.State == LobbyState.Connected)
                _flow.OnPlayerCountChanged(NetworkServer.active ? NetworkServer.connections.Count : 1);

            Refresh();
        }

        void OnHost()
        {
            var nm = NetworkManager.singleton;
            if (nm == null || !_flow.Host()) return;
            nm.StartHost();
        }

        void OnJoin()
        {
            var nm = NetworkManager.singleton;
            if (nm == null) return;
            string address = _addressField != null ? _addressField.text : "localhost";
            if (!_flow.Join(address)) { Refresh(); return; }
            nm.networkAddress = address;
            nm.StartClient();
        }

        void OnStart()
        {
            if (!_flow.StartMatch()) return;
            var nm = NetworkManager.singleton;
            var match = Netcode.MirrorMatchManager.Instance;
            bool started = match != null && match.TryStartMatch("Arena_01");
            Debug.Log("LOBBY_START manager=" + (match != null ? 1 : 0) + " started=" + (started ? 1 : 0)
                      + " server=" + (NetworkServer.active ? 1 : 0) + " players=" + (match != null ? match.PlayerCount : -1));
            // التحميل نفسه مسؤولية السيرفر — TryStartMatch بيعلّم بس، مش بيغيّر مشهد
            if (NetworkServer.active && nm != null)
            {
                Debug.Log("LOBBY_START scene=Arena_01");
                _arenaRequested = true;
                Debug.Log("GATE_ARENA request=1 scene=Arena_01");
                nm.ServerChangeScene("Arena_01");
            }
        }

        void Refresh()
        {
            if (_status != null) _status.text = _flow.Message;
            if (_hostButton != null) _hostButton.interactable = _flow.CanHost;
            if (_joinButton != null) _joinButton.interactable = _flow.CanJoin;
            if (_startButton != null) _startButton.gameObject.SetActive(_flow.CanStartMatch);
        }
    }
}

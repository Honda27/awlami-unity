// NetMatchManager.cs — بديل PhotonNetworkManager على Mirror + EOS.
// نفس السطح بالظبط عشان اللي بينادي ما يتغيّرش:
//   Connect · JoinOrCreateRoom · CreatePrivateRoom · JoinRoomByCode · LeaveRoom
//   SelectedRegion · MapSeed · IsConnected · IsInRoom · PlayerCount · CurrentRoomCode · OnArenaLoaded
//
// اللي اتغيّر جوه: فوتون كان بيدّي غرف وريلاي في حاجة واحدة. هنا الغرف من NetLobby (EOS)
// والنقل من Mirror (EOS_P2P transport). الاتنين تحت نفس السطح ده.
using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Awlamy.Net
{
    public class NetMatchManager : SceneSingleton<NetMatchManager>
    {
        [Header("EOS")]
        [SerializeField] private EosConfig _config;

        public static EosConfig Config { get; private set; }

        public int MapSeed { get; private set; }
        public bool IsConnected => NetworkClient.active || NetworkServer.active;
        public bool IsInRoom => (NetworkClient.active && NetworkClient.isConnected) || NetworkServer.active;

        public int PlayerCount
        {
            get
            {
                if (NetworkServer.active) return NetworkServer.connections.Count;
                if (NetworkClient.active) return NetBridge.Players.Count;
                return 0;
            }
        }

        public int MaxPlayers => Config != null ? Config.maxPlayers : 100;

        // الغرفة الخاصة: بتظهر في القايمة؟ لأ
        public bool IsPrivateRoom { get; private set; }

        public string SelectedRegion { get; set; } = "eu";
        public string CurrentRoomCode { get; private set; }

        private bool _busy;

        protected override void Awake()
        {
            base.Awake();
            // الأصل في Resources/EosConfig — يعني الإعدادات بتتقرا وقت التشغيل،
            // مش مدفونة في الكود، ولو الحقل في الـInspector فاضي بيلاقيها لوحده
            if (_config == null) _config = Resources.Load<EosConfig>("EosConfig");
            Config = _config;
        }

        // ── التهيئة ────────────────────────────────────────────────────
        public void Connect()
        {
            if (IsConnected) return;

            if (Config == null || !Config.IsComplete)
            {
                Debug.LogError($"[NetMatchManager] إعدادات EOS ناقصة: {Config?.MissingFields() ?? "EosConfig مش متحطّط"}");
                return;
            }
            if (!NetLobby.IsReady)
            {
                Debug.LogError("[NetMatchManager] مفيش ILobbyProvider مركّب — نادي NetLobby.Use() قبل Connect.");
                return;
            }

            // Mirror بيوصّل نفسه لما StartHost/StartClient تتنادى — مفيش connect للماستر هنا
            Debug.Log("[NetMatchManager] جاهز: EOS lobby + Mirror transport");
        }

        // ── الغرف ──────────────────────────────────────────────────────
        public void JoinOrCreateRoom()
        {
            if (_busy) return;
            StartCoroutine(JoinOrCreateRoutine());
        }

        private IEnumerator JoinOrCreateRoutine()
        {
            _busy = true;
            var rooms = new List<LobbyRoom>();
            string err = null;
            yield return NetLobby.Provider.ListRooms(SelectedRegion, r => rooms = r, e => err = e);

            if (err != null) { Debug.LogError($"[NetMatchManager] قايمة الغرف: {err}"); _busy = false; yield break; }

            // غرفة فيها مكان؟ ادخل. مفيش؟ اعمل واحدة.
            var open = rooms.Find(r => !r.isPrivate && r.players < r.maxPlayers);
            if (!string.IsNullOrEmpty(open.code)) yield return JoinRoutine(open.code);
            else yield return CreateRoutine(false);
            _busy = false;
        }

        public void CreatePrivateRoom()
        {
            if (_busy) return;
            StartCoroutine(CreateRoutine(true));
        }

        private IEnumerator CreateRoutine(bool isPrivate)
        {
            _busy = true;
            LobbyRoom room = default;
            string err = null;
            yield return NetLobby.Provider.CreateRoom(
                NetBridge.NickName + "'s room", SelectedRegion, isPrivate,
                r => room = r, e => err = e);

            if (err != null) { Debug.LogError($"[NetMatchManager] إنشاء غرفة: {err}"); _busy = false; yield break; }

            CurrentRoomCode = room.code;
            IsPrivateRoom = isPrivate;
            StartHost(room);
            _busy = false;
        }

        public void JoinRoomByCode(string code)
        {
            if (_busy || string.IsNullOrEmpty(code)) return;
            StartCoroutine(JoinRoutine(code));
        }

        private IEnumerator JoinRoutine(string code)
        {
            _busy = true;
            LobbyRoom room = default;
            string err = null;
            yield return NetLobby.Provider.FindRoom(code, r => room = r, e => err = e);

            if (err != null) { Debug.LogError($"[NetMatchManager] دخول {code}: {err}"); _busy = false; yield break; }

            CurrentRoomCode = room.code;
            StartClient(room);
            _busy = false;
        }

        // قفل الغرفة: مفيش دخول جديد (كانت IsOpen/IsVisible في فوتون)
        public void CloseRoom()
        {
            if (!NetworkServer.active || string.IsNullOrEmpty(CurrentRoomCode)) return;
            StartCoroutine(NetLobby.Provider.UpdateRoom(CurrentRoomCode, PlayerCount, () => { },
                e => Debug.LogWarning($"[NetMatchManager] قفل الغرفة: {e}")));
        }

        public void LeaveRoom()
        {
            if (!string.IsNullOrEmpty(CurrentRoomCode))
                StartCoroutine(NetLobby.Provider.Leave(CurrentRoomCode, () => { }, e => Debug.LogWarning($"[NetMatchManager] خروج: {e}")));

            if (NetworkServer.active) NetworkManager.singleton.StopHost();
            else if (NetworkClient.active) NetworkManager.singleton.StopClient();

            CurrentRoomCode = null;
        }

        // ── النقل ──────────────────────────────────────────────────────
        [Header("عنوان الهوست")]
        [Tooltip("عنوان يبدأ منه الهوست. فاضي = عنوان الغرفة، وبعده أول IPv4 في الشبكة المحلية.")]
        [SerializeField] private string _hostAddressOverride;

        /// <summary>ترتيب الحل: الإعداد ← عنوان الغرفة ← أول IPv4 محلي. مفيش عنوان = فشل مكتوب.</summary>
        private string ResolveHostAddress(string roomAddress)
        {
            if (!string.IsNullOrWhiteSpace(_hostAddressOverride)) return _hostAddressOverride.Trim();
            if (!string.IsNullOrWhiteSpace(roomAddress)) return roomAddress.Trim();
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        var ip = ua.Address;
                        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
                        if (System.Net.IPAddress.IsLoopback(ip)) continue;
                        return ip.ToString();
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[NetMatchManager] HOST_ADDRESS_SCAN_FAILED {e.GetType().Name}: {e.Message}");
            }
            return null;
        }

        private void StartHost(LobbyRoom room)
        {
            var nm = NetworkManager.singleton;
            // LobbyRoom ستْرَكَت (NetLobby.cs:22) — مقارنته بـnull مش قانونية (CS0019).
            // الغرفة الفاضية = address فاضي، وده نفس اللي ResolveHostAddress بيتعامل معاه.
            var addr = ResolveHostAddress(room.address);
            if (string.IsNullOrEmpty(addr))
            {
                Debug.LogError("[NetMatchManager] HOST_ADDRESS_MISSING — مفيش _hostAddressOverride ولا عنوان في الغرفة ولا IPv4 في الشبكة المحلية. الهوست مبدأش.");
                return;
            }
            nm.networkAddress = addr;
            Debug.Log($"[NetMatchManager] HOST_ADDRESS={addr}");
            nm.StartHost();
            // البذرة بيتولدها الهوست وبتوصل للباقي من الريلاي
            MapSeed = Random.Range(1, int.MaxValue);
            Debug.Log($"[NetMatchManager] هوست · code={room.code} · seed={MapSeed}");
        }

        private void StartClient(LobbyRoom room)
        {
            var nm = NetworkManager.singleton;
            if (!string.IsNullOrEmpty(room.address)) nm.networkAddress = room.address;
            nm.StartClient();
            Debug.Log($"[NetMatchManager] عميل · code={room.code} · addr={nm.networkAddress}");
        }

        // ── بعد تحميل الساحة ───────────────────────────────────────────
        public void OnArenaLoaded()
        {
            if (NetworkServer.active)
                Guard.Or(BotManager.Instance, "BotManager")?.SpawnBots(MapSeed, PlayerCount);
        }
    }
}

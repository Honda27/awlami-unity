// NakamaLobbyProvider.cs — تنفيذ ILobbyProvider على ناكاما.
// كل اللي بره الملف ده بيتكلم مع ILobbyProvider، فمش عارف إن ده ناكاما ولا EOS.
//
// الخريطة:
//   CreateRoom → socket.CreateMatchAsync()   (ماتش relayed — ناكاما بتوصّل الباكيتات، مفيش NAT)
//   FindRoom   → socket.JoinMatchAsync(code) (الكود = match.Id)
//   ListRooms  → client.ListMatchesAsync
//   UpdateRoom → مفيش مقابل في الماتش الـrelayed (مالهاش attributes) → بينجح ويقول كده
//   Leave      → socket.LeaveMatchAsync
//   + Matchmake → socket.AddMatchmakerAsync (ماتشميكنج حقيقي)
//
// تسجيل الدخول بجهاز (device id) — من غير أي موافقة بشرية، فبيشتغل في CI.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nakama;
using UnityEngine;

namespace Awlamy.Net
{
    public class NakamaLobbyProvider : MonoBehaviour, ILobbyProvider
    {
        [SerializeField] private NakamaConfig _config;

        private IClient _client;
        private ISession _session;
        private ISocket _socket;
        private readonly List<IMatch> _known = new List<IMatch>();
        private IMatch _current;   // آخر ماتش دخلناه — LeaveMatchAsync بياخد IMatch مش نص

        public IClient Client => _client;
        public ISession Session => _session;
        public ISocket Socket => _socket;
        public bool IsConnected => _session != null && _socket != null && _socket.IsConnected;

        public NakamaConfig Config => _config;

        private void Awake()
        {
            if (_config == null) _config = Resources.Load<NakamaConfig>("NakamaConfig");
        }

        // ── الجلسة ─────────────────────────────────────────────────────
        public IEnumerator Login(Action onDone, Action<string> onError)
        {
            if (_config == null) { onError?.Invoke("NakamaConfig مش موجود"); yield break; }

            // معرّف الجهاز: ثابت للجهاز، وبيتولّد أول مرة
            string deviceId = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(deviceId) || deviceId == SystemInfo.unsupportedIdentifier)
                deviceId = PlayerPrefs.GetString("awlamy_device_id", null);
            if (string.IsNullOrEmpty(deviceId))
            {
                deviceId = Guid.NewGuid().ToString();
                PlayerPrefs.SetString("awlamy_device_id", deviceId);
                PlayerPrefs.Save();
            }

            // ترتيب الوسائط في SDK يونيتي: (serverKey, scheme, host, port)
            // ترتيب المُنشئ: (scheme, host, port, serverKey) — الخطأ CS1503 في البناء ٦ أثبت الترتيب
            var key = _config.ResolveServerKey();
            if (string.IsNullOrEmpty(key)) Debug.LogError("[Nakama] مفتاح السيرفر مش موجود — مفيش اتصال");
            else _client = new Client(_config.scheme, _config.host, _config.port, key);

            var auth = _client.AuthenticateDeviceAsync(deviceId, NetBridge.NickName);
            yield return Await(auth);

            if (auth.IsFaulted)
            {
                onError?.Invoke("AuthenticateDeviceAsync: " + Flatten(auth.Exception));
                yield break;
            }
            _session = auth.Result;

            _socket = _client.NewSocket();
            var connect = _socket.ConnectAsync(_session);
            yield return Await(connect);
            if (connect.IsFaulted)
            {
                onError?.Invoke("ConnectAsync: " + Flatten(connect.Exception));
                yield break;
            }

            Debug.Log($"[Nakama] داخل · user={_session.UserId} · user2={_session.Username} · socket={_socket.IsConnected}");
            onDone?.Invoke();
        }

        // ── الغرف ──────────────────────────────────────────────────────
        public IEnumerator CreateRoom(string roomName, string region, bool isPrivate,
                                      Action<LobbyRoom> onDone, Action<string> onError)
        {
            if (!IsConnected) { onError?.Invoke("مش متصل"); yield break; }

            var create = _socket.CreateMatchAsync(roomName);
            yield return Await(create);
            if (create.IsFaulted) { onError?.Invoke("CreateMatchAsync: " + Flatten(create.Exception)); yield break; }

            var match = create.Result;
            _known.Add(match);

            Debug.Log($"[Nakama] غرفة اتعملت · code={match.Id} · name={match.Label} · self={match.Self.UserId}");
            onDone?.Invoke(ToRoom(match, isPrivate));
        }

        public IEnumerator FindRoom(string code, Action<LobbyRoom> onDone, Action<string> onError)
        {
            if (!IsConnected) { onError?.Invoke("مش متصل"); yield break; }
            if (string.IsNullOrEmpty(code)) { onError?.Invoke("كود فاضي"); yield break; }

            var join = _socket.JoinMatchAsync(code);
            yield return Await(join);
            if (join.IsFaulted) { onError?.Invoke($"JoinMatchAsync({code}): " + Flatten(join.Exception)); yield break; }

            var match = join.Result;
            _current = match;
            Debug.Log($"[Nakama] دخل الغرفة · code={match.Id} · players={match.Presences.Count()}");
            onDone?.Invoke(ToRoom(match, false));
        }

        public IEnumerator ListRooms(string region, Action<List<LobbyRoom>> onDone, Action<string> onError)
        {
            if (!IsConnected) { onError?.Invoke("مش متصل"); yield break; }

            // authoritative = false → الماتشات الـrelayed بس
            var list = _client.ListMatchesAsync(_session, 0, _config.maxPlayers, 20, false, null, null);
            yield return Await(list);
            if (list.IsFaulted) { onError?.Invoke("ListMatchesAsync: " + Flatten(list.Exception)); yield break; }

            var rooms = new List<LobbyRoom>();
            foreach (var m in list.Result.Matches) rooms.Add(ToRoom(m, false));
            onDone?.Invoke(rooms);
        }

        public IEnumerator UpdateRoom(string code, int players, Action onDone, Action<string> onError)
        {
            // الماتش الـrelayed في ناكاما مالهاش attributes نكتب فيها، فالعدد بيتقرا من
            // presences وقت الدخول. بنسلّم بدل ما نفشل.
            Debug.Log($"[Nakama] UpdateRoom({code}, players={players}) — الماتش relayed مالهاش attributes");
            onDone?.Invoke();
            yield break;
        }

        public IEnumerator Leave(string code, Action onDone, Action<string> onError)
        {
            if (!IsConnected || string.IsNullOrEmpty(code)) { onDone?.Invoke(); yield break; }
            var target = _current ?? _known.Find(m => m.Id == code);
            if (target == null) { onDone?.Invoke(); yield break; }   // مش دخلناها من هنا
            var leave = _socket.LeaveMatchAsync(target);
            yield return Await(leave);
            if (leave.IsFaulted) { onError?.Invoke("LeaveMatchAsync: " + Flatten(leave.Exception)); yield break; }
            onDone?.Invoke();
        }

        // ── ماتشميكنج ───────────────────────────────────────────────────
        public IEnumerator Matchmake(int minPlayers, int maxPlayers,
                                     Action<LobbyRoom> onDone, Action<string> onError)
        {
            if (!IsConnected) { onError?.Invoke("مش متصل"); yield break; }

            IMatchmakerMatched matched = null;
            string err = null;
            _socket.ReceivedMatchmakerMatched += m => matched = m;

            var ticketTask = _socket.AddMatchmakerAsync("*", minPlayers, maxPlayers);
            yield return Await(ticketTask);
            if (ticketTask.IsFaulted) { onError?.Invoke("AddMatchmakerAsync: " + Flatten(ticketTask.Exception)); yield break; }

            var ticket = ticketTask.Result;
            Debug.Log($"[Nakama] في الطابور · ticket={ticket.Ticket}");

            float t = 0f;
            while (matched == null && t < 60f) { t += Time.unscaledDeltaTime; yield return null; }
            if (matched == null) { onError?.Invoke("مفيش ماتش في ٦٠ ثانية"); yield break; }

            var join = _socket.JoinMatchAsync(matched);
            yield return Await(join);
            if (join.IsFaulted) { onError?.Invoke("JoinMatchAsync(matched): " + Flatten(join.Exception)); yield break; }

            Debug.Log($"[Nakama] ماتشميكنج نجح · code={join.Result.Id}");
            onDone?.Invoke(ToRoom(join.Result, false));
        }

        // ── أدوات ───────────────────────────────────────────────────────
        // ListMatchesAsync بيرجّع IApiMatch مش IMatch — تحويل صريح بدل ما نغيّر النوع
        private static LobbyRoom ToRoom(IApiMatch m, bool isPrivate) => new LobbyRoom
        {
            code = m.MatchId,
            name = string.IsNullOrEmpty(m.Label) ? m.MatchId : m.Label,
            region = "",
            players = m.Size,
            maxPlayers = m.Size > 0 ? m.Size : 30,
            address = "",
            port = 0,
            isPrivate = isPrivate
        };

        private static LobbyRoom ToRoom(IMatch m, bool isPrivate) => new LobbyRoom
        {
            code = m.Id,
            name = string.IsNullOrEmpty(m.Label) ? m.Id : m.Label,
            region = "",
            players = m.Size,
            maxPlayers = m.Size > 0 ? m.Size : 30,
            address = "",   // ناكاما هي اللي بتوصّل، مفيش عنوان
            port = 0,
            isPrivate = isPrivate
        };

        private static string Flatten(AggregateException e)
        {
            if (e == null) return "?";
            var sb = new System.Text.StringBuilder();
            foreach (var x in e.Flatten().InnerExceptions) sb.Append(x.GetType().Name).Append(": ").Append(x.Message).Append(" | ");
            return sb.ToString();
        }

        private static IEnumerator Await(Task t)
        {
            while (!t.IsCompleted) yield return null;
        }
    }
}

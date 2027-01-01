// FriendsService.cs — نظام الأصدقاء والدعوات كامل، محلي على الجهاز.
// ملف جديد. مابيلمسش أي ملف موجود ومابيعتمدش على أي نظام تاني.
//
// بيحفظ في: {persistentDataPath}/friends.json
// ست عمليات: إضافة · قبول · حجب · رفع الحجب · حذف · حذف الكل
// + دعوة للوبي بـ TTL، وقايمة دعوات جاية، وقبول/رفض.
//
// سطور التحقق: FRIENDS_* و INVITE_*

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Awlamy.BattleRoyale.Social
{
    public sealed class FriendsService : MonoBehaviour
    {
        public const string ST_FRIEND = "friend";
        public const string ST_OUT = "pending_out";
        public const string ST_IN = "pending_in";
        public const string ST_BLOCKED = "blocked";

        [Serializable]
        public sealed class Friend
        {
            public string id;
            public string name;
            public string state;
            public string addedUtc;
        }

        [Serializable]
        public sealed class Invite
        {
            public string id;
            public string from;
            public string to;
            public string party;
            public long createdUnixMs;
            public string state;   // pending / accepted / declined / expired
        }

        [Serializable]
        sealed class SaveFile
        {
            public List<Friend> friends = new List<Friend>();
            public List<Invite> invites = new List<Invite>();
        }

        [Header("قواعد الدعوات")]
        [SerializeField] int _partySize = 4;
        [SerializeField] int _inviteTtlMinutes = 5;
        [SerializeField] int _maxPendingPerPlayer = 10;
        [SerializeField] int _cooldownSeconds = 15;

        public static FriendsService Instance { get; private set; }

        /// <summary>أي تغيير في القايمة أو الدعوات — الشارة والقايمة بيسمعوا هنا.</summary>
        public event Action OnChanged;

        SaveFile _save = new SaveFile();
        string _path;
        long _lastInviteSentMs = -1;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _path = Path.Combine(Application.persistentDataPath, "friends.json");
            Load();
            Debug.Log($"FRIENDS_READY path={_path} count={_save.friends.Count} invites={_save.invites.Count}");
        }

        // ---------- الحفظ ----------

        void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var json = File.ReadAllText(_path);
                var loaded = JsonUtility.FromJson<SaveFile>(json);
                if (loaded != null) _save = loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"FRIENDS_LOAD_FAIL {e.Message}");
            }
        }

        void Save()
        {
            try
            {
                File.WriteAllText(_path, JsonUtility.ToJson(_save, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"FRIENDS_SAVE_FAIL {e.Message}");
            }
            OnChanged?.Invoke();
        }

        // ---------- الست عمليات ----------

        public bool Add(string id, string name = "")
        {
            id = (id ?? "").Trim();
            if (id.Length == 0) { Debug.Log("FRIENDS_ADD reject=empty_id"); return false; }
            var existing = Find(id);
            if (existing != null)
            {
                Debug.Log($"FRIENDS_ADD reject=exists id={id} state={existing.state}");
                return false;
            }
            _save.friends.Add(new Friend
            {
                id = id,
                name = string.IsNullOrEmpty(name) ? id : name,
                state = ST_OUT,
                addedUtc = DateTime.UtcNow.ToString("o")
            });
            Save();
            Debug.Log($"FRIENDS_ADD ok=1 id={id} state={ST_OUT} total={_save.friends.Count}");
            return true;
        }

        public bool Accept(string id)
        {
            var f = Find(id);
            if (f == null) { Debug.Log($"FRIENDS_ACCEPT reject=unknown id={id}"); return false; }
            if (f.state != ST_IN && f.state != ST_OUT)
            {
                Debug.Log($"FRIENDS_ACCEPT reject=state id={id} state={f.state}");
                return false;
            }
            f.state = ST_FRIEND;
            Save();
            Debug.Log($"FRIENDS_ACCEPT ok=1 id={id} state={ST_FRIEND} total={_save.friends.Count}");
            return true;
        }

        public bool Block(string id)
        {
            var f = Find(id);
            if (f == null)
            {
                _save.friends.Add(new Friend { id = id, name = id, state = ST_BLOCKED, addedUtc = DateTime.UtcNow.ToString("o") });
            }
            else
            {
                f.state = ST_BLOCKED;
            }
            Save();
            Debug.Log($"FRIENDS_BLOCK ok=1 id={id} state={ST_BLOCKED} total={_save.friends.Count}");
            return true;
        }

        public bool Unblock(string id)
        {
            var f = Find(id);
            if (f == null || f.state != ST_BLOCKED)
            {
                Debug.Log($"FRIENDS_UNBLOCK reject=not_blocked id={id}");
                return false;
            }
            f.state = ST_FRIEND;
            Save();
            Debug.Log($"FRIENDS_UNBLOCK ok=1 id={id} state={ST_FRIEND}");
            return true;
        }

        public bool Remove(string id)
        {
            var f = Find(id);
            if (f == null) { Debug.Log($"FRIENDS_DELETE reject=unknown id={id}"); return false; }
            _save.friends.Remove(f);
            Save();
            Debug.Log($"FRIENDS_DELETE ok=1 id={id} total={_save.friends.Count}");
            return true;
        }

        public int RemoveAll()
        {
            int n = _save.friends.Count;
            _save.friends.Clear();
            Save();
            Debug.Log($"FRIENDS_DELETE_ALL ok=1 removed={n} total=0");
            return n;
        }

        // ---------- القايمة ----------

        public IReadOnlyList<Friend> All() => _save.friends;

        public List<Friend> ByState(string state)
        {
            var outList = new List<Friend>();
            foreach (var f in _save.friends) if (f.state == state) outList.Add(f);
            return outList;
        }

        public Friend Find(string id)
        {
            foreach (var f in _save.friends) if (f.id == id) return f;
            return null;
        }

        public string StateOf(string id) => Find(id)?.state ?? "";

        public string Summary()
        {
            int friends = 0, outP = 0, inP = 0, blocked = 0;
            foreach (var f in _save.friends)
            {
                switch (f.state)
                {
                    case ST_FRIEND: friends++; break;
                    case ST_OUT: outP++; break;
                    case ST_IN: inP++; break;
                    case ST_BLOCKED: blocked++; break;
                }
            }
            var s = $"friend={friends} out={outP} in={inP} blocked={blocked}";
            Debug.Log($"FRIENDS_STATE total={_save.friends.Count} {s}");
            return s;
        }

        // ---------- الدعوات للوبي ----------

        public int PendingInviteCount(string forPlayer)
        {
            PruneExpired();
            int n = 0;
            foreach (var inv in _save.invites)
                if (inv.to == forPlayer && inv.state == "pending") n++;
            return n;
        }

        // الاسم SendInvite مش Invite: فيه نوع جوّه الكلاس اسمه Invite، وسي شارب بيرفض عضو بنفس اسم نوع (CS0102)
        public string SendInvite(string fromId, string toId, string partyId)
        {
            if (fromId == toId) { Debug.Log("INVITE reject reason=self"); return ""; }
            var target = Find(toId);
            if (target != null && target.state == ST_BLOCKED)
            {
                Debug.Log($"INVITE reject reason=blocked to={toId}");
                return "";
            }
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (_lastInviteSentMs > 0 && (now - _lastInviteSentMs) < _cooldownSeconds * 1000L)
            {
                Debug.Log("INVITE reject reason=cooldown");
                return "";
            }
            if (PendingInviteCount(toId) >= _maxPendingPerPlayer)
            {
                Debug.Log($"INVITE reject reason=inbox_full to={toId}");
                return "";
            }

            var invite = new Invite
            {
                id = "inv" + now,
                from = fromId,
                to = toId,
                party = partyId,
                createdUnixMs = now,
                state = "pending"
            };
            _save.invites.Add(invite);
            _lastInviteSentMs = now;
            Save();
            Debug.Log($"INVITE_SENT id={invite.id} from={fromId} to={toId} party={partyId} ttl_ms={_inviteTtlMinutes * 60000}");
            return invite.id;
        }

        public bool AcceptInvite(string inviteId)
        {
            var inv = FindInvite(inviteId);
            if (inv == null || inv.state != "pending")
            {
                Debug.Log($"INVITE_ACCEPT reject=unknown_or_closed id={inviteId}");
                return false;
            }
            if (IsExpired(inv))
            {
                inv.state = "expired";
                Save();
                Debug.Log($"INVITE_EXPIRED id={inviteId}");
                return false;
            }
            inv.state = "accepted";
            if (Find(inv.from) == null) Add(inv.from);
            var f = Find(inv.from);
            if (f != null) f.state = ST_FRIEND;
            Save();
            Debug.Log($"INVITE_ACCEPT ok=1 id={inviteId} from={inv.from}");
            return true;
        }

        public bool DeclineInvite(string inviteId)
        {
            var inv = FindInvite(inviteId);
            if (inv == null || inv.state != "pending") return false;
            inv.state = "declined";
            Save();
            Debug.Log($"INVITE_DECLINE id={inviteId} to={inv.to}");
            return true;
        }

        public List<Invite> PendingInvitesFor(string player)
        {
            PruneExpired();
            var list = new List<Invite>();
            foreach (var inv in _save.invites)
                if (inv.to == player && inv.state == "pending") list.Add(inv);
            return list;
        }

        Invite FindInvite(string id)
        {
            foreach (var inv in _save.invites) if (inv.id == id) return inv;
            return null;
        }

        bool IsExpired(Invite inv) =>
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - inv.createdUnixMs > _inviteTtlMinutes * 60000L;

        int PruneExpired()
        {
            int n = 0;
            foreach (var inv in _save.invites)
                if (inv.state == "pending" && IsExpired(inv)) { inv.state = "expired"; n++; }
            if (n > 0) Save();
            return n;
        }

        // ---------- هوية اللاعب المحلي ----------

        /// <summary>معرّف اللاعب المحلي. بيرجع اسم الشبكة لو موجود، وإلا معرّف الجهاز.</summary>
        public string LocalPlayerId()
        {
            var p = Mirror.NetworkClient.localPlayer;
            if (p != null) return p.name;
            return SystemInfo.deviceUniqueIdentifier;
        }
    }
}

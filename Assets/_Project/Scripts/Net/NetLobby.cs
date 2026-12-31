// NetLobby.cs — عقد اللوبي بس (أنواع + واجهة)، من غير أي تنفيذ.
// ليه ملف لوحده: فوتون كان بيدّي حاجتين مع بعض — دليل غرف، وريلاي بيعدّي الباكيتات
// ورا NAT. Mirror ماعندهوش ولا واحدة. عشان نختار مزوّد من غير ما نلمس الملفات اللي
// بتستخدم اللوبي، كل الكود بيتكلم مع ILobbyProvider، والتنفيذ يتغيّر لوحده:
//   WorkerLobbyProvider  → HTTP على Cloudflare Worker (دليل بس، مش ريلاي)
//   EosLobbyProvider     → Epic Online Services (دليل + ريلاي P2P، مجاني) — ده اللي اتقرر
//
// مقابل كل دالة هنا في EOS:
//   CreateRoom  → EOS_Lobby_CreateLobby + attributes (code, region, players)
//   FindRoom    → EOS_LobbySearch بفلتر على الـcode، وبعدها EOS_Lobby_JoinLobby
//   ListRooms   → EOS_LobbySearch بفلتر على region و isPrivate = false
//   UpdateRoom  → EOS_Lobby_UpdateLobby (عدد اللاعبين)
//   Leave       → EOS_Lobby_LeaveLobby
//   النقل نفسه  → EOS_P2P (مش من هنا — ده Mirror transport)
// اللي بيستخدم اللوبي مبيعرفش مين اللي تحته.
using System;
using System.Collections;
using System.Collections.Generic;

namespace Awlamy.Net
{
    public struct LobbyRoom
    {
        public string code;       // الكود اللي اللاعب بيكتبه
        public string name;       // اسم الغرفة للعرض
        public string region;     // المنطقة
        public int players;       // عدد اللاعبين دلوقتي
        public int maxPlayers;
        public string address;    // عنوان الاتصال اللي Mirror هيتصل بيه (فاضي لو الريلاي بيختار)
        public int port;
        public bool isPrivate;
    }

    public interface ILobbyProvider
    {
        // اسم الغرفة والمنطقة → غرفة بكود
        IEnumerator CreateRoom(string roomName, string region, bool isPrivate,
                               Action<LobbyRoom> onDone, Action<string> onError);

        // كود → غرفة جاهزة للاتصال (أو فشل واضح: مش موجودة / مقفولة / كاملة)
        IEnumerator FindRoom(string code, Action<LobbyRoom> onDone, Action<string> onError);

        // قايمة الغرف العامة في منطقة
        IEnumerator ListRooms(string region, Action<List<LobbyRoom>> onDone, Action<string> onError);

        // تحديث حالة الغرفة (عدد اللاعبين، جاهزة/شغالة) — على EOS دي EOS_Lobby_UpdateLobby
        IEnumerator UpdateRoom(string code, int players, Action onDone, Action<string> onError);

        // الهوست خرج
        IEnumerator Leave(string code, Action onDone, Action<string> onError);
    }

    public static class NetLobby
    {
        public static ILobbyProvider Provider { get; set; }
        public static bool IsReady => Provider != null;

        public static void Use(ILobbyProvider provider) => Provider = provider;
    }
}

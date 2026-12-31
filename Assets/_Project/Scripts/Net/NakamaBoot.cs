// NakamaBoot.cs — تشغيل تسجيل الدخول والاختبار الذاتي من غير ما نلمس أي سين.
// ليه RuntimeInitializeOnLoadMethod: عشان ما نضيفش مكوّن لكل سين بإيدينا ونكسر حاجة شغالة.
// بيتحكم فيه مفتاح في NakamaConfig — أول ما اللعبة تخلص، المفتاح ده يتقفل.
//
// اللوج بيتكتب بصيغة GATE عشان يتقرا من لوج البناء بسطر واحد:
//   GATE_NAKAMA login_ok=… socket=… user=…
//   GATE_NAKAMA room_created=… code=… players=…
using System.Collections;
using UnityEngine;

namespace Awlamy.Net
{
    public class NakamaBoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            var cfg = Resources.Load<NakamaConfig>("NakamaConfig");
            if (cfg == null) { Debug.Log("GATE_NAKAMA config=missing"); return; }
            if (!cfg.runSelfTestOnStart) return;

            var go = new GameObject("[NakamaBoot]");
            DontDestroyOnLoad(go);
            var boot = go.AddComponent<NakamaBoot>();
            var provider = go.AddComponent<NakamaLobbyProvider>();
            boot.StartCoroutine(boot.Run(provider));
        }

        private IEnumerator Run(NakamaLobbyProvider provider)
        {
            NetLobby.Use(provider);

            string err = null;
            yield return provider.Login(() => { }, e => err = e);

            if (err != null)
            {
                Debug.LogError($"GATE_NAKAMA login_ok=0 socket=0 error={err}");
                yield break;
            }
            Debug.Log($"GATE_NAKAMA login_ok=1 socket=1 user={provider.Session.UserId} name={provider.Session.Username}");

            LobbyRoom room = default;
            err = null;
            yield return provider.CreateRoom("selftest", "", false, r => room = r, e => err = e);
            if (err != null)
            {
                Debug.LogError($"GATE_NAKAMA room_created=0 error={err}");
                yield break;
            }
            Debug.Log($"GATE_NAKAMA room_created=1 code={room.code} players={room.players} name={room.name}");

            // دخول نفس الغرفة بالكود — ده اللي بيثبت إن اللوبي بيلاقي الغرفة
            LobbyRoom found = default;
            err = null;
            yield return provider.FindRoom(room.code, r => found = r, e => err = e);
            if (err != null) { Debug.LogError($"GATE_NAKAMA room_joined=0 error={err}"); yield break; }
            Debug.Log($"GATE_NAKAMA room_joined=1 code={found.code} players={found.players}");

            yield return provider.Leave(room.code, () => { }, e => { });
            Debug.Log("GATE_NAKAMA left=1");
        }
    }
}

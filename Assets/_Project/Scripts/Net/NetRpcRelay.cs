// NetRpcRelay.cs — حامل الرسائل بين الأجهزة، بدل PhotonView اللي كان في السينجلتونات.
// ليه ملف لوحده: Mirror بيطلب [ClientRpc]/[Command] على NetworkBehaviour، وسينجلتونات
// اللعبة بترث SceneSingleton<T> : MonoBehaviour — ومينفعش ترث الاتنين. فبدل ما نغيّر
// وراثة كل السينجلتونات (وده كان هيكسرهم على العميل)، الرسايل كلها بتعدي من هنا:
// السينجلتون بينادي دالة عادية، والملف ده بينزّلها للشبكة من مكان واحد.
//
// لازم يتحط على أوبجكت فيه NetworkIdentity ومتولّد (spawned) في السين، وإلا مفيش RPC.
using Mirror;
using UnityEngine;

namespace Awlamy.Net
{
    public class NetRpcRelay : NetworkBehaviour
    {
        public static NetRpcRelay Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ── تصفية اللاعبين ─────────────────────────────────────────────
        public void SyncElimination(string eliminatedId, int placement, int remaining, string killerId)
        {
            if (isServer) RpcSyncElimination(eliminatedId, placement, remaining, killerId);
        }

        [ClientRpc]
        private void RpcSyncElimination(string eliminatedId, int placement, int remaining, string killerId)
        {
            EliminationManager.Instance?.ApplyElimination(eliminatedId, placement, remaining, killerId);
        }

        public void BroadcastWinner(string winnerId)
        {
            if (isServer) RpcPlayerWon(winnerId);
        }

        [ClientRpc]
        private void RpcPlayerWon(string winnerId)
        {
            EliminationManager.Instance?.ApplyWinner(winnerId);
        }
    }
}

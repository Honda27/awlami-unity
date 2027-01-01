// NetRpcRelay.cs — حامل الرسائل بين الأجهزة، بدل PhotonView اللي كان في السينجلتونات.
// ليه ملف لوحده: Mirror بيطلب [ClientRpc]/[Command] على NetworkBehaviour، وسينجلتونات
// اللعبة بترث SceneSingleton<T> : MonoBehaviour — ومينفعش ترث الاتنين. فبدل ما نغيّر
// وراثة كل السينجلتونات (وده كان هيكسرهم على العميل)، الرسايل كلها بتعدي من هنا:
// السينجلتون بينادي دالة عادية، والملف ده بينزّلها للشبكة من مكان واحد.
//
// الاتجاهين:
//   سيرفر → الكل : [ClientRpc]، بينادى من السيرفر بس.
//   عميل  → سيرفر: [Command(requiresAuthority = false)] — أي عميل يقدر يبعته، وده
//                  بالظبط معنى RpcTarget اللي كان في فوتون لما الرامي مش مالك الهدف.
//
// الهوية في كل الرسايل netId (uint) — واحدة على كل الأجهزة. الأسماء للعرض بس.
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

        // الأوبجكت اللي صاحبه netId، على السيرفر أو على العميل
        private static NetworkIdentity Find(uint netId)
        {
            if (NetworkServer.active && NetworkServer.spawned.TryGetValue(netId, out var s)) return s;
            if (NetworkClient.active && NetworkClient.spawned.TryGetValue(netId, out var c)) return c;
            return null;
        }

        // ── تصفية اللاعبين ─────────────────────────────────────────────
        public void SyncElimination(string eliminatedId, int placement, int remaining, string killerId)
        {
            if (isServer) RpcSyncElimination(eliminatedId, placement, remaining, killerId);
        }

        [ClientRpc]
        private void RpcSyncElimination(string eliminatedId, int placement, int remaining, string killerId)
        {
            Guard.Or(EliminationManager.Instance, "EliminationManager")?.ApplyElimination(eliminatedId, placement, remaining, killerId);
        }

        public void BroadcastWinner(string winnerId)
        {
            if (isServer) RpcPlayerWon(winnerId);
        }

        [ClientRpc]
        private void RpcPlayerWon(string winnerId)
        {
            Guard.Or(EliminationManager.Instance, "EliminationManager")?.ApplyWinner(winnerId);
        }

        // ── عدّاد بداية الماتش ────────────────────────────────────────
        // فوتون كان RpcTarget.AllBuffered — أي داخل متأخر بياخد الرسالة. Mirror مفيهاش
        // buffered، فالداخل المتأخر بيعمل العدّاد بنفسه من LobbyManager.Update.
        public void StartCountdown(double startTime)
        {
            if (isServer) RpcStartCountdown(startTime);
        }

        [ClientRpc]
        private void RpcStartCountdown(double startTime)
        {
            Object.FindObjectOfType<LobbyManager>()?.ApplyCountdown(startTime);
        }

        // ── ضرر اللاعب ──────────────────────────────────────────────────
        // الرامي مش مالك الضحية، فميقدرش يبعت Command على أوبجكتها — بيبعته هنا،
        // والسيرفر هو اللي بيوصّله لكل الأجهزة، والمالك بس هو اللي بيطبّق.
        public void RequestDamage(uint victimNetId, int damage, string attackerId)
        {
            if (isServer) SendTakeDamage(victimNetId, damage, attackerId);
            else CmdRequestDamage(victimNetId, damage, attackerId);
        }

        // الضرر بيخص مالك الضحية بس — فبيروح له لوحده بدل ما يتبعت لكل العملاء
        private void SendTakeDamage(uint victimNetId, int damage, string attackerId)
        {
            if (!isServer) return;
            if (!NetworkServer.spawned.TryGetValue(victimNetId, out var identity)) return;
            if (identity.connectionToClient == null) return;
            TargetTakeDamage(identity.connectionToClient, victimNetId, damage, attackerId);
        }

        [Command(requiresAuthority = false)]
        private void CmdRequestDamage(uint victimNetId, int damage, string attackerId)
        {
            SendTakeDamage(victimNetId, damage, attackerId);
        }

        [TargetRpc]
        private void TargetTakeDamage(NetworkConnectionToClient target, uint victimNetId, int damage, string attackerId)
        {
            var id = Find(victimNetId);
            if (id == null) return;
            var psm = id.GetComponent<PlayerStateMachine>();
            if (psm == null || !psm.isOwned) return;
            psm.ApplyDamage(damage, attackerId);
        }

        public void ReportDeath(uint playerNetId, string killerId)
        {
            if (isServer) RpcPlayerDied(playerNetId, killerId);
            else CmdReportDeath(playerNetId, killerId);
        }

        [Command(requiresAuthority = false)]
        private void CmdReportDeath(uint playerNetId, string killerId)
        {
            RpcPlayerDied(playerNetId, killerId);
        }

        [ClientRpc]
        private void RpcPlayerDied(uint playerNetId, string killerId)
        {
            var id = Find(playerNetId);
            if (id == null) return;
            id.GetComponent<PlayerStateMachine>()?.PlayDeathAnim();

            // السيرفر بس هو اللي بيسجّل التصفية
            if (!isServer) return;
            int placement = MatchManager.Instance.PlayersAlive;
            EliminationManager.Instance.ReportElimination(playerNetId.ToString(), placement, killerId);
        }

        // ── البوتات ─────────────────────────────────────────────────────
        public void RequestBotDamage(uint botNetId, int damage, uint attackerNetId)
        {
            if (isServer) ServerBotDamage(botNetId, damage, attackerNetId);
            else CmdBotDamage(botNetId, damage, attackerNetId);
        }

        [Command(requiresAuthority = false)]
        private void CmdBotDamage(uint botNetId, int damage, uint attackerNetId)
        {
            ServerBotDamage(botNetId, damage, attackerNetId);
        }

        private void ServerBotDamage(uint botNetId, int damage, uint attackerNetId)
        {
            var botId = Find(botNetId);
            if (botId == null) return;
            var bot = botId.GetComponent<BotStateMachine>();
            if (bot == null) return;

            Transform attacker = null;
            var attId = Find(attackerNetId);
            if (attId != null) attacker = attId.transform;

            bot.ServerApplyDamage(damage, attacker);
        }

        public void BotDied(uint botNetId, string killerUserId)
        {
            if (isServer) RpcBotDied(botNetId, killerUserId);
            else CmdBotDied(botNetId, killerUserId);
        }

        [Command(requiresAuthority = false)]
        private void CmdBotDied(uint botNetId, string killerUserId)
        {
            RpcBotDied(botNetId, killerUserId);
        }

        [ClientRpc]
        private void RpcBotDied(uint botNetId, string killerUserId)
        {
            var id = Find(botNetId);
            if (id == null) return;
            id.GetComponent<BotStateMachine>()?.ApplyBotDied(killerUserId);
        }
    }
}

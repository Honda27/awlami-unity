using Mirror;
using UnityEngine;

namespace Awlamy.BattleRoyale.Downed
{
    /// <summary>
    /// Mirror adapter for the downed/revive module.
    /// State travels in SyncVars (so a late joiner gets the current state on spawn);
    /// one-shot events travel in ClientRpcs. The server is the only authority.
    /// </summary>
    [RequireComponent(typeof(DownedReviveController))]
    public sealed class MirrorDownedAdapter : NetworkBehaviour, IDownedNetworkAdapter
    {
        [SyncVar(hook = nameof(HookDowned))]
        bool _netDowned;

        [SyncVar]
        float _netBleedOut;

        [SyncVar(hook = nameof(HookProgress))]
        float _netProgress01;

        DownedReviveController _controller;
        ITeamMember _team;
        bool _wantsToRevive;

        public bool IsAuthority => isServer;

        void Awake()
        {
            _controller = GetComponent<DownedReviveController>();
            _team = GetComponent<ITeamMember>();
            _controller.Adapter = this;
            _controller.CountReviversInRange = CountReviversInRange;
        }

        // ---------- client intent ----------

        public void RequestDamage(float amount)
        {
            if (isServer) _controller.ApplyDamage(amount);
            else CmdDamage(amount);
        }

        public void SetReviving(bool active)
        {
            _wantsToRevive = active;
            CmdSetReviving(active);
        }

        [Command]
        void CmdDamage(float amount) => _controller.ApplyDamage(amount);

        [Command]
        void CmdSetReviving(bool active) => _wantsToRevive = active;

        // ---------- authority -> clients ----------

        public void BroadcastDowned(bool isDowned, float bleedOutRemaining)
        {
            if (!isServer) return;
            _netDowned = isDowned;
            _netBleedOut = bleedOutRemaining;
        }

        public void BroadcastReviveProgress(float progress01)
        {
            if (!isServer) return;
            _netProgress01 = progress01;
        }

        public void BroadcastRevived(float health)
        {
            if (!isServer) return;
            _netDowned = false;
            _netProgress01 = 0f;
            RpcRevived(health);
        }

        public void BroadcastDied()
        {
            if (!isServer) return;
            _netDowned = false;
            _netProgress01 = 0f;
            RpcDied();
        }

        void HookDowned(bool oldValue, bool newValue) =>
            _controller.ApplyRemoteDowned(newValue, _netBleedOut);

        void HookProgress(float oldValue, float newValue) =>
            _controller.ApplyRemoteReviveProgress(newValue);

        [ClientRpc]
        void RpcRevived(float health) => _controller.ApplyRemoteRevived(health);

        [ClientRpc]
        void RpcDied() => _controller.ApplyRemoteDied();

        // ---------- server: who is reviving this player ----------

        int CountReviversInRange(Vector3 position, float range)
        {
            if (!isServer) return 0;

            int count = 0;
            float sqrRange = range * range;

            foreach (var identity in NetworkServer.spawned.Values)
            {
                if (identity == null || identity.netId == netId) continue;
                if ((identity.transform.position - position).sqrMagnitude > sqrRange) continue;

                var adapter = identity.GetComponent<MirrorDownedAdapter>();
                if (adapter == null || !adapter._wantsToRevive) continue;

                if (_team != null)
                {
                    var otherTeam = identity.GetComponent<ITeamMember>();
                    if (otherTeam == null || otherTeam.TeamId != _team.TeamId) continue;
                }

                count++;
            }

            return count;
        }
    }
}

using System;
using UnityEngine;

namespace Awlamy.BattleRoyale.Downed
{
    /// <summary>
    /// Unity glue for DownedState. Attach next to the player health component.
    /// Zero third-party dependencies: netcode comes in through IDownedNetworkAdapter.
    /// </summary>
    public sealed class DownedReviveController : MonoBehaviour
    {
        [Header("Tuning")]
        [SerializeField] float _maxHealth = 150f;   // ١-١: رقم واحد مع PlayerHealth._maxHealth
        [SerializeField] float _bleedOutSeconds = 60f;
        [SerializeField] float _reviveSeconds = 6f;
        [SerializeField] float _reviveRangeMeters = 4f;

        [Header("Wiring")]
        [Tooltip("Counts teammates in range holding the revive input. Set by the game.")]
        public Func<Vector3, float, int> CountReviversInRange;

        public IDownedNetworkAdapter Adapter { get; set; }
        public DownedState State { get; private set; }

        /// <summary>Fired on every machine when the local view should change (HUD, animation, ragdoll).</summary>
        public event Action<DownedState> OnStateChanged;

        void Awake()
        {
            State = new DownedState(_maxHealth)
            {
                BleedOutSeconds = _bleedOutSeconds,
                ReviveSeconds = _reviveSeconds,
                ReviveRangeMeters = _reviveRangeMeters,
            };
            State.OnDowned += HandleDowned;
            State.OnRevived += HandleRevived;
            State.OnDied += HandleDied;
            State.OnProgressChanged += HandleProgress;
        }

        void Update()
        {
            if (Adapter == null || !Adapter.IsAuthority || !State.IsDowned) return;
            int revivers = CountReviversInRange != null
                ? CountReviversInRange(transform.position, _reviveRangeMeters)
                : 0;
            State.Tick(Time.deltaTime, revivers);
        }

        /// <summary>Route all damage through here instead of touching health directly.</summary>
        public void ApplyDamage(float amount)
        {
            if (Adapter != null && !Adapter.IsAuthority) return;
            State.TakeDamage(amount);
            OnStateChanged?.Invoke(State);
        }

        void HandleDowned()
        {
            Adapter?.BroadcastDowned(true, State.BleedOutRemaining);
            OnStateChanged?.Invoke(State);
        }

        void HandleProgress(float progress01)
        {
            Adapter?.BroadcastReviveProgress(progress01);
            OnStateChanged?.Invoke(State);
        }

        void HandleRevived()
        {
            Adapter?.BroadcastRevived(State.Health);
            OnStateChanged?.Invoke(State);
        }

        void HandleDied()
        {
            Adapter?.BroadcastDied();
            OnStateChanged?.Invoke(State);
        }

        // ---- network -> client view: call these from the netcode adapter's receive path ----
        public void ApplyRemoteDowned(bool isDowned, float bleedOutRemaining)
        {
            if (isDowned) State.ApplyDowned(bleedOutRemaining);
            OnStateChanged?.Invoke(State);
        }

        public void ApplyRemoteReviveProgress(float progress01)
        {
            State.ApplyProgress(progress01);
            OnStateChanged?.Invoke(State);
        }

        /// <summary>ريبايف بإعلان مكافأة — وحدة ZoneCoins.</summary>
        public void RequestAdRevive()
        {
            Awlamy.Ads.AdsController.ShowRewarded("ZoneCoins", () =>
            {
                // كولباك الإعلان مش دليل — السيرفر هو اللي بيقول آه ولا لأ
                Awlamy.Economy.ServerWallet.ClaimAdRevive(null, (ok, err) =>
                {
                    if (!ok) { Debug.Log("REVIVE_AD_DENIED :: " + err); return; }
                    State.ForceRevive();
                    OnStateChanged?.Invoke(State);
                    Debug.Log("REVIVE_AD_OK");
                });
            });
        }

        public void ApplyRemoteRevived(float health)
        {
            State.ApplyRevived(health);
            OnStateChanged?.Invoke(State);
        }

        public void ApplyRemoteDied()
        {
            State.TakeDamage(State.MaxHealth * 10f);
            OnStateChanged?.Invoke(State);
        }
    }
}

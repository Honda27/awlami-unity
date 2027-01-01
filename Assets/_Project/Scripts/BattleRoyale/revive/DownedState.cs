using System;

namespace Awlamy.BattleRoyale.Downed
{
    /// <summary>
    /// Engine-agnostic downed / revive state machine. No UnityEngine, no netcode dependency.
    /// Deterministic: the same inputs always give the same state, so the server and a client
    /// can run it side by side and compare.
    /// </summary>
    public sealed class DownedState
    {
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public bool IsDowned { get; private set; }
        public bool IsDead { get; private set; }

        public float BleedOutSeconds { get; set; } = 60f;
        public float ReviveSeconds { get; set; } = 6f;
        public float ReviveRangeMeters { get; set; } = 4f;
        public float ReviveHealthFraction { get; set; } = 0.3f;
        public float DamageBleedOutFactor { get; set; } = 0.5f;
        public int MaxSimultaneousRevivers { get; set; } = 2;
        public float TwoReviverSpeedMultiplier { get; set; } = 1.5f;
        public float ProgressDecayPerSecond { get; set; } = 0.5f;

        public float BleedOutRemaining { get; private set; }
        public float ReviveProgress { get; private set; }

        public event Action OnDowned;
        public event Action OnRevived;
        public event Action OnDied;
        public event Action<float> OnProgressChanged;

        public DownedState(float maxHealth = 100f)
        {
            if (maxHealth <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            MaxHealth = maxHealth;
            Health = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            if (IsDowned)
            {
                // damage on a downed player accelerates the bleed-out
                BleedOutRemaining -= amount * DamageBleedOutFactor;
                if (BleedOutRemaining <= 0f) Die();
                return;
            }

            Health -= amount;
            if (Health <= 0f)
            {
                Health = 0f;
                EnterDowned();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || IsDowned || amount <= 0f) return;
            Health = Math.Min(MaxHealth, Health + amount);
        }

        /// <summary>
        /// Advance the state. Call on the authority only (server / master client).
        /// reviversInRange = number of teammates currently holding the revive input in range.
        /// </summary>
        public void Tick(float deltaTime, int reviversInRange)
        {
            if (IsDead || !IsDowned || deltaTime <= 0f) return;

            int revivers = Math.Max(0, Math.Min(reviversInRange, MaxSimultaneousRevivers));

            if (revivers > 0)
            {
                float speed = revivers >= 2 ? TwoReviverSpeedMultiplier : 1f;
                ReviveProgress += deltaTime * speed;
            }
            else if (ReviveProgress > 0f)
            {
                ReviveProgress -= deltaTime * ProgressDecayPerSecond;
                if (ReviveProgress < 0f) ReviveProgress = 0f;
            }

            // bleed-out keeps running until a revive finishes, so reviving is a race
            BleedOutRemaining -= deltaTime;

            OnProgressChanged?.Invoke(Progress01);

            // epsilon: 60 x 0.1f of float accumulation lands on 5.99999, not 6.0
            if (ReviveProgress + 1e-4f >= ReviveSeconds)
            {
                Revive();
                return;
            }

            if (BleedOutRemaining <= 1e-4f) Die();
        }

        public float Progress01 => ReviveSeconds <= 0f ? 1f : Math.Min(1f, ReviveProgress / ReviveSeconds);

        public void ForceDown() { if (!IsDead && !IsDowned) EnterDowned(); }

        public void ForceRevive() { if (IsDowned && !IsDead) Revive(); }

        // ── تطبيق حالة جاية من الشبكة: البارامترات بتتحط فعلاً، مش بتتجاهل ──
        public void ApplyDowned(float bleedOutRemaining)
        {
            if (IsDead) return;
            if (!IsDowned) EnterDowned();
            if (bleedOutRemaining > 0f) BleedOutRemaining = Math.Min(bleedOutRemaining, BleedOutSeconds);
        }

        public void ApplyProgress(float progress01)
        {
            if (!IsDowned || IsDead) return;
            ReviveProgress = Math.Max(0f, Math.Min(1f, progress01)) * ReviveSeconds;
            OnProgressChanged?.Invoke(Progress01);
        }

        public void ApplyRevived(float health)
        {
            if (IsDead) return;
            if (IsDowned) Revive();
            if (health > 0f) Health = Math.Min(health, MaxHealth);
        }

        void EnterDowned()
        {
            IsDowned = true;
            ReviveProgress = 0f;
            BleedOutRemaining = BleedOutSeconds;
            OnDowned?.Invoke();
            OnProgressChanged?.Invoke(0f);
        }

        void Revive()
        {
            IsDowned = false;
            ReviveProgress = 0f;
            BleedOutRemaining = 0f;
            Health = MaxHealth * ReviveHealthFraction;
            OnRevived?.Invoke();
            OnProgressChanged?.Invoke(0f);
        }

        void Die()
        {
            IsDowned = false;
            IsDead = true;
            Health = 0f;
            ReviveProgress = 0f;
            OnDied?.Invoke();
        }

        public void Reset()
        {
            IsDowned = false;
            IsDead = false;
            Health = MaxHealth;
            ReviveProgress = 0f;
            BleedOutRemaining = 0f;
        }
    }
}

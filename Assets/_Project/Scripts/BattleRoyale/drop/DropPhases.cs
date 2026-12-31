using System;

namespace Awlamy.BattleRoyale.Drop
{
    public enum DropPhase { InPlane, Freefall, Parachute, Landed }

    /// <summary>
    /// Pure phase machine for the battle-royale entry: plane -> jump -> freefall -> parachute -> land.
    /// The parachute opens on its own at the minimum altitude, so a player who never presses the key
    /// still lands. No UnityEngine.
    /// </summary>
    public sealed class DropPhases
    {
        readonly float _autoOpenAltitude;
        readonly float _maxFreefallSeconds;

        public DropPhase Phase { get; private set; } = DropPhase.InPlane;
        public float FreefallTime { get; private set; }
        public float FallDistance { get; private set; }

        public DropPhases(float autoOpenAltitude = 120f, float maxFreefallSeconds = 45f)
        {
            if (autoOpenAltitude <= 0f) throw new ArgumentOutOfRangeException(nameof(autoOpenAltitude));
            _autoOpenAltitude = autoOpenAltitude;
            _maxFreefallSeconds = maxFreefallSeconds;
        }

        public event Action<DropPhase> OnPhaseChanged;

        public bool Jump()
        {
            if (Phase != DropPhase.InPlane) return false;
            SetPhase(DropPhase.Freefall);
            return true;
        }

        /// <summary>Advance one frame. altitude = metres above ground.</summary>
        public void Tick(float deltaTime, float altitude, float fallSpeed)
        {
            if (Phase == DropPhase.Landed || deltaTime <= 0f) return;

            if (Phase == DropPhase.Freefall)
            {
                FreefallTime += deltaTime;
                FallDistance += Math.Max(0f, fallSpeed) * deltaTime;

                if (altitude <= _autoOpenAltitude || FreefallTime >= _maxFreefallSeconds)
                    SetPhase(DropPhase.Parachute);
            }
            else if (Phase == DropPhase.Parachute)
            {
                FallDistance += Math.Max(0f, fallSpeed) * deltaTime;
                if (altitude <= 0.5f) SetPhase(DropPhase.Landed);
            }
        }

        /// <summary>Force the canopy open early (player pressed the key).</summary>
        public bool OpenParachuteEarly()
        {
            if (Phase != DropPhase.Freefall) return false;
            SetPhase(DropPhase.Parachute);
            return true;
        }

        public void Reset()
        {
            Phase = DropPhase.InPlane;
            FreefallTime = 0f;
            FallDistance = 0f;
        }

        void SetPhase(DropPhase next)
        {
            if (Phase == next) return;
            Phase = next;
            OnPhaseChanged?.Invoke(next);
        }
    }
}

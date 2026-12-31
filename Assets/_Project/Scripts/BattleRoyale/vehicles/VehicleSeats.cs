using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Vehicles
{
    /// <summary>
    /// Pure seat logic for a vehicle: who sits where, one driver, no double entry,
    /// and an exit rule that stops players jumping out at speed. No UnityEngine.
    /// </summary>
    public sealed class VehicleSeats
    {
        readonly string[] _occupants;

        public VehicleSeats(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _occupants = new string[capacity];
        }

        public int Capacity => _occupants.Length;
        public int Occupied { get { int n = 0; foreach (var o in _occupants) if (!string.IsNullOrEmpty(o)) n++; return n; } }
        public bool IsEmpty => Occupied == 0;
        public bool IsFull => Occupied == Capacity;

        public string OccupantAt(int seat) =>
            seat >= 0 && seat < _occupants.Length ? _occupants[seat] : null;

        public bool IsDriver(string playerId) =>
            !string.IsNullOrEmpty(playerId) && _occupants[0] == playerId;

        /// <summary>Seat the player. Returns -1 when there is no room or they are already inside.</summary>
        public int Enter(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return -1;
            if (SeatOf(playerId) >= 0) return -1;

            for (int i = 0; i < _occupants.Length; i++)
            {
                if (!string.IsNullOrEmpty(_occupants[i])) continue;
                _occupants[i] = playerId;
                return i;
            }
            return -1;
        }

        /// <summary>Exit is refused above maxExitSpeed (no bailing out at 90 km/h).</summary>
        public bool TryExit(string playerId, float speedKph, float maxExitSpeedKph)
        {
            int seat = SeatOf(playerId);
            if (seat < 0) return false;
            if (speedKph > maxExitSpeedKph) return false;
            _occupants[seat] = null;
            return true;
        }

        /// <summary>Force remove (death, disconnect, vehicle destroyed).</summary>
        public bool Remove(string playerId)
        {
            int seat = SeatOf(playerId);
            if (seat < 0) return false;
            _occupants[seat] = null;
            return true;
        }

        public int SeatOf(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return -1;
            for (int i = 0; i < _occupants.Length; i++)
                if (_occupants[i] == playerId) return i;
            return -1;
        }
    }
}

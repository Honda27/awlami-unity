using UnityEngine;
using VehicleBehaviour;   // WheelVehicle عايش في النيم سبيس ده

namespace Awlamy.BattleRoyale.Vehicles
{
    /// <summary>
    /// Glue between VehicleSeats, the vendored VehicleBehaviour.WheelVehicle, and the game's input.
    /// Server-authoritative: the server owns the seat table, the owner sends driving input.
    /// </summary>
    public sealed class VehicleSeatController : MonoBehaviour
    {
        [SerializeField] int _capacity = 4;
        [SerializeField] float _maxExitSpeedKph = 15f;
        [SerializeField] WheelVehicle _vehicle;

        VehicleSeats _seats;

        public VehicleSeats Seats => _seats ?? (_seats = new VehicleSeats(_capacity));
        public bool IsAuthority { get; set; }

        public bool RequestEnter(string playerId)
        {
            if (!IsAuthority) return false;
            int seat = Seats.Enter(playerId);
            return seat >= 0;
        }

        public bool RequestExit(string playerId)
        {
            if (!IsAuthority) return false;
            float speed = _vehicle != null ? _vehicle.Speed : 0f;
            return Seats.TryExit(playerId, speed, _maxExitSpeedKph);
        }

        /// <summary>Driver input, applied only by the player sitting in seat 0.</summary>
        public void ApplyDriverInput(string playerId, float throttle, float steering, bool handbrake, bool boost)
        {
            if (_vehicle == null) return;
            if (!Seats.IsDriver(playerId)) return;

            _vehicle.Throttle = Mathf.Clamp(throttle, -1f, 1f);
            _vehicle.Steering = Mathf.Clamp(steering, -1f, 1f);
            _vehicle.Handbrake = handbrake;
            if (boost) _vehicle.Boost = Mathf.Clamp01(_vehicle.Boost + Time.deltaTime);
        }

        /// <summary>Mobile input from Zone-Zero's MobileInputHandler, mapped onto the driver seat.</summary>
        public void ApplyMobileInput(string playerId, Vector2 move, bool handbrake)
        {
            ApplyDriverInput(playerId, move.y, move.x, handbrake, false);
        }
    }
}

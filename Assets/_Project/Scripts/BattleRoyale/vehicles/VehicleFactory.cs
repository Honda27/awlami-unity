using UnityEngine;
using VehicleBehaviour;   // WheelVehicle عايش في النيم سبيس ده

namespace Awlamy.BattleRoyale.Vehicles
{
    /// <summary>
    /// Builds a drivable vehicle at runtime from a body + four wheel transforms:
    /// rigidbody, wheel colliders, WheelVehicle (the vendored Saarg controller) and the seat table.
    /// The editor menu calls the same method so what ships is what we tested.
    /// </summary>
    public static class VehicleFactory
    {
        public static GameObject Build(GameObject body, Transform[] wheels, VehicleBlueprint blueprint, int layer = 0)
        {
            if (body == null) { Debug.LogError("[VehicleFactory] no body"); return null; }
            if (blueprint == null) blueprint = new VehicleBlueprint();

            var error = blueprint.Validate();
            if (error != BlueprintError.None)
            {
                Debug.LogError($"[VehicleFactory] blueprint rejected: {error}");
                return null;
            }
            if (wheels == null || wheels.Length != 4)
            {
                Debug.LogError("[VehicleFactory] need exactly four wheel transforms");
                return null;
            }

            var rb = body.GetComponent<Rigidbody>();
            if (rb == null) rb = body.AddComponent<Rigidbody>();
            rb.mass = blueprint.Mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                if (wheel == null) { Debug.LogError($"[VehicleFactory] wheel {i} missing"); return null; }

                var collider = wheel.GetComponent<WheelCollider>();
                if (collider == null) collider = wheel.gameObject.AddComponent<WheelCollider>();
                collider.radius = 0.4f;
                collider.mass = 25f;
            }

            var controller = body.GetComponent<WheelVehicle>();
            if (controller == null) controller = body.AddComponent<WheelVehicle>();

            var seats = body.GetComponent<VehicleSeatController>();
            if (seats == null) seats = body.AddComponent<VehicleSeatController>();

            body.layer = layer;
            return body;
        }
    }
}

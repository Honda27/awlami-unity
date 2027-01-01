#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Awlamy.BattleRoyale.Vehicles.EditorTools
{
    /// <summary>
    /// Select the vehicle body in the hierarchy, name its four wheel pivots Wheel_FL/FR/RL/RR,
    /// then run this menu item: it builds the drivable vehicle in place.
    /// </summary>
    public static class VehicleSetupMenu
    {
        [MenuItem("Awlamy/Battle Royale/Make Selected Object a Vehicle")]
        public static void MakeVehicle()
        {
            var body = Selection.activeGameObject;
            if (body == null)
            {
                Debug.LogError("Select the vehicle body first.");
                return;
            }

            var wheels = new[]
            {
                body.transform.Find("Wheel_FL"),
                body.transform.Find("Wheel_FR"),
                body.transform.Find("Wheel_RL"),
                body.transform.Find("Wheel_RR"),
            };

            var blueprint = new VehicleBlueprint { Id = body.name, Mass = 1500f, Wheels = 4, Seats = 4, HasBody = true };
            var built = VehicleFactory.Build(body, wheels, blueprint);

            if (built != null)
            {
                Undo.RegisterCreatedObjectUndo(built, "Make Vehicle");
                EditorUtility.SetDirty(built);
                Debug.Log($"[VehicleSetup] '{built.name}' is now a 4-seat vehicle.");
            }
        }
    }
}
#endif

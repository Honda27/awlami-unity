using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Vehicles
{
    public enum BlueprintError { None, NoBody, NoWheels, WrongWheelCount, BadMass, NoSeats, SeatOutOfRange }

    /// <summary>
    /// Pure validation of a vehicle before anything is built: a body, four wheels, a sane mass and
    /// at least one seat. Keeps the editor builder from creating a broken prefab.
    /// </summary>
    public sealed class VehicleBlueprint
    {
        public string Id;
        public float Mass = 1500f;
        public int Wheels = 4;
        public int Seats = 4;
        public bool HasBody = true;

        public BlueprintError Validate()
        {
            if (!HasBody) return BlueprintError.NoBody;
            if (Wheels == 0) return BlueprintError.NoWheels;
            if (Wheels != 4) return BlueprintError.WrongWheelCount;
            if (Mass < 300f || Mass > 8000f) return BlueprintError.BadMass;
            if (Seats <= 0) return BlueprintError.NoSeats;
            if (Seats > 8) return BlueprintError.SeatOutOfRange;
            return BlueprintError.None;
        }
    }
}

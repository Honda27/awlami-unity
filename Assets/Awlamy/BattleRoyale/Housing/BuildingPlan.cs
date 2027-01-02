// BuildingPlan.cs — تخطيط المبنى بالرياضيات بس، بدون UnityEngine.
//
// نفس المنطق اللي في Tests/building_plan_test.py بالحرف. الاختبار هو البوابة:
// لو الرقمين اختلفوا، البوابة بتفشل. البوابة بترفض كمان أي نوع أوضه + ممره
// أكبر من مساحة الدور (اللي حصل في المستودع أول مرة: ٣٨٨٫٨ م² في دور ٢١٦ م²).
//
// سطور التحقق: BUILDING type=<key> floors=<n> rooms=<n> doors=<n> floor_m2=<n> used_m2=<n> ok=<bool>

using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Housing
{
    public static class BuildingPlan
    {
        public const float CorridorW = 1.6f;
        public const float WallT = 0.24f;
        public const float DoorW = 0.9f;
        public const float DoorH = 2.1f;
        public const float FloorH = 3.0f;

        public sealed class Spec
        {
            public string Key;
            public string Arabic;
            public float W, D;
            public int Floors;
            public float RoomDepth;
            public int RoomsPerFloor;

            public Spec(string key, string ar, float w, float d, int floors, float roomDepth, int perFloor)
            {
                Key = key; Arabic = ar; W = w; D = d; Floors = floors;
                RoomDepth = roomDepth; RoomsPerFloor = perFloor;
            }
        }

        public sealed class Room
        {
            public int Index;
            public int Floor;
            public float X, Z, W, D;
            public readonly List<int> Doors = new List<int>();   // -1 = الممر
            public float Area => W * D;
        }

        public sealed class Plan
        {
            public Spec Spec;
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<float> FloorArea = new List<float>();
            public float UsedOnFloor0;
            public bool Fits;
            public int DoorCount;
        }

        public static readonly Spec[] Types =
        {
            new Spec("residential", "سكني",   9f,  7f,  2, 2.6f, 3),
            new Spec("school",      "مدرسة", 24f, 12f,  1, 4.0f, 12),
            new Spec("hospital",    "مستشفى",20f, 14f,  3, 5.0f, 8),
            new Spec("warehouse",   "مستودع",18f, 12f,  1, 5.0f, 2),
            new Spec("market",      "سوق",   16f, 10f,  1, 3.5f, 8),
            new Spec("mosque",      "جامع",  14f, 12f,  1, 4.0f, 2),
        };

        public static Spec GetSpec(string key)
        {
            foreach (var t in Types)
                if (string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        public static Plan Build(Spec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            var plan = new Plan { Spec = spec };

            bool alongX = spec.W >= spec.D;
            float length = alongX ? spec.W : spec.D;
            int side = Math.Max(1, spec.RoomsPerFloor / 2);
            int other = spec.RoomsPerFloor - side;
            var counts = other > 0 ? new[] { side, other } : new[] { side };

            int idx = 0;
            for (int f = 0; f < spec.Floors; f++)
            {
                float pos = 0f;
                for (int ci = 0; ci < counts.Length; ci++)
                {
                    int cnt = counts[ci];
                    if (cnt <= 0) continue;
                    float rw = length / cnt;
                    for (int k = 0; k < cnt; k++)
                    {
                        float x, z, w, d;
                        if (alongX)
                        {
                            x = pos + k * rw;
                            z = ci == 0 ? 0f : spec.D - spec.RoomDepth;
                            w = rw; d = spec.RoomDepth;
                        }
                        else
                        {
                            z = pos + k * rw;
                            x = ci == 0 ? 0f : spec.W - spec.RoomDepth;
                            w = spec.RoomDepth; d = rw;
                        }
                        var r = new Room
                        {
                            Index = idx++,
                            Floor = f,
                            X = Round(x), Z = Round(z),
                            W = Round(w), D = Round(d)
                        };
                        r.Doors.Add(-1);   // باب على الممر
                        plan.Rooms.Add(r);
                    }
                }
                plan.FloorArea.Add(Round(spec.W * spec.D));
            }

            float corridorArea = CorridorW * (spec.W >= spec.D ? spec.W : spec.D);
            float used = corridorArea;
            foreach (var r in plan.Rooms)
            {
                if (r.Floor != 0) continue;
                used += r.Area;
                plan.DoorCount += r.Doors.Count;
            }
            plan.UsedOnFloor0 = Round(used);
            plan.Fits = used <= plan.FloorArea[0] + 1e-4f;
            return plan;
        }

        static float Round(float v) => (float)Math.Round(v, 3);

        /// <summary>كل أوضة ليها باب، وكل الأوض بتفتح على الممر ⇒ كلها موصّلة من الباب الرئيسي.</summary>
        public static bool AllReachable(Plan plan)
        {
            if (plan == null || plan.Rooms.Count == 0) return false;
            foreach (var r in plan.Rooms)
                if (!r.Doors.Contains(-1)) return false;
            return true;
        }
    }
}

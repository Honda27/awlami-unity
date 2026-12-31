using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Maps
{
    public struct SpawnPoint
    {
        public float X;
        public float Z;
        public SpawnPoint(float x, float z) { X = x; Z = z; }
    }

    /// <summary>
    /// Plans spawn points for a battle-royale map without Unity: a jittered grid inside the playable
    /// bounds, with a minimum separation and a deterministic seed, so 100 players never spawn on top
    /// of each other. The editor baker writes the result into the scene.
    /// </summary>
    public static class SpawnPointPlanner
    {
        public static List<SpawnPoint> Plan(float width, float depth, int count, float minSeparation, int seed = 1)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (width <= 0f || depth <= 0f) throw new ArgumentOutOfRangeException(nameof(width));

            var rng = new Random(seed);
            var points = new List<SpawnPoint>(count);
            float minSqr = minSeparation * minSeparation;

            // grid size that can hold count points with the requested separation
            int cols = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(count * (width / depth))));
            int rows = Math.Max(1, (int)Math.Ceiling((float)count / cols));

            float cellW = width / cols;
            float cellD = depth / rows;

            int attempts = 0;
            int maxAttempts = count * 200;

            while (points.Count < count && attempts++ < maxAttempts)
            {
                int cell = points.Count % (cols * rows);
                int cx = cell % cols;
                int cy = cell / cols;

                float x = -width * 0.5f + cellW * (cx + 0.5f) + ((float)rng.NextDouble() - 0.5f) * cellW * 0.6f;
                float z = -depth * 0.5f + cellD * (cy + 0.5f) + ((float)rng.NextDouble() - 0.5f) * cellD * 0.6f;

                if (TooClose(points, x, z, minSqr)) continue;
                points.Add(new SpawnPoint(x, z));
            }

            if (points.Count < count)
                throw new InvalidOperationException($"planner could only place {points.Count}/{count} points; widen the map or lower minSeparation");

            return points;
        }

        static bool TooClose(List<SpawnPoint> points, float x, float z, float minSqr)
        {
            for (int i = 0; i < points.Count; i++)
            {
                float dx = points[i].X - x;
                float dz = points[i].Z - z;
                if (dx * dx + dz * dz < minSqr) return true;
            }
            return false;
        }
    }
}

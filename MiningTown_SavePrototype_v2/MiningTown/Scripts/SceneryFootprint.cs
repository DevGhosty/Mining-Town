using System;
using System.Collections.Generic;

namespace MiningTown
{
    internal readonly struct SceneryFootprint
    {
        private readonly float centerX, centerZ, halfWidth, halfDepth;

        public SceneryFootprint(float x, float z, float halfWidth, float halfDepth)
        {
            centerX = x;
            centerZ = z;
            this.halfWidth = halfWidth;
            this.halfDepth = halfDepth;
        }

        private float DistanceFromCenter(float x, float z)
        {
            return Math.Max(Math.Abs(x - centerX) / halfWidth, Math.Abs(z - centerZ) / halfDepth);
        }

        public static bool BlocksStep(IReadOnlyList<SceneryFootprint> footprints,
            float fromX, float fromZ, float toX, float toZ)
        {
            for (int i = 0; i < footprints.Count; i++)
            {
                SceneryFootprint footprint = footprints[i];
                float destination = footprint.DistanceFromCenter(toX, toZ);
                // Older saves can place the player inside a newly solid prop. Let them walk out.
                if (destination < 1f && destination < footprint.DistanceFromCenter(fromX, fromZ))
                {
                    return true;
                }
            }
            return false;
        }

        public bool Contains(float x, float z)
        {
            return DistanceFromCenter(x, z) < 1f;
        }
    }
}

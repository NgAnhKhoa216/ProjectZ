using System;

namespace ProjectZ.Core
{
    /// <summary>How far away someone is for an attacker who can stand lower or higher.</summary>
    public static class Reach
    {
        /// <summary>About the same height.</summary>
        private const float SameLevel = 0.5f;

        /// <summary>As high as arms get, which is more than any crate or car and less than a roof.</summary>
        private const float ArmHeight = 2.1f;

        // It cannot walk closer to someone on a car than the side of the car, so it leans over.
        private const float Lean = 0.6f;

        /// <summary>Each metre out of reach counts this much, so that a roof is out of reach for all.</summary>
        private const float HeightFactor = 3f;

        /// <param name="horizontal">Distance on the ground.</param>
        /// <param name="height">Difference in height, up or down.</param>
        public static float Distance(float horizontal, float height)
        {
            height = Math.Abs(height);
            if (height <= SameLevel) return horizontal;
            return height <= ArmHeight
                ? Math.Max(0f, horizontal - Lean)
                : horizontal + (height - ArmHeight) * HeightFactor;
        }
    }
}

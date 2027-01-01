using System;

namespace ProjectZ.Core
{
    /// <summary>What somebody sees: everything ahead, and behind the back only what is right there.</summary>
    public static class ViewCone
    {
        /// <summary>To each side, in degrees. Up to the first it is clear, and from the second on dark.</summary>
        public const float ClearAngle = 62f, DarkAngle = 82f;

        /// <summary>In metres around the body. Up to the first it is clear on all sides.</summary>
        public const float ClearReach = 1.7f, DarkReach = 3.4f;

        /// <summary>Returns from 0 for nothing to 1 for everything.</summary>
        /// <param name="degrees">Between the direction of the face and the place, from 0 to 180.</param>
        /// <param name="metres">To the place.</param>
        public static float At(float degrees, float metres)
        {
            float ahead = Fade((DarkAngle - degrees) / (DarkAngle - ClearAngle));
            return Math.Max(ahead, Fade((DarkReach - metres) / (DarkReach - ClearReach)));
        }

        private static float Fade(float share)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            return share * share * (3f - 2f * share);
        }
    }
}

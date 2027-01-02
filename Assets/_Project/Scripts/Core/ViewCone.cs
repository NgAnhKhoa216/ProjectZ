using System;

namespace ProjectZ.Core
{
    /// <summary>What somebody sees: everything ahead, and only a blur behind the back.</summary>
    public static class ViewCone
    {
        /// <summary>To each side, in degrees. Up to the first it is clear, and from the second on a blur.</summary>
        public const float ClearAngle = 76f, DarkAngle = 79f;

        /// <summary>Metres around the own feet, which are always seen. Hardly more than the shoes.</summary>
        public const float Feet = 0.3f;

        /// <summary>A zombie this near is felt, even behind the back.</summary>
        public const float Touch = 0.9f;

        /// <summary>Returns from 0 for nothing to 1 for everything.</summary>
        /// <param name="degrees">Between the direction of the face and the place, from 0 to 180.</param>
        public static float At(float degrees)
        {
            float share = Math.Max(0f, Math.Min(1f, (DarkAngle - degrees) / (DarkAngle - ClearAngle)));
            return share * share * (3f - 2f * share);
        }
    }
}

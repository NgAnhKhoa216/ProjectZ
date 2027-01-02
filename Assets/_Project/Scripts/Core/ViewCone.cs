using System;

namespace ProjectZ.Core
{
    /// <summary>What somebody sees: everything ahead, and only a blur behind the back.</summary>
    public static class ViewCone
    {
        /// <summary>To each side, in degrees: by day, in the light of the own torch, and at night without one.</summary>
        public const float ByDay = 77f, WithTorch = 44f, InTheDark = 58f;

        /// <summary>Degrees from clear to blurred.</summary>
        public const float Edge = 3f;

        /// <summary>Metres around the own feet, which are always seen. Hardly more than the shoes.</summary>
        public const float Feet = 0.3f;

        /// <summary>A zombie this near is felt, even behind the back.</summary>
        public const float Touch = 0.9f;

        /// <summary>The eyes get used to the light of the torch, so that the sides are lost.</summary>
        /// <param name="daylight">From 0 at night to 1.</param>
        /// <param name="hasTorch">Whether the torch is on.</param>
        /// <returns>Degrees to each side in which everything is clear.</returns>
        public static float AngleAt(float daylight, bool hasTorch)
        {
            float night = hasTorch ? WithTorch : InTheDark;
            return night + (ByDay - night) * Math.Max(0f, Math.Min(1f, daylight));
        }

        /// <summary>Returns from 0 for nothing to 1 for everything.</summary>
        /// <param name="degrees">Between the direction of the face and the place, from 0 to 180.</param>
        /// <param name="clear">See AngleAt.</param>
        public static float At(float degrees, float clear)
        {
            float share = Math.Max(0f, Math.Min(1f, (clear + Edge - degrees) / Edge));
            return share * share * (3f - 2f * share);
        }
    }
}

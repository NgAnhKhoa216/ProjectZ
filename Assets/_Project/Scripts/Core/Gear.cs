using System;

namespace ProjectZ.Core
{
    /// <summary>Protection that somebody wears. The bits are used in messages and saved games.</summary>
    [Flags]
    public enum Gear : byte
    {
        None = 0,
        Vest = 1,
        Helmet = 2
    }

    /// <summary>What protection does.</summary>
    public static class Armor
    {
        private const float VestFactor = 0.75f;
        private const float HelmetFactor = 0.9f;

        /// <summary>The part of a hit that still gets through.</summary>
        public static float DamageFactor(Gear worn) =>
            ((worn & Gear.Vest) != 0 ? VestFactor : 1f) * ((worn & Gear.Helmet) != 0 ? HelmetFactor : 1f);

        /// <summary>Whether a part of the body is protected, where nothing worse than a scratch gets through.</summary>
        public static bool Covers(Gear worn, BodyPart part) => part == BodyPart.Head
            ? (worn & Gear.Helmet) != 0
            : (part == BodyPart.Chest || part == BodyPart.Stomach) && (worn & Gear.Vest) != 0;
    }
}

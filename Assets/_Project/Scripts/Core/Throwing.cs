using System;

namespace ProjectZ.Core
{
    /// <summary>What a thrown item does where it lands.</summary>
    public enum ThrowKind : byte
    {
        None,

        /// <summary>Lies there until its fuse has burnt down.</summary>
        Grenade,

        /// <summary>Breaks, and the ground burns.</summary>
        Molotov,

        /// <summary>Breaks, and a poisonous cloud stays for a while.</summary>
        Gas
    }

    /// <summary>The flight of a thrown item, and how much an explosion hurts. The same on every computer.</summary>
    public static class Throwing
    {
        public const float Range = 14f;

        /// <summary>From the start of the movement until it leaves the hand.</summary>
        public const float ReleaseSeconds = 0.24f;

        /// <summary>Until the next one can be thrown.</summary>
        public const float RestSeconds = 0.7f;

        private const float Gravity = 9.81f;

        /// <summary>How long it flies over this many metres.</summary>
        public static float Seconds(float distance) => 0.42f + Math.Max(0f, distance) * 0.045f;

        /// <summary>Height on the way, for a part of the flight from 0 to 1.</summary>
        public static float Height(float share, float from, float to, float seconds) =>
            from + (to - from) * share + 0.5f * Gravity * seconds * seconds * share * (1f - share);

        /// <summary>What to multiply a throw with that would go further than an arm can throw.</summary>
        public static float Shorten(float distance) => distance <= Range ? 1f : Range / distance;

        /// <summary>The part of the damage at a distance from an explosion: all of it close by, less towards the edge, and nothing outside.</summary>
        public static float Falloff(float distance, float radius)
        {
            const float full = 0.25f, atEdge = 0.15f;
            if (distance > radius) return 0f;
            float share = Math.Max(0f, (distance / radius - full) / (1f - full));
            return 1f - share * (1f - atEdge);
        }
    }
}

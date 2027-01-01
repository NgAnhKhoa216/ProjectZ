using System;

namespace ProjectZ.Core
{
    /// <summary>One moment of a zombie that falls through a window.</summary>
    public struct DivePose
    {
        /// <summary>Part of the way from one side of the wall to the other, for the hips.</summary>
        public float Forward;

        /// <summary>Of the hips above the floor, in metres.</summary>
        public float Height;

        /// <summary>Degrees that the body tips over. 90 lies on the belly.</summary>
        public float Pitch;

        /// <summary>Progress of getting up from 0 to 1.</summary>
        public float Rise;
    }

    /// <summary>Head first over the sill, flat on the face, and up again. Until it stands it can do nothing.</summary>
    public static class WindowDive
    {
        public const float Seconds = 4.2f;

        /// <summary>When the next one can follow it.</summary>
        public const float WindowFreeAt = 2f;
        private const float RisesAt = 0.54f, Hip = 0.9f;

        // Time, part of the way, height of the hips, and tilt.
        private static readonly float[][] Falls =
        {
            new[] { 0f, 0f, 0.9f, 0f }, new[] { 0.16f, 0.32f, 0.92f, 26f }, new[] { 0.28f, 0.44f, 1.13f, 72f }, new[] { 0.37f, 0.6f, 0.98f, 112f },
            new[] { 0.45f, 0.84f, 0.36f, 124f }, new[] { 0.5f, 0.97f, 0.16f, 92f }, new[] { RisesAt, 1f, 0.14f, 90f }
        };

        /// <param name="share">Time from 0 to 1.</param>
        public static DivePose At(float share)
        {
            if (share < RisesAt) return new DivePose { Forward = Keys.At(Falls, share, 1), Height = Keys.At(Falls, share, 2), Pitch = Keys.At(Falls, share, 3) };
            float rise = Math.Min(1f, (share - RisesAt) / (1f - RisesAt));
            (float pitch, float height, float _) = GettingUp.Root(false, rise);
            return new DivePose { Forward = 1f, Height = height + Hip * (float)Math.Cos(pitch * Math.PI / 180), Pitch = pitch, Rise = Math.Max(0.001f, rise) };
        }
    }
}

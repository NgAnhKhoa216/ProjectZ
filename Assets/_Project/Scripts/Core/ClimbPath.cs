using System;

namespace ProjectZ.Core
{
    /// <summary>The way over an edge or onto it, without a sudden stop anywhere.</summary>
    public static class ClimbPath
    {
        /// <summary>Returns the part of the way forward, from 0 to 1, and the height.</summary>
        /// <param name="share">Time from 0 to 1.</param>
        /// <param name="from">Height at the start.</param>
        /// <param name="top">Height of the edge.</param>
        /// <param name="to">Height at the end. The same as the top to stay up there.</param>
        public static (float Forward, float Height) At(float share, float from, float top, float to)
        {
            // Onto something it first goes up along the wall. Over something, one movement leads into the next one.
            bool stays = to >= top;
            float up = stays ? Smooth((share - 0.1f) / 0.6f) : Smooth(share / 0.5f), down = Smooth((share - 0.5f) / 0.5f);
            return (stays ? Smooth((share - 0.45f) / 0.5f) : Smooth((share - 0.14f) / 0.72f), from + (top - from) * up + (to - top) * down);
        }

        private static float Smooth(float share)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            return share * share * (3f - 2f * share);
        }
    }
}

using System;

namespace ProjectZ.Core
{
    /// <summary>The way up a ladder on a wall and onto the roof. Backwards it is the way down.</summary>
    public static class LadderPath
    {
        /// <summary>Until here the body holds on to the rungs, as a part of the time.</summary>
        public const float OnRungs = 0.84f;
        private const float SecondsPerMetre = 1.05f, SecondsAtTheEnds = 0.9f;

        public static float SecondsFor(float height) => SecondsAtTheEnds + height * SecondsPerMetre;

        /// <param name="share">Time from 0 to 1.</param>
        /// <param name="away">Metres between the wall and the body on the ladder.</param>
        /// <param name="onto">Metres from the wall to where it ends on the roof.</param>
        /// <returns>Metres from the wall, positive on the roof, and the part of the height.</returns>
        public static (float FromWall, float Height) At(float share, float away, float onto)
        {
            float up = Math.Max(0f, Math.Min(1f, (share - 0.06f) / (0.88f - 0.06f)));
            // At the same speed most of the time, and slower at both ends.
            up = up * 0.7f + 0.3f * Smooth(up);
            return (-away + (away + onto) * Smooth((share - OnRungs) / (1f - OnRungs)), up);
        }

        private static float Smooth(float share)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            return share * share * (3f - 2f * share);
        }
    }
}

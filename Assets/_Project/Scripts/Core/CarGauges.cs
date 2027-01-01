using System;

namespace ProjectZ.Core
{
    /// <summary>What a dashboard shows of an engine. The cars themselves know no gears.</summary>
    public static class CarGauges
    {
        /// <summary>The gear as it is written on the display: R, N, or a number.</summary>
        /// <param name="speedShare">Part of the highest speed, below 0 backward.</param>
        /// <param name="gears">How many it has.</param>
        public static string Gear(float speedShare, int gears)
        {
            const float standing = 0.02f;
            if (Math.Abs(speedShare) < standing) return "N";
            return speedShare < 0f ? "R" : (GearAt(speedShare, gears) + 1).ToString();
        }

        /// <summary>From 0 for an engine that is off to 1 for the end of the scale.</summary>
        public static float Revs(float speedShare, int gears, bool isRunning)
        {
            const float idle = 0.12f, afterShift = 0.4f, beforeShift = 0.84f;
            if (!isRunning) return 0f;
            speedShare = Math.Min(1f, Math.Abs(speedShare));
            int gear = GearAt(speedShare, gears);
            // Low again after every change into the next gear.
            float low = gear == 0 ? idle : afterShift;
            return low + (beforeShift - low) * (speedShare * gears - gear);
        }

        private static int GearAt(float share, int gears) => Math.Min(gears - 1, (int)(Math.Max(0f, share) * gears));
    }
}

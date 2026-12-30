using System;
using System.Collections.Generic;

namespace ProjectZ.Core
{
    /// <summary>Summaries of how long frames took.</summary>
    public static class FrameStats
    {
        public static float Average(IReadOnlyList<float> values)
        {
            double sum = 0;
            foreach (float value in values) sum += value;
            return values.Count == 0 ? 0f : (float)(sum / values.Count);
        }

        /// <summary>The value that this share of all values, from 0 to 1, does not go above.</summary>
        public static float Percentile(IReadOnlyList<float> values, float share)
        {
            if (values.Count == 0) return 0f;
            var sorted = new List<float>(values);
            sorted.Sort();
            // Unity calculates with more digits, and 0.99 of 100 would be a little more than 99. The cast cuts them off.
            int index = (int)Math.Ceiling((float)(share * sorted.Count)) - 1;
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, index))];
        }
    }
}

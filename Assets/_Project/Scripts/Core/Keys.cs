using System;

namespace ProjectZ.Core
{
    /// <summary>A table of poses in time. Every row begins with its time, from 0 to 1.</summary>
    internal static class Keys
    {
        /// <summary>A curve through all keys, so that the body never stops in between.</summary>
        public static float At(float[][] keys, float share, int column)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            int i = 0;
            while (i < keys.Length - 2 && share > keys[i + 1][0]) i++;
            float length = keys[i + 1][0] - keys[i][0], s = (share - keys[i][0]) / length;
            float a = keys[i][column], b = keys[i + 1][column];
            float s2 = s * s, s3 = s2 * s;
            return a + (b - a) * (3f * s2 - 2f * s3) + length * (Slope(i) * (s3 - 2f * s2 + s) + Slope(i + 1) * (s3 - s2));

            float Slope(int key)
            {
                if (key == 0 || key == keys.Length - 1) return 0f;
                float before = (keys[key][column] - keys[key - 1][column]) / (keys[key][0] - keys[key - 1][0]);
                float after = (keys[key + 1][column] - keys[key][column]) / (keys[key + 1][0] - keys[key][0]);
                // Where it turns around, it does not swing beyond.
                return before * after <= 0f ? 0f : 2f * before * after / (before + after);
            }
        }
    }
}

using System;

namespace ProjectZ.Core
{
    /// <summary>
    /// From lying on the ground to standing: from the belly over hands and knees and one knee, and from the
    /// back over sitting and a squat. The feet end where the figure stands.
    /// </summary>
    public static class GettingUp
    {
        public const float Seconds = 3.4f;

        /// <summary>How far the figure is behind the place where it will stand, while it still lies there.</summary>
        public const float BackOnBelly = 0.9f, BackOnBack = -0.45f;
        private const float Hip = 0.9f;

        // Time, tilt of the body, height and place of the hips, chest and head from there, and then in degrees from
        // hanging down, positive to the back: left thigh and shin, right ones, left upper arm and forearm, right ones.
        private static readonly float[][] Belly =
        {
            new[] { 0f, 90f, 0.14f, 0f, 0f, 0f, 90f, 90f, 90f, 90f, 0f, 0f, 0f, 0f },
            new[] { 0.24f, 74f, 0.31f, -0.05f, -8f, -24f, 58f, 92f, 56f, 92f, 38f, -26f, 34f, -28f },
            new[] { 0.46f, 74f, 0.525f, -0.15f, 0f, -34f, 6f, 92f, 0f, 90f, 6f, 0f, 2f, -4f },
            new[] { 0.57f, 58f, 0.53f, -0.21f, 2f, -30f, 7f, 90f, -56f, 64f, 4f, -8f, 10f, -22f },
            new[] { 0.68f, 40f, 0.53f, -0.26f, 4f, -24f, 8f, 88f, -86f, 2f, 0f, -18f, 20f, -44f },
            new[] { 0.86f, 26f, 0.76f, -0.08f, 4f, -14f, -4f, 48f, -44f, 17f, 6f, -18f, 10f, -24f },
            new[] { 1f, 0f, 0.9f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f }
        };

        private static readonly float[][] Back =
        {
            new[] { 0f, -90f, 0.14f, -0.45f, 0f, 0f, -90f, -90f, -90f, -90f, 0f, 0f, 0f, 0f },
            new[] { 0.24f, -48f, 0.13f, -0.45f, 8f, 20f, -110f, -52f, -96f, -84f, 28f, -34f, 34f, -30f },
            new[] { 0.45f, -8f, 0.13f, -0.44f, 14f, 6f, -135f, -22f, -128f, -30f, 24f, 14f, -40f, -62f },
            new[] { 0.67f, 36f, 0.33f, -0.29f, 6f, -26f, -110f, 5f, -108f, -3f, -46f, -66f, -10f, -40f },
            new[] { 0.85f, 28f, 0.69f, -0.13f, 4f, -18f, -62f, 27f, -65f, 18f, 8f, -34f, 12f, -34f },
            new[] { 1f, 0f, 0.9f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f }
        };

        /// <summary>Where the whole figure is, as a tilt in degrees, and metres above the ground and behind its place.</summary>
        public static (float Pitch, float Height, float Back) Root(bool isOnBack, float share)
        {
            float pitch = At(isOnBack, share, 1), turn = pitch * (float)Math.PI / 180f;
            return (pitch, At(isOnBack, share, 2) - Hip * (float)Math.Cos(turn), Hip * (float)Math.Sin(turn) - At(isOnBack, share, 3));
        }

        /// <param name="pose">Holds the pose of standing, and gets the new one.</param>
        /// <param name="lying">The angles while it lay there.</param>
        /// <param name="isOnBack">Otherwise it lay on the belly.</param>
        /// <param name="share">From 0 to 1.</param>
        public static void Pose(BodyPose pose, float[] lying, bool isOnBack, float share)
        {
            float[][] keys = isOnBack ? Back : Belly;
            float last = keys[keys.Length - 2][0];
            float from = 1f - Smooth(share / keys[1][0]), to = Smooth((share - last) / (1f - last));
            float tilt = At(isOnBack, share, 1), chest = tilt + At(isOnBack, share, 4);
            Set(Bone.Hips, 0f, 0f);
            Set(Bone.Chest, chest - tilt, 0f);
            Set(Bone.Head, At(isOnBack, share, 5), 0f);
            Limb(Bone.LegL, Bone.ShinL, 6, tilt, -5f);
            Limb(Bone.LegR, Bone.ShinR, 8, tilt, 5f);
            Limb(Bone.ArmL, Bone.ForearmL, 10, chest, -9f);
            Limb(Bone.ArmR, Bone.ForearmR, 12, chest, 9f);
            pose.HipsDrop *= to;

            void Limb(Bone upper, Bone lower, int column, float parent, float side)
            {
                float angle = At(isOnBack, share, column);
                Set(upper, angle - parent, side);
                Set(lower, At(isOnBack, share, column + 1) - angle, 0f);
            }

            // Between the first and the last key only the table counts.
            void Set(Bone bone, float x, float z)
            {
                int at = (int)bone * 3;
                for (int i = 0; i < 3; i++)
                {
                    float own = i == 0 ? x : i == 2 ? z : 0f;
                    pose.Angles[at + i] = own * (1f - from - to) + lying[at + i] * from + pose.Angles[at + i] * to;
                }
            }
        }

        /// <summary>A curve through all keys, so that the body never stops in between.</summary>
        private static float At(bool isOnBack, float share, int column)
        {
            float[][] keys = isOnBack ? Back : Belly;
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

        private static float Smooth(float share)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            return share * share * (3f - 2f * share);
        }
    }
}

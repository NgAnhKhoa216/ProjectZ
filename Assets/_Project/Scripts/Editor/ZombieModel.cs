using ProjectZ.Core;

namespace ProjectZ.Editor
{
    public enum ZombieLook
    {
        Man,
        Woman,
        Suit,
        Worker,
        Cop,
        Medic,
        Hoodie,
        Screamer,
        Stalker,
        Brute,
        Bloated,
        Lurker
    }

    /// <summary>The dead. They share the joints of <see cref="Human"/>, so all of them move the same way.</summary>
    public sealed partial class BodyModel
    {
        /// <summary>Skin, clothes and wounds. In their palettes Detail is the colour of the eyes, teeth, helmets and badges.</summary>
        public static BodyModel Zombie(ZombieLook look)
        {
            bool isBrute = look == ZombieLook.Brute, isBloated = look == ZombieLook.Bloated;
            bool isThin = look == ZombieLook.Stalker || look == ZombieLook.Screamer || look == ZombieLook.Lurker;
            bool hasSkirt = look == ZombieLook.Woman, hasCoat = look == ZombieLook.Medic || look == ZombieLook.Suit;
            float width = isBrute ? 1.45f : isBloated ? 1.25f : isThin ? 0.86f : look == ZombieLook.Woman ? 0.9f : 1f;
            BodyModel model = Skeleton(width);
            float side = 0.215f * width, legSide = 0.095f * width;

            // Hips and a hollow belly, which the shirt no longer covers.
            model.Box(Bone.Hips, hasSkirt ? Dye.Shirt : Dye.Trousers, 0f, 0.83f, 0f, 0.32f * width, 0.17f, 0.21f, (0.01f, 0.01f));
            model.Box(Bone.Chest, Dye.Skin, 0f, 0.98f, 0f, 0.27f * width, 0.16f, 0.17f, (-0.02f, -0.01f));
            model.Box(Bone.Chest, Dye.Shirt, 0f, 1.12f, 0.005f, 0.32f * width, 0.2f, 0.215f, (-0.04f * width, -0.015f));
            model.Box(Bone.Chest, Dye.Shirt, 0f, 1.3f, 0f, 0.4f * width, 0.16f, 0.245f, (0.1f, 0.06f));
            // Rags of the shirt hang down unevenly all around.
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * 0.1f * width, z = i < 3 ? 0.1f : -0.1f, length = 0.06f + 0.05f * (i * 7 % 4);
                model.Box(Bone.Chest, Dye.Shirt, x, 1.13f - length, z, 0.075f * width, length, 0.015f, (0.012f, 0f));
            }

            AddWounds(model, width, isBloated);
            AddZombieHead(model, look);
            if (hasSkirt) model.Box(Bone.Hips, Dye.Shirt, 0f, 0.56f, 0f, 0.42f, 0.3f, 0.32f, (0.05f, 0.05f));
            if (hasCoat)
            {
                // Open in front.
                foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Hips, Dye.Shirt, s * 0.13f, 0.6f, -0.02f, 0.12f, 0.4f, 0.27f, (0.015f, 0.02f));
                model.Box(Bone.Hips, Dye.Shirt, 0f, 0.62f, -0.13f, 0.24f, 0.38f, 0.04f);
            }

            foreach (float left in new[] { -1f, 1f }) AddLimbs(model, look, left, left * side, left * legSide, width);
            switch (look)
            {
                case ZombieLook.Suit:
                    model.Box(Bone.Chest, Dye.Hair, 0f, 1.17f, 0.118f, 0.1f, 0.25f, 0.012f);
                    model.Box(Bone.Chest, Dye.Blood, 0.012f, 1.06f, 0.128f, 0.045f, 0.34f, 0.012f, (0.01f, 0f));
                    break;
                case ZombieLook.Worker:
                    foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Chest, Dye.Detail, s * 0.1f, 1.12f, 0f, 0.045f, 0.325f, 0.255f);
                    model.Box(Bone.Chest, Dye.Detail, 0f, 1.16f, 0f, 0.36f, 0.045f, 0.25f);
                    break;
                case ZombieLook.Cop:
                    model.Box(Bone.Chest, Dye.Detail, -0.09f, 1.3f, 0.12f, 0.05f, 0.055f, 0.015f, (0.012f, 0f));
                    model.Box(Bone.Hips, Dye.Dark, 0f, 0.96f, 0f, 0.35f, 0.06f, 0.235f);
                    model.Box(Bone.Hips, Dye.Dark, 0.185f, 0.82f, 0.02f, 0.05f, 0.16f, 0.09f);
                    model.Box(Bone.Hips, Dye.Dark, -0.18f, 0.86f, 0.03f, 0.05f, 0.1f, 0.06f);
                    break;
                case ZombieLook.Medic:
                    model.Box(Bone.Chest, Dye.Blood, -0.09f, 1.27f, 0.122f, 0.08f, 0.026f, 0.012f);
                    model.Box(Bone.Chest, Dye.Blood, -0.09f, 1.243f, 0.122f, 0.026f, 0.08f, 0.012f);
                    break;
                case ZombieLook.Lurker:
                    // Torn black cloth that hangs over the back and shoulders.
                    model.Box(Bone.Chest, Dye.Shirt, 0f, 1.36f, -0.03f, 0.44f, 0.12f, 0.26f, (0.08f, 0.05f));
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i - 3) * 0.062f, length = 0.5f + 0.09f * (i * 5 % 4);
                        model.Box(Bone.Chest, i % 2 == 0 ? Dye.Shirt : Dye.Hair, x, 1.42f - length, -0.15f - 0.012f * (i % 2), 0.066f, length, 0.018f, (0.012f, 0f));
                    }

                    foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Chest, Dye.Hair, s * 0.2f, 0.98f, -0.04f, 0.02f, 0.42f, 0.15f, (0f, 0.03f));
                    break;
                case ZombieLook.Bloated:
                    model.Blob(Bone.Chest, Dye.Skin, 0f, 1.1f, 0.11f, 0.33f, 0.31f, 3);
                    // Boils that are about to burst.
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = i * 0.75f - 3f;
                        model.Blob(Bone.Chest, i % 3 == 0 ? Dye.Blood : Dye.Detail, (float)System.Math.Sin(turn) * 0.27f, 0.98f + i % 4 * 0.09f,
                            0.12f + (float)System.Math.Cos(turn) * 0.26f, 0.05f + i % 3 * 0.018f, 0.05f, i);
                    }

                    break;
                case ZombieLook.Brute:
                    // Muscles that burst out of the shirt, and bones out of the back.
                    foreach (float s in new[] { -1f, 1f }) model.Blob(Bone.Chest, Dye.Skin, s * 0.25f, 1.42f, -0.02f, 0.17f, 0.14f, s < 0f ? 1 : 2);
                    model.Blob(Bone.Chest, Dye.Skin, 0f, 1.4f, -0.12f, 0.2f, 0.15f, 5);
                    for (int i = 0; i < 4; i++)
                    {
                        model.Box(Bone.Chest, Dye.Detail, (i % 2 == 0 ? -1f : 1f) * 0.05f, 1.12f + i * 0.1f, -0.24f, 0.045f, 0.13f, 0.05f, (0.018f, 0.018f));
                    }

                    break;
            }

            return model;

            void AddWounds(BodyModel body, float wide, bool isRound)
            {
                // Torn open on the right side: a dark hole with ribs in it, and what hangs out of the belly.
                float front = isRound ? 0.02f : 0.085f;
                body.Box(Bone.Chest, Dye.Blood, 0.075f * wide, 1.1f, front, 0.15f * wide, 0.2f, 0.06f);
                body.Box(Bone.Chest, Dye.Dark, 0.075f * wide, 1.12f, front + 0.006f, 0.115f * wide, 0.16f, 0.06f);
                for (int i = 0; i < 4; i++)
                {
                    body.Box(Bone.Chest, Dye.Detail, 0.078f * wide, 1.13f + i * 0.038f, front + 0.014f, (0.12f - i * 0.012f) * wide, 0.014f, 0.062f);
                }

                body.Box(Bone.Chest, Dye.Blood, -0.03f, 0.9f, 0.085f, 0.06f, 0.16f, 0.05f, (0.01f, 0.01f));
                body.Box(Bone.Chest, Dye.Blood, 0.035f, 0.94f, 0.09f, 0.05f, 0.11f, 0.05f, (0.008f, 0.01f));
                body.Box(Bone.Chest, Dye.Blood, -0.12f * wide, 1.22f, 0.02f, 0.1f, 0.12f, 0.225f, (0.03f, 0f));
                body.Box(Bone.Chest, Dye.Blood, 0.05f, 1.2f, -0.105f, 0.16f * wide, 0.15f, 0.03f, (0.04f, 0f));
            }
        }

        private static void AddZombieHead(BodyModel model, ZombieLook look)
        {
            bool isScreaming = look == ZombieLook.Screamer;
            // Pushed forward on a thin neck.
            const float z = 0.045f;
            model.Box(Bone.Chest, Dye.Skin, 0f, 1.43f, 0.015f, 0.085f, 0.1f, 0.09f, (0f, -0.005f));
            model.Box(Bone.Chest, Dye.Blood, 0.03f, 1.44f, 0.03f, 0.04f, 0.07f, 0.075f);
            model.Box(Bone.Head, Dye.Skin, 0f, 1.6f, z - 0.01f, 0.185f, 0.16f, 0.2f, (0.022f, 0.024f));
            model.Box(Bone.Head, Dye.Skin, 0f, 1.565f, z + 0.02f, 0.15f, 0.045f, 0.15f, (-0.012f, -0.01f));
            // A heavy brow over deep holes, with eyes that catch the light.
            model.Box(Bone.Head, Dye.Skin, 0f, 1.672f, z + 0.09f, 0.165f, 0.024f, 0.035f, (0.01f, 0.008f));
            foreach (float side in new[] { -1f, 1f })
            {
                model.Box(Bone.Head, Dye.Dark, side * 0.043f, 1.63f, z + 0.083f, 0.056f, 0.044f, 0.014f);
                model.Box(Bone.Head, Dye.Detail, side * 0.043f, 1.643f, z + 0.088f, 0.021f, 0.019f, 0.014f);
                // Hollow cheeks.
                model.Box(Bone.Head, Dye.Dark, side * 0.077f, 1.568f, z + 0.045f, 0.012f, 0.034f, 0.055f);
            }

            model.Box(Bone.Head, Dye.Dark, 0f, 1.598f, z + 0.088f, 0.026f, 0.03f, 0.014f);
            // The jaw hangs open, with teeth above and below.
            float open = isScreaming ? 0.1f : 0.055f;
            model.Box(Bone.Head, Dye.Blood, 0f, 1.57f - open, z + 0.03f, 0.1f, open + 0.02f, 0.105f);
            model.Box(Bone.Head, Dye.Dark, 0f, 1.572f - open, z + 0.04f, 0.075f, open + 0.005f, 0.1f);
            model.Box(Bone.Head, Dye.Skin, 0f, 1.535f - open, z + 0.032f, 0.13f, 0.036f, 0.13f, (-0.006f, -0.006f));
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.021f;
                if (i != 1) model.Box(Bone.Head, Dye.Detail, x, 1.554f, z + 0.088f, 0.013f, 0.021f, 0.012f, (-0.002f, 0f));
                if (i != 3) model.Box(Bone.Head, Dye.Detail, x, 1.57f - open, z + 0.088f, 0.013f, 0.019f, 0.012f, (0.004f, 0f));
            }

            // Blood around the mouth and down the chin.
            model.Box(Bone.Head, Dye.Blood, 0.02f, 1.52f - open, z + 0.095f, 0.075f, 0.05f, 0.012f, (0.012f, 0f));
            model.Box(Bone.Head, Dye.Blood, -0.055f, 1.56f, z + 0.078f, 0.036f, 0.045f, 0.03f);
            switch (look)
            {
                case ZombieLook.Woman:
                case ZombieLook.Screamer:
                    model.Box(Bone.Head, Dye.Hair, 0f, 1.7f, z - 0.015f, 0.215f, 0.085f, 0.225f, (0.035f, 0.04f));
                    model.Box(Bone.Head, Dye.Hair, 0f, 1.34f, z - 0.115f, 0.2f, 0.38f, 0.05f, (-0.01f, 0f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        model.Box(Bone.Head, Dye.Hair, side * 0.1f, side < 0f ? 1.36f : 1.46f, z + 0.015f, 0.03f, side < 0f ? 0.36f : 0.26f, 0.12f, (0f, -0.02f));
                    }

                    break;
                case ZombieLook.Worker:
                    model.Box(Bone.Head, Dye.Detail, 0f, 1.715f, z - 0.01f, 0.235f, 0.1f, 0.255f, (0.05f, 0.055f));
                    model.Box(Bone.Head, Dye.Detail, 0f, 1.712f, z + 0.05f, 0.21f, 0.016f, 0.25f);
                    model.Box(Bone.Head, Dye.Blood, 0.075f, 1.73f, z + 0.03f, 0.07f, 0.06f, 0.12f, (0.02f, 0.03f));
                    break;
                case ZombieLook.Cop:
                    model.Box(Bone.Head, Dye.Shirt, 0f, 1.72f, z - 0.01f, 0.22f, 0.06f, 0.235f, (-0.018f, -0.018f));
                    model.Box(Bone.Head, Dye.Dark, 0f, 1.712f, z + 0.12f, 0.18f, 0.014f, 0.09f, (0.02f, 0f));
                    model.Box(Bone.Head, Dye.Detail, 0f, 1.735f, z + 0.11f, 0.035f, 0.035f, 0.012f);
                    break;
                case ZombieLook.Lurker:
                case ZombieLook.Hoodie:
                    model.Box(Bone.Head, Dye.Shirt, 0f, 1.7f, z - 0.03f, 0.24f, 0.085f, 0.25f, (0.05f, 0.05f));
                    model.Box(Bone.Head, Dye.Shirt, 0f, 1.5f, z - 0.115f, 0.23f, 0.22f, 0.07f);
                    foreach (float side in new[] { -1f, 1f }) model.Box(Bone.Head, Dye.Shirt, side * 0.108f, 1.52f, z - 0.03f, 0.028f, 0.2f, 0.2f);
                    break;
                case ZombieLook.Brute:
                case ZombieLook.Bloated:
                case ZombieLook.Stalker:
                    // Bald, and the skull shows.
                    model.Box(Bone.Head, Dye.Blood, 0.045f, 1.74f, z - 0.01f, 0.085f, 0.024f, 0.12f, (0.01f, 0.02f));
                    model.Box(Bone.Head, Dye.Detail, 0.048f, 1.747f, z - 0.01f, 0.05f, 0.022f, 0.08f, (0.01f, 0.015f));
                    break;
                default:
                    // What is left of the hair, with a hole in it.
                    model.Box(Bone.Head, Dye.Hair, -0.035f, 1.72f, z - 0.02f, 0.13f, 0.06f, 0.205f, (0.025f, 0.03f));
                    model.Box(Bone.Head, Dye.Hair, 0.07f, 1.69f, z - 0.07f, 0.06f, 0.07f, 0.1f, (0.01f, 0.02f));
                    model.Box(Bone.Head, Dye.Hair, 0f, 1.6f, z - 0.105f, 0.17f, 0.12f, 0.03f);
                    model.Box(Bone.Head, Dye.Blood, 0.06f, 1.735f, z + 0.03f, 0.06f, 0.025f, 0.09f, (0.01f, 0.02f));
                    break;
            }
        }

        private static void AddLimbs(BodyModel model, ZombieLook look, float left, float x, float legX, float width)
        {
            const float hip = 0.9f, thigh = 0.43f, shin = 0.47f, elbow = 1.13f;
            bool isLeft = left < 0f;
            Bone arm = isLeft ? Bone.ArmL : Bone.ArmR, forearm = isLeft ? Bone.ForearmL : Bone.ForearmR;
            Bone leg = isLeft ? Bone.LegL : Bone.LegR, lower = isLeft ? Bone.ShinL : Bone.ShinR;
            // The right arm of a brute has grown out of all proportion.
            bool isGiant = look == ZombieLook.Brute && !isLeft;
            float thick = 0.095f * (0.6f + 0.4f * width) * (isGiant ? 1.75f : look == ZombieLook.Brute ? 1.25f : 1f);
            bool isBare = look == ZombieLook.Brute || look == ZombieLook.Bloated || (isLeft && look != ZombieLook.Suit);
            model.Box(arm, look == ZombieLook.Brute ? Dye.Skin : Dye.Shirt, x, elbow - 0.01f, 0f, thick, 0.32f, thick + 0.01f, (-0.012f, -0.012f));
            if (isBare)
            {
                // The sleeve ends in rags.
                model.Box(arm, Dye.Skin, x, elbow - 0.03f, 0f, thick * 0.88f, 0.14f, thick * 0.9f);
                model.Box(arm, Dye.Blood, x, elbow + 0.07f, 0f, thick * 1.04f, 0.05f, thick * 1.05f, (0.012f, 0.012f));
            }

            model.Box(forearm, isBare ? Dye.Skin : Dye.Shirt, x, 0.94f, 0f, thick * 0.8f, 0.21f, thick * 0.85f, (-0.008f, -0.008f));
            if (isLeft) model.Box(forearm, Dye.Detail, x - left * thick * 0.3f, 0.97f, thick * 0.2f, thick * 0.32f, 0.12f, thick * 0.36f);
            // Hands that have been in somebody.
            model.Box(forearm, Dye.Blood, x, 0.85f, 0.005f, thick * 0.72f, 0.11f, thick * 0.98f, (0.004f, 0.006f));
            float claw = look == ZombieLook.Lurker ? 0.23f : look == ZombieLook.Stalker ? 0.17f : isGiant ? 0.13f : 0.075f;
            for (int i = 0; i < 4; i++)
            {
                float z = (i - 1.5f) * thick * 0.26f + 0.005f;
                float length = claw * (i == 0 ? 0.7f : 1f);
                model.Box(forearm, Dye.Blood, x, 0.86f - length, z + 0.01f, thick * 0.24f, length, thick * 0.19f, (-0.003f, -0.002f));
                model.Box(forearm, Dye.Dark, x, 0.845f - length, z + 0.014f, thick * 0.17f, 0.024f, thick * 0.13f, (-0.004f, -0.003f));
            }

            bool hasBareLegs = look == ZombieLook.Woman;
            model.Box(leg, hasBareLegs ? Dye.Skin : Dye.Trousers, legX, hip - thigh - 0.02f, 0f, 0.122f * width, thigh + 0.05f, 0.148f, (-0.018f, -0.018f));
            bool isTorn = hasBareLegs || !isLeft;
            model.Box(lower, isTorn ? Dye.Skin : Dye.Trousers, legX, 0.09f, -0.005f, 0.1f * width, shin - 0.07f, 0.115f, (-0.012f, -0.014f));
            if (isTorn)
            {
                // A bone through the shin, and the trousers end at the knee.
                model.Box(lower, Dye.Blood, legX, 0.2f, 0.022f, 0.07f * width, 0.15f, 0.085f, (0.015f, 0f));
                model.Box(lower, Dye.Detail, legX, 0.22f, 0.035f, 0.022f, 0.11f, 0.075f);
                if (!hasBareLegs) model.Box(lower, Dye.Trousers, legX, 0.36f, -0.002f, 0.118f * width, 0.09f, 0.135f);
            }

            bool hasShoe = isLeft || look == ZombieLook.Suit || look == ZombieLook.Cop;
            model.Box(lower, hasShoe ? Dye.Shoes : Dye.Skin, legX, 0f, 0.045f, 0.105f * width, 0.1f, 0.26f, (0.008f, 0.04f));
            if (!hasShoe) model.Box(lower, Dye.Blood, legX, 0f, 0.13f, 0.1f * width, 0.05f, 0.08f);
        }
    }
}

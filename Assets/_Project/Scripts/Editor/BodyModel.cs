using ProjectZ.TownPlan;
using System;
using System.Collections.Generic;
using ProjectZ.Core;

namespace ProjectZ.Editor
{
    /// <summary>One colour of an outfit. The number is the column in the palette.</summary>
    public enum Dye
    {
        Skin,
        Hair,
        Shirt,
        Trousers,
        Shoes,
        Detail,
        Dark,
        Blood
    }

    /// <summary>
    /// A figure in its rest pose, as plain data: the place of every joint, and a shape in which each part
    /// belongs to one joint. Outfits share the shape and differ only in their colours.
    /// </summary>
    public sealed partial class BodyModel
    {
        public const int Dyes = 8;

        /// <summary>Where fuel comes out of a JerryCan.</summary>
        public static readonly (float X, float Y, float Z) Spout = (0f, -0.048f, 0.29f);

        private static readonly Bone[] HumanParents =
        {
            Bone.Hips, Bone.Hips, Bone.Chest, Bone.Chest, Bone.ArmL, Bone.Chest, Bone.ArmR,
            Bone.Hips, Bone.LegL, Bone.Hips, Bone.LegR
        };

        private static readonly Bone[] AnimalParents =
        {
            Bone.Hips, Bone.Hips, Bone.Chest, Bone.Hips, Bone.ArmL, Bone.Hips, Bone.ArmR,
            Bone.Hips, Bone.LegL, Bone.Hips, Bone.LegR
        };

        private readonly (float X, float Y, float Z)[] joints = new (float, float, float)[BodyPose.BoneCount];

        private BodyModel(bool isAnimal, float thigh, float shin)
        {
            IsAnimal = isAnimal;
            Thigh = thigh;
            Shin = shin;
        }

        public MeshShape Shape { get; } = new MeshShape();

        /// <summary>The bone of every corner of the shape.</summary>
        public List<Bone> Weights { get; } = new List<Bone>();

        public bool IsAnimal { get; }
        public float Thigh { get; }
        public float Shin { get; }

        /// <summary>Places in the rest pose, standing at 0, 0, 0 and looking along z.</summary>
        public IReadOnlyList<(float X, float Y, float Z)> Joints => joints;

        /// <summary>The hips are their own parent.</summary>
        public Bone ParentOf(Bone bone) => (IsAnimal ? AnimalParents : HumanParents)[(int)bone];

        /// <summary>The joints of a person without any shape yet.</summary>
        /// <param name="width">1 is slim, 1.4 very broad.</param>
        private static BodyModel Skeleton(float width)
        {
            const float hip = 0.9f, thigh = 0.43f, shin = 0.47f, shoulder = 1.41f, elbow = 1.13f;
            var model = new BodyModel(false, thigh, shin);
            float side = 0.215f * width, legSide = 0.095f * width;
            model.Joint(Bone.Hips, 0f, hip, 0f);
            model.Joint(Bone.Chest, 0f, 1f, 0f);
            model.Joint(Bone.Head, 0f, 1.5f, 0.01f);
            model.Joint(Bone.ArmL, -side, shoulder, 0f);
            model.Joint(Bone.ForearmL, -side, elbow, 0f);
            model.Joint(Bone.ArmR, side, shoulder, 0f);
            model.Joint(Bone.ForearmR, side, elbow, 0f);
            model.Joint(Bone.LegL, -legSide, hip, 0f);
            model.Joint(Bone.ShinL, -legSide, hip - thigh, 0f);
            model.Joint(Bone.LegR, legSide, hip, 0f);
            model.Joint(Bone.ShinR, legSide, hip - thigh, 0f);
            return model;
        }

        /// <summary>
        /// Somebody who has been on the road for a while: a hooded jacket, a scarf, a belt with pouches, wrapped
        /// arms and shins, and one knee pad. Outfits only change the colours. Blood is the colour of the scarf.
        /// </summary>
        public static BodyModel Human()
        {
            const float hip = 0.9f, thigh = 0.43f, shin = 0.47f, elbow = 1.13f, side = 0.215f, legSide = 0.095f;
            BodyModel model = Skeleton(1f);

            model.Box(Bone.Hips, Dye.Trousers, 0f, 0.84f, 0f, 0.33f, 0.17f, 0.21f, (0.01f, 0.01f));
            // The jacket ends below the belt, open in front.
            foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Hips, Dye.Shirt, s * 0.115f, 0.86f, 0f, 0.13f, 0.13f, 0.235f, (-0.005f, 0.005f));
            model.Box(Bone.Hips, Dye.Shirt, 0f, 0.86f, -0.07f, 0.34f, 0.13f, 0.1f);
            model.Box(Bone.Hips, Dye.Shoes, 0f, 0.965f, 0f, 0.352f, 0.05f, 0.24f);
            model.Box(Bone.Hips, Dye.Detail, 0f, 0.968f, 0.12f, 0.055f, 0.044f, 0.012f);
            // Pouches, and a holster at the right leg.
            model.Box(Bone.Hips, Dye.Shoes, -0.135f, 0.9f, 0.115f, 0.085f, 0.09f, 0.05f, (0.004f, 0.008f));
            model.Box(Bone.Hips, Dye.Shoes, -0.19f, 0.885f, -0.04f, 0.05f, 0.11f, 0.1f, (0.008f, 0.008f));
            model.Box(Bone.Hips, Dye.Dark, 0.11f, 0.895f, -0.125f, 0.11f, 0.09f, 0.045f, (0.006f, 0.008f));

            model.Box(Bone.Chest, Dye.Shirt, 0f, 1f, 0f, 0.325f, 0.3f, 0.215f, (-0.04f, -0.02f));
            model.Box(Bone.Chest, Dye.Shirt, 0f, 1.3f, 0f, 0.41f, 0.16f, 0.25f, (0.08f, 0.05f));
            // What is worn below the jacket, and its zip on both sides.
            model.Box(Bone.Chest, Dye.Detail, 0f, 1.01f, 0.012f, 0.105f, 0.4f, 0.235f, (0.012f, 0.004f));
            foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Chest, Dye.Dark, s * 0.062f, 1f, 0.02f, 0.016f, 0.4f, 0.232f);
            // A chest pocket, a patch, and a strap over the shoulder.
            model.Box(Bone.Chest, Dye.Dark, -0.125f, 1.245f, 0.122f, 0.075f, 0.075f, 0.014f);
            model.Box(Bone.Chest, Dye.Detail, -0.125f, 1.3f, 0.127f, 0.075f, 0.02f, 0.012f);
            for (int i = 0; i < 6; i++)
            {
                // In steps, because a box cannot stand at an angle.
                float x = -0.145f + i * 0.056f, y = 1.02f + i * 0.068f;
                model.Box(Bone.Chest, Dye.Shoes, x, y, 0.121f, 0.06f, 0.08f, 0.018f);
                model.Box(Bone.Chest, Dye.Shoes, x, y, -0.121f, 0.06f, 0.08f, 0.018f);
            }

            // The scarf, and the hood on the back.
            model.Box(Bone.Chest, Dye.Skin, 0f, 1.45f, 0.005f, 0.1f, 0.08f, 0.1f);
            model.Box(Bone.Chest, Dye.Blood, 0f, 1.435f, 0.012f, 0.19f, 0.075f, 0.185f, (0.018f, 0.018f));
            model.Box(Bone.Chest, Dye.Blood, 0.035f, 1.31f, 0.13f, 0.075f, 0.14f, 0.022f, (-0.01f, 0f));
            model.Box(Bone.Chest, Dye.Shirt, 0f, 1.4f, -0.125f, 0.24f, 0.13f, 0.1f, (0.03f, 0.02f));
            model.Box(Bone.Chest, Dye.Shirt, 0f, 1.33f, -0.15f, 0.17f, 0.09f, 0.07f, (-0.02f, 0f));

            // The head: jaw, skull, nose, eyes, eyebrows, stubble and hair that nobody has cut for months.
            model.Box(Bone.Head, Dye.Skin, 0f, 1.52f, 0.015f, 0.14f, 0.09f, 0.16f, (-0.02f, -0.015f));
            model.Box(Bone.Head, Dye.Skin, 0f, 1.61f, 0.01f, 0.18f, 0.15f, 0.19f, (0.02f, 0.02f));
            model.Box(Bone.Head, Dye.Hair, 0f, 1.512f, 0.02f, 0.146f, 0.05f, 0.163f, (-0.012f, -0.008f));
            model.Box(Bone.Head, Dye.Skin, 0f, 1.6f, 0.115f, 0.035f, 0.05f, 0.04f, (0.01f, 0.012f));
            foreach (float eye in new[] { -0.045f, 0.045f })
            {
                model.Box(Bone.Head, Dye.Dark, eye, 1.645f, 0.098f, 0.03f, 0.02f, 0.02f);
                model.Box(Bone.Head, Dye.Hair, eye, 1.675f, 0.1f, 0.05f, 0.013f, 0.02f);
            }

            model.Box(Bone.Head, Dye.Hair, 0f, 1.7f, -0.005f, 0.205f, 0.075f, 0.225f, (0.02f, 0.02f));
            model.Box(Bone.Head, Dye.Hair, 0.02f, 1.765f, -0.02f, 0.15f, 0.04f, 0.16f, (0.03f, 0.03f));
            model.Box(Bone.Head, Dye.Hair, -0.05f, 1.69f, 0.105f, 0.08f, 0.045f, 0.03f, (0.01f, 0.005f));
            model.Box(Bone.Head, Dye.Hair, 0f, 1.55f, -0.08f, 0.195f, 0.17f, 0.065f, (-0.004f, 0f));
            foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Head, Dye.Hair, s * 0.092f, 1.6f, -0.015f, 0.022f, 0.11f, 0.07f);

            foreach (float left in new[] { -1f, 1f })
            {
                bool isLeft = left < 0f;
                Bone arm = isLeft ? Bone.ArmL : Bone.ArmR, forearm = isLeft ? Bone.ForearmL : Bone.ForearmR;
                Bone leg = isLeft ? Bone.LegL : Bone.LegR, lower = isLeft ? Bone.ShinL : Bone.ShinR;
                float x = left * side, legX = left * legSide;
                const float thick = 0.1f;
                // Slightly over the joint, so that no gap opens when it bends.
                model.Box(arm, Dye.Shirt, x, elbow - 0.01f, 0f, thick, 0.32f, thick + 0.01f, (-0.012f, -0.012f));
                if (isLeft)
                {
                    // An old leather pad, tied around the shoulder.
                    model.Box(arm, Dye.Shoes, x - 0.012f, 1.31f, 0f, 0.125f, 0.12f, 0.14f, (0.014f, 0.014f));
                    model.Box(arm, Dye.Dark, x, 1.235f, 0f, 0.115f, 0.025f, 0.125f);
                }

                // One sleeve is rolled up, and the other arm is wrapped.
                model.Box(forearm, isLeft ? Dye.Shirt : Dye.Skin, x, 0.93f, 0f, thick * (isLeft ? 0.8f : 0.66f), 0.2f, thick * (isLeft ? 0.85f : 0.72f), (-0.008f, -0.008f));
                if (!isLeft) model.Box(forearm, Dye.Shirt, x, 1.085f, 0f, 0.105f, 0.055f, 0.112f, (-0.002f, -0.002f));
                for (int i = 0; i < 3 && isLeft; i++) model.Box(forearm, Dye.Detail, x, 0.94f + i * 0.045f, 0f, 0.09f, 0.022f, 0.096f);
                model.Box(forearm, Dye.Dark, x, 0.865f, 0.005f, thick * 0.7f, 0.085f, thick * 0.98f);
                model.Box(forearm, Dye.Skin, x, 0.828f, 0.008f, thick * 0.6f, 0.045f, thick * 0.88f);

                model.Box(leg, Dye.Trousers, legX, hip - thigh - 0.02f, 0f, 0.13f, thigh + 0.05f, 0.155f, (-0.018f, -0.018f));
                if (isLeft)
                {
                    // A hole in the trousers.
                    model.Box(leg, Dye.Skin, legX - 0.01f, 0.6f, 0.066f, 0.05f, 0.045f, 0.028f);
                }
                else
                {
                    // The strap of the holster, and what is in it.
                    model.Box(leg, Dye.Dark, legX, 0.68f, 0f, 0.158f, 0.026f, 0.178f);
                    model.Box(leg, Dye.Dark, legX + 0.088f, 0.62f, 0f, 0.035f, 0.16f, 0.085f, (0f, 0.006f));
                    model.Box(leg, Dye.Dark, legX, 0.46f, 0.06f, 0.115f, 0.11f, 0.05f, (0.012f, 0.012f));
                }

                model.Box(lower, Dye.Trousers, legX, 0.2f, -0.005f, 0.108f, shin - 0.18f, 0.124f, (-0.01f, -0.012f));
                for (int i = 0; i < 2 && isLeft; i++) model.Box(lower, Dye.Detail, legX, 0.25f + i * 0.05f, -0.005f, 0.122f, 0.026f, 0.138f);
                // High boots with a thick sole.
                model.Box(lower, Dye.Shoes, legX, 0.05f, -0.005f, 0.12f, 0.18f, 0.135f, (-0.004f, -0.002f));
                model.Box(lower, Dye.Shoes, legX, 0.02f, 0.045f, 0.12f, 0.085f, 0.27f, (0.01f, 0.03f));
                model.Box(lower, Dye.Dark, legX, 0f, 0.045f, 0.126f, 0.026f, 0.28f);
                model.Box(lower, Dye.Detail, legX, 0.1f, 0.068f, 0.05f, 0.09f, 0.012f);
            }

            return model;
        }

        /// <summary>The four-legged ones, with their length, height of the back and thickness in metres.</summary>
        public static BodyModel Animal(Species species, bool isInfected)
        {
            if (species == Species.Snake) return Snake();
            bool isDeer = species == Species.Deer, isBear = species == Species.Bear;
            bool isBoar = species == Species.Boar, isCat = species == Species.Leopard, isRabbit = species == Species.Rabbit;
            float length = isDeer ? 1.15f : isBear ? 1.55f : isBoar ? 1.2f : isCat ? 1.2f : isRabbit ? 0.31f : 0.95f;
            float back = isDeer ? 1.05f : isBear ? 1.12f : isBoar ? 0.86f : isCat ? 0.72f : isRabbit ? 0.24f : 0.74f;
            float thick = isDeer ? 0.34f : isBear ? 0.72f : isBoar ? 0.44f : isCat ? 0.27f : isRabbit ? 0.17f : 0.28f;
            float deep = isDeer ? 0.42f : isBear ? 0.68f : isBoar ? 0.54f : isCat ? 0.29f : isRabbit ? 0.19f : 0.32f;
            float hip = back - deep * 0.55f;
            float thigh = hip * 0.5f, shin = hip * 0.5f;
            var model = new BodyModel(true, thigh, shin);
            float front = length * 0.36f, rear = -length * 0.36f, side = thick * 0.34f;
            float neckZ = length * 0.46f, neckY = back - deep * 0.3f;
            float headY = isDeer ? back + 0.4f : back + (isBear ? 0.02f : isBoar ? -0.1f : isCat ? 0.06f : isRabbit ? 0.05f : 0.1f);
            float headZ = neckZ + (isDeer ? 0.16f : isBear ? 0.32f : isBoar ? 0.3f : isCat ? 0.22f : isRabbit ? 0.05f : 0.24f);
            model.Joint(Bone.Hips, 0f, hip, 0f);
            model.Joint(Bone.Chest, 0f, neckY, neckZ);
            model.Joint(Bone.Head, 0f, headY, headZ);

            model.Box(Bone.Hips, Dye.Shirt, 0f, back - deep, 0f, thick, deep, length, (thick * 0.12f, length * 0.03f));
            model.Box(Bone.Hips, Dye.Shirt, 0f, back - deep * 1.05f, front * 0.75f, thick * 1.1f, deep * 1.1f, length * 0.36f,
                (thick * 0.14f, 0.04f));
            model.Box(Bone.Hips, Dye.Detail, 0f, back - deep * 1.04f, 0f, thick * 0.7f, deep * 0.2f, length * 0.86f);
            float tail = isDeer ? 0.14f : isBear ? 0.1f : isBoar ? 0.2f : isRabbit ? 0.08f : isCat ? 0.06f : 0.42f;
            model.Box(Bone.Hips, isDeer || isRabbit ? Dye.Detail : Dye.Hair, 0f, back - deep * 0.3f - tail * 0.6f, -length / 2f - (isRabbit ? 0.02f : 0.05f),
                isRabbit ? 0.08f : isBoar ? 0.03f : isCat ? 0.06f : 0.09f, tail, isRabbit ? 0.08f : isBoar ? 0.03f : isCat ? 0.06f : 0.1f, isBoar || isCat ? (0f, 0f) : (0.015f, 0.01f));
            if (isCat)
            {
                // A long tail that curls up at its end, and spots all over.
                for (int i = 0; i < 6; i++)
                {
                    model.Box(Bone.Hips, i % 2 == 0 ? Dye.Shirt : Dye.Hair, 0f, back - deep * 0.3f - 0.03f + (i < 3 ? -0.035f * i : -0.22f + 0.05f * i), -length / 2f - 0.1f - i * 0.09f, 0.05f, 0.055f, 0.095f);
                }

                for (int i = 0; i < 26; i++)
                {
                    float at = -length * 0.44f + length * 0.86f * MeshShape.Noise(i * 7 + 1), up = MeshShape.Noise(i * 7 + 2), s = i % 2 == 0 ? -1f : 1f;
                    if (i % 3 == 0) model.Box(Bone.Hips, Dye.Hair, s * thick * 0.24f * up, back - 0.006f, at, 0.055f, 0.012f, 0.07f, (0.01f, 0.01f));
                    else model.Box(Bone.Hips, Dye.Hair, s * thick * (at > 0.1f ? 0.535f : 0.485f), back - deep * (0.25f + 0.55f * up), at, 0.02f, 0.05f, 0.065f, (0f, 0.012f));
                }
            }

            if (isBoar)
            {
                // Bristles along the back.
                for (int i = 0; i < 9; i++) model.Box(Bone.Hips, Dye.Hair, 0f, back - 0.03f, -length * 0.3f + i * length * 0.09f, 0.07f, 0.09f + 0.045f * (i > 4 ? 1f : 0f), 0.09f, (0.025f, 0.02f));
            }

            if (isInfected)
            {
                model.Box(Bone.Hips, Dye.Blood, 0f, back - deep * 0.7f, -length * 0.1f, thick * 1.03f, deep * 0.36f, length * 0.26f,
                    (0f, 0.06f));
                // Ribs.
                for (int i = 0; i < 3; i++)
                {
                    model.Box(Bone.Hips, Dye.Skin, 0f, back - deep * 0.68f, -length * 0.17f + i * length * 0.07f, thick * 1.07f,
                        deep * 0.3f, 0.025f);
                }
            }

            // The neck in slices, because boxes only stand upright.
            const int slices = 4;
            float neckWide = isDeer ? 0.16f : isBear ? 0.5f : isBoar ? 0.34f : isCat ? 0.17f : isRabbit ? 0.1f : 0.22f;
            for (int i = 0; i < slices; i++)
            {
                float t = (i + 0.5f) / slices;
                float size = neckWide * (1.15f - 0.3f * t);
                model.Box(Bone.Chest, Dye.Shirt, 0f, neckY + (headY - neckY) * t - size * 0.62f, neckZ + (headZ - neckZ) * t,
                    size, size * 1.25f, size * 1.1f);
            }

            float skull = isDeer ? 0.17f : isBear ? 0.42f : isBoar ? 0.3f : isCat ? 0.2f : isRabbit ? 0.13f : 0.2f;
            model.Box(Bone.Head, Dye.Shirt, 0f, headY - skull * 0.5f, headZ + skull * 0.2f, skull, skull, skull * 1.15f,
                (skull * 0.12f, skull * 0.1f));
            model.Box(Bone.Head, Dye.Detail, 0f, headY - skull * 0.46f, headZ + skull * 1.05f, skull * 0.55f, skull * 0.52f,
                skull * (isBear ? 0.8f : isBoar ? 1.25f : isCat ? 0.6f : isRabbit ? 0.35f : 1.1f), (skull * 0.08f, skull * 0.06f));
            model.Box(Bone.Head, Dye.Dark, 0f, headY - skull * 0.1f, headZ + skull * (isBear ? 1.42f : isBoar ? 1.68f : isCat ? 1.32f : isRabbit ? 1.22f : 1.55f), skull * (isBoar ? 0.42f : 0.24f),
                skull * 0.17f, skull * 0.16f);
            foreach (float s in new[] { -1f, 1f })
            {
                model.Box(Bone.Head, isInfected ? Dye.Blood : Dye.Dark, s * skull * 0.44f, headY + skull * 0.14f,
                    headZ + skull * 0.42f, skull * 0.12f, skull * 0.15f, skull * 0.2f);
                model.Box(Bone.Head, Dye.Hair, s * skull * (isBear ? 0.42f : 0.36f), headY + skull * 0.42f, headZ - skull * 0.05f,
                    skull * 0.26f, skull * (isBear || isCat ? 0.28f : isRabbit ? 1.2f : 0.55f), skull * 0.14f, (skull * 0.09f, 0f));
                // Tusks that point up.
                if (isBoar) model.Box(Bone.Head, Dye.Skin, s * skull * 0.33f, headY - skull * 0.36f, headZ + skull * 1.35f, 0.032f, 0.13f, 0.035f, (0.01f, 0.01f));
                if (isDeer)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        model.Box(Bone.Head, Dye.Skin, s * (0.05f + i * 0.045f), headY + 0.07f + i * 0.09f, headZ - 0.03f - i * 0.02f,
                            0.03f, 0.12f, 0.03f);
                    }

                    model.Box(Bone.Head, Dye.Skin, s * 0.15f, headY + 0.24f, headZ + 0.05f, 0.026f, 0.15f, 0.026f);
                }

                Leg(s < 0f ? Bone.ArmL : Bone.ArmR, s < 0f ? Bone.ForearmL : Bone.ForearmR, s * side, front);
                Leg(s < 0f ? Bone.LegL : Bone.LegR, s < 0f ? Bone.ShinL : Bone.ShinR, s * side, rear);
            }

            return model;

            void Leg(Bone upper, Bone lower, float x, float z)
            {
                float wide = isDeer ? 0.1f : isBear ? 0.25f : isBoar ? 0.14f : isRabbit ? 0.05f : 0.1f;
                float slim = isBear ? 0.2f : isBoar ? 0.085f : isCat ? 0.065f : isRabbit ? 0.03f : 0.06f;
                model.Joint(upper, x, hip, z);
                model.Joint(lower, x, hip - thigh, z);
                model.Box(upper, Dye.Shirt, x, hip - thigh - 0.01f, z, slim * 1.25f, thigh + deep * 0.3f, slim * 1.5f,
                    ((slim * 1.25f - wide) / 2f, (slim - wide) / 1.6f));
                model.Box(lower, Dye.Detail, x, 0f, z, slim, shin + 0.03f, slim * 1.15f, (-slim * 0.1f, -slim * 0.1f));
                model.Box(lower, Dye.Dark, x, 0f, z + slim * 0.35f, slim * 1.3f, slim * 0.8f, slim * 1.9f, (slim * 0.1f, slim * 0.3f));
            }
        }

        /// <summary>
        /// Five pieces that wind: head, neck, middle and two of the tail, which hang on the bones of one leg. A
        /// lower leg without length tells BodyMotion that this one has no legs.
        /// </summary>
        private static BodyModel Snake()
        {
            const float y = 0.06f, step = 0.3f;
            var model = new BodyModel(true, 0.35f, 0f);
            for (int i = 0; i < BodyPose.BoneCount; i++) model.Joint((Bone)i, 0f, y, 0f);
            model.Joint(Bone.Chest, 0f, y, step * 0.5f);
            model.Joint(Bone.Head, 0f, y, step * 1.5f);
            model.Joint(Bone.LegL, 0f, y, -step * 0.5f);
            model.Joint(Bone.ShinL, 0f, y, -step * 1.5f);
            Piece(Bone.Hips, 0f, step, 0.1f, 0.1f);
            Piece(Bone.Chest, step, step, 0.095f, 0.085f);
            Piece(Bone.LegL, -step, step, 0.09f, 0.1f);
            Piece(Bone.ShinL, -step * 2f, step, 0.04f, 0.09f);
            // The rattle.
            for (int i = 0; i < 3; i++) model.Box(Bone.ShinL, Dye.Skin, 0f, 0.02f, -step * 2.5f - i * 0.035f, 0.034f - i * 0.006f, 0.034f, 0.028f);
            model.Box(Bone.Head, Dye.Shirt, 0f, 0.02f, step * 1.5f + 0.08f, 0.13f, 0.075f, 0.17f, (0.025f, 0.03f));
            model.Box(Bone.Head, Dye.Detail, 0f, 0.012f, step * 1.5f + 0.09f, 0.11f, 0.03f, 0.16f);
            model.Box(Bone.Head, Dye.Blood, 0f, 0.03f, step * 1.5f + 0.21f, 0.012f, 0.006f, 0.1f);
            foreach (float s in new[] { -1f, 1f }) model.Box(Bone.Head, Dye.Dark, s * 0.045f, 0.07f, step * 1.5f + 0.11f, 0.024f, 0.022f, 0.03f);
            return model;

            // Slightly over the joints, with a pattern on top.
            void Piece(Bone bone, float middle, float length, float behind, float ahead)
            {
                const int parts = 3;
                for (int i = 0; i < parts; i++)
                {
                    float t = (i + 0.5f) / parts, thick = behind + (ahead - behind) * t, z = middle + (t - 0.5f) * length;
                    model.Box(bone, Dye.Shirt, 0f, 0.01f, z, thick, thick * 0.8f, length / parts + 0.03f, (thick * 0.18f, 0f));
                    model.Box(bone, Dye.Hair, 0f, 0.012f + thick * 0.8f - 0.012f, z, thick * 0.5f, 0.01f, length / parts * 0.55f, (0.008f, 0.012f));
                }
            }
        }

        /// <summary>A weapon with its grip at 0, 0, 0, pointing along z. Null for an unknown one.</summary>
        /// <summary>A long flame forward and four short ones to the sides. The muzzle is at 0, 0, 0.</summary>
        public static MeshShape MuzzleFlash()
        {
            var shape = new MeshShape();
            Flame(0f, 0f, 0.34f, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                double angle = Math.PI * (0.25 + i * 0.5);
                Flame((float)Math.Cos(angle) * 0.13f, (float)Math.Sin(angle) * 0.13f, 0.12f, 0.03f);
            }

            return shape;

            // A pyramid with its base at the muzzle.
            void Flame(float x, float y, float z, float half)
            {
                (float X, float Y, float Z) tip = (x, y, z);
                var corners = new (float X, float Y, float Z)[] { (-half, -half, 0f), (half, -half, 0f), (half, half, 0f), (-half, half, 0f) };
                for (int i = 0; i < 4; i++)
                {
                    (float X, float Y, float Z) a = corners[i], b = corners[(i + 1) % 4];
                    shape.AddFace(((a.X + b.X) / 2f, (a.Y + b.Y) / 2f, 0f), a, b, tip);
                }
            }
        }

        public static MeshShape Weapon(string name)
        {
            var model = new BodyModel(false, 0f, 0f);
            void Part(Dye dye, float y, float z, float width, float height, float depth, float x = 0f) =>
                model.Box(Bone.Hips, dye, x, y, z, width, height, depth);

            void Cut(Dye dye, float halfWidth, params (float Z, float Y)[] outline)
            {
                int first = model.Shape.Uvs.Count;
                model.Shape.AddProfile(outline, (z, y) => halfWidth);
                model.Paint(Bone.Hips, dye, first);
            }

            void Tube(Dye dye, float y, float from, float to, float radius, float x = 0f)
            {
                int first = model.Shape.Uvs.Count;
                model.Shape.AddCylinder(x, y, (from + to) / 2f, radius, to - from, 2, 10);
                model.Paint(Bone.Hips, dye, first);
            }

            // Round the trigger, which is in it.
            void Guard(float back, float front, float top, float bottom)
            {
                Cut(Dye.Hair, 0.006f, (back, bottom), (front - 0.012f, bottom), (front, bottom + 0.016f), (front, top), (front - 0.006f, top), (front - 0.007f, bottom + 0.018f), (front - 0.016f, bottom + 0.006f), (back, bottom + 0.006f));
                float middle = (back + front) / 2f;
                Cut(Dye.Skin, 0.004f, (middle, top), (middle + 0.01f, top), (middle + 0.006f, bottom + 0.012f), (middle - 0.002f, bottom + 0.014f));
            }

            // Wood from the grip to the shoulder, with a pad.
            void Stock(Dye dye, float halfWidth, float end)
            {
                Cut(dye, halfWidth, (-0.03f, 0.036f), (-0.01f, -0.014f), (-0.05f, -0.03f), (-0.1f, -0.044f), (end + 0.016f, -0.098f), (end + 0.012f, 0.014f), (-0.14f, 0.012f), (-0.08f, 0.026f));
                Cut(Dye.Dark, halfWidth + 0.001f, (end, 0.016f), (end + 0.016f, 0.014f), (end + 0.018f, -0.098f), (end + 0.004f, -0.1f));
            }

            void Bolt(float z, float y)
            {
                Part(Dye.Skin, y - 0.006f, z, 0.05f, 0.011f, 0.012f, 0.03f);
                Part(Dye.Dark, y - 0.02f, z - 0.004f, 0.02f, 0.02f, 0.02f, 0.06f);
            }

            // Wider at both ends, with knobs and two rings.
            void Scope(float y, float from, float to, float radius, float wide)
            {
                float length = to - from;
                Tube(Dye.Dark, y, from, to, radius);
                Tube(Dye.Dark, y, from, from + length * 0.2f, radius * 1.35f);
                Tube(Dye.Dark, y, to - length * 0.24f, to, wide);
                Tube(Dye.Dark, y, to - length * 0.32f, to - length * 0.24f, (radius + wide) / 2f);
                Tube(Dye.Shirt, y, to, to + 0.002f, wide * 0.85f);
                Part(Dye.Hair, y + radius - 0.004f, from + length * 0.46f, 0.02f, 0.016f, 0.022f);
                Part(Dye.Hair, y - 0.01f, from + length * 0.46f, 0.016f, 0.02f, 0.022f, radius + 0.006f);
                foreach (float share in new[] { 0.3f, 0.62f }) Part(Dye.Hair, y - radius - 0.034f, from + length * share, radius * 2.3f, radius * 2f + 0.032f, 0.018f);
            }

            // Steel is Hair, wood is Trousers, black is Dark, light steel is Skin and brass is Detail.
            switch (name)
            {
                case "Pistol":
                    // The slide with its grooves, the frame, a leaning grip, and the sights.
                    Cut(Dye.Hair, 0.019f, (-0.062f, 0.046f), (0.16f, 0.046f), (0.166f, 0.056f), (0.162f, 0.084f), (-0.05f, 0.088f), (-0.066f, 0.074f));
                    for (int i = 0; i < 5; i++) Cut(Dye.Dark, 0.0195f, (-0.05f + i * 0.011f, 0.052f), (-0.046f + i * 0.011f, 0.052f), (-0.042f + i * 0.011f, 0.082f), (-0.046f + i * 0.011f, 0.082f));
                    Part(Dye.Dark, 0.062f, 0.055f, 0.012f, 0.018f, 0.045f, 0.015f);
                    Cut(Dye.Dark, 0.016f, (-0.07f, 0.03f), (0.15f, 0.026f), (0.158f, 0.046f), (-0.066f, 0.05f));
                    Cut(Dye.Dark, 0.018f, (-0.066f, 0.04f), (-0.008f, 0.034f), (-0.024f, -0.078f), (-0.034f, -0.084f), (-0.08f, -0.078f), (-0.056f, -0.01f));
                    Cut(Dye.Trousers, 0.0205f, (-0.054f, 0.014f), (-0.02f, 0.014f), (-0.033f, -0.06f), (-0.07f, -0.06f));
                    Guard(-0.01f, 0.052f, 0.032f, -0.012f);
                    Part(Dye.Dark, 0.084f, -0.045f, 0.026f, 0.01f, 0.012f);
                    Part(Dye.Skin, 0.082f, 0.15f, 0.006f, 0.011f, 0.01f);
                    Tube(Dye.Dark, 0.064f, 0.155f, 0.17f, 0.009f);
                    Cut(Dye.Hair, 0.006f, (-0.078f, 0.07f), (-0.062f, 0.076f), (-0.062f, 0.056f), (-0.07f, 0.05f));
                    break;
                case "Shotgun":
                    Stock(Dye.Trousers, 0.022f, -0.34f);
                    Cut(Dye.Hair, 0.022f, (-0.05f, -0.012f), (0.17f, -0.012f), (0.2f, 0.004f), (0.2f, 0.062f), (-0.02f, 0.066f), (-0.055f, 0.04f));
                    Part(Dye.Dark, 0.024f, 0.09f, 0.012f, 0.024f, 0.075f, 0.018f);
                    Guard(0.01f, 0.085f, -0.01f, -0.052f);
                    Tube(Dye.Hair, 0.048f, 0.2f, 0.72f, 0.0135f);
                    Tube(Dye.Dark, 0.018f, 0.2f, 0.64f, 0.0125f);
                    Tube(Dye.Hair, 0.018f, 0.64f, 0.665f, 0.0155f);
                    Part(Dye.Hair, 0.008f, 0.6f, 0.014f, 0.05f, 0.022f);
                    // The pump with its grooves.
                    Cut(Dye.Trousers, 0.024f, (0.29f, 0.002f), (0.3f, -0.014f), (0.49f, -0.014f), (0.5f, 0.002f), (0.5f, 0.032f), (0.29f, 0.032f));
                    for (int i = 0; i < 7; i++) Part(Dye.Dark, -0.0155f, 0.315f + i * 0.027f, 0.05f, 0.04f, 0.006f);
                    Part(Dye.Detail, 0.06f, 0.705f, 0.008f, 0.01f, 0.008f);
                    break;
                case "Smg":
                    Cut(Dye.Hair, 0.02f, (-0.1f, 0.018f), (0.2f, 0.018f), (0.215f, 0.03f), (0.215f, 0.072f), (-0.09f, 0.076f), (-0.105f, 0.06f));
                    Cut(Dye.Dark, 0.018f, (-0.085f, 0.022f), (0.1f, 0.022f), (0.095f, -0.004f), (-0.04f, -0.004f));
                    Cut(Dye.Dark, 0.018f, (-0.042f, 0.008f), (0.008f, 0.004f), (-0.006f, -0.09f), (-0.052f, -0.09f));
                    Guard(0.005f, 0.072f, 0f, -0.04f);
                    // The magazine bends forward.
                    Cut(Dye.Dark, 0.0155f, (0.095f, 0.024f), (0.14f, 0.024f), (0.146f, -0.06f), (0.164f, -0.13f), (0.19f, -0.185f), (0.148f, -0.198f), (0.118f, -0.13f), (0.1f, -0.06f));
                    for (int i = 0; i < 3; i++) Cut(Dye.Hair, 0.0165f, (0.108f + i * 0.007f, -0.04f - i * 0.045f), (0.15f + i * 0.007f, -0.04f - i * 0.045f), (0.15f + i * 0.007f, -0.046f - i * 0.045f), (0.108f + i * 0.007f, -0.046f - i * 0.045f));
                    Cut(Dye.Dark, 0.024f, (0.215f, 0.018f), (0.235f, 0.006f), (0.35f, 0.006f), (0.372f, 0.022f), (0.372f, 0.064f), (0.215f, 0.068f));
                    for (int i = 0; i < 5; i++) Part(Dye.Hair, 0.04f, 0.24f + i * 0.026f, 0.05f, 0.016f, 0.01f);
                    Tube(Dye.Hair, 0.044f, 0.37f, 0.425f, 0.012f);
                    Tube(Dye.Dark, 0.044f, 0.425f, 0.445f, 0.016f);
                    // Two rails and a plate at the shoulder, a cocking handle, and the sights.
                    foreach (float y in new[] { 0.028f, 0.06f }) Tube(Dye.Hair, y, -0.29f, -0.1f, 0.007f);
                    Cut(Dye.Dark, 0.018f, (-0.3f, 0.08f), (-0.285f, 0.082f), (-0.28f, -0.03f), (-0.3f, -0.04f));
                    Part(Dye.Hair, 0.056f, 0.18f, 0.03f, 0.01f, 0.018f, -0.03f);
                    Part(Dye.Dark, 0.074f, -0.06f, 0.022f, 0.016f, 0.022f);
                    Cut(Dye.Dark, 0.006f, (0.345f, 0.062f), (0.375f, 0.062f), (0.366f, 0.09f), (0.354f, 0.09f));
                    break;
                case "HuntingRifle":
                    Stock(Dye.Trousers, 0.021f, -0.37f);
                    Cut(Dye.Trousers, 0.024f, (-0.06f, 0.034f), (0.44f, 0.036f), (0.46f, 0.022f), (0.44f, 0.004f), (0.2f, -0.012f), (0.02f, -0.018f), (-0.06f, -0.02f));
                    Guard(0f, 0.07f, -0.016f, -0.05f);
                    Tube(Dye.Hair, 0.044f, -0.07f, 0.2f, 0.018f);
                    Tube(Dye.Hair, 0.046f, 0.2f, 0.845f, 0.0115f);
                    Tube(Dye.Dark, 0.046f, 0.835f, 0.85f, 0.013f);
                    Part(Dye.Dark, 0.052f, 0.06f, 0.012f, 0.016f, 0.07f, 0.014f);
                    Bolt(-0.03f, 0.044f);
                    Scope(0.1f, -0.06f, 0.21f, 0.0125f, 0.021f);
                    Cut(Dye.Hair, 0.004f, (0.8f, 0.056f), (0.83f, 0.056f), (0.826f, 0.074f), (0.816f, 0.074f));
                    break;
                case "SniperRifle":
                    // A stock with a hole, a cheek rest and a pad.
                    Cut(Dye.Dark, 0.02f, (-0.06f, 0.05f), (-0.06f, 0.014f), (-0.28f, 0f), (-0.28f, 0.05f));
                    Cut(Dye.Dark, 0.02f, (-0.1f, 0.014f), (-0.05f, -0.03f), (-0.3f, -0.082f), (-0.3f, -0.045f));
                    Cut(Dye.Dark, 0.023f, (-0.42f, 0.055f), (-0.27f, 0.055f), (-0.27f, -0.084f), (-0.41f, -0.1f));
                    Cut(Dye.Hair, 0.018f, (-0.36f, 0.054f), (-0.34f, 0.08f), (-0.18f, 0.08f), (-0.16f, 0.05f));
                    Cut(Dye.Trousers, 0.025f, (-0.435f, 0.06f), (-0.415f, 0.06f), (-0.405f, -0.105f), (-0.425f, -0.108f));
                    Cut(Dye.Dark, 0.019f, (-0.05f, 0.01f), (0.004f, 0.008f), (-0.014f, -0.086f), (-0.064f, -0.086f));
                    Cut(Dye.Dark, 0.026f, (-0.08f, 0.046f), (0.5f, 0.046f), (0.52f, 0.034f), (0.5f, 0.008f), (0.2f, -0.004f), (-0.07f, 0.002f));
                    for (int i = 0; i < 4; i++) Part(Dye.Hair, 0.018f, 0.28f + i * 0.055f, 0.054f, 0.014f, 0.034f);
                    Guard(0.006f, 0.07f, 0.004f, -0.032f);
                    Cut(Dye.Hair, 0.016f, (0.085f, 0.004f), (0.165f, 0.004f), (0.17f, -0.09f), (0.09f, -0.096f));
                    Tube(Dye.Hair, 0.058f, -0.08f, 0.22f, 0.02f);
                    Tube(Dye.Hair, 0.058f, 0.22f, 0.56f, 0.0155f);
                    Tube(Dye.Hair, 0.058f, 0.56f, 1.02f, 0.0125f);
                    // A brake with three chambers.
                    for (int i = 0; i < 3; i++) Part(Dye.Dark, 0.038f, 1.035f + i * 0.033f, 0.05f, 0.04f, 0.022f);
                    Tube(Dye.Hair, 0.058f, 1.01f, 1.13f, 0.0145f);
                    Bolt(-0.04f, 0.058f);
                    Scope(0.13f, -0.1f, 0.3f, 0.017f, 0.031f);
                    // Two legs, folded forward.
                    Part(Dye.Dark, -0.004f, 0.46f, 0.05f, 0.016f, 0.03f);
                    foreach (float x in new[] { -0.024f, 0.024f })
                    {
                        Tube(Dye.Hair, -0.006f, 0.46f, 0.66f, 0.0065f, x);
                        Tube(Dye.Dark, -0.006f, 0.66f, 0.7f, 0.009f, x);
                    }

                    break;
                case "Chainsaw":
                    // The motor with its ribs and the pull cord, two handles, the guard, and a round-nosed bar with the chain.
                    Cut(Dye.Detail, 0.07f, (-0.04f, -0.1f), (0.22f, -0.1f), (0.25f, -0.06f), (0.25f, 0.02f), (0.2f, 0.06f), (0f, 0.07f), (-0.05f, 0.03f));
                    for (int i = 0; i < 4; i++) Part(Dye.Dark, -0.07f + i * 0.026f, 0.13f, 0.146f, 0.01f, 0.13f);
                    Cut(Dye.Dark, 0.05f, (0f, 0.066f), (0.19f, 0.058f), (0.17f, 0.085f), (0.02f, 0.092f));
                    Part(Dye.Hair, -0.05f, 0.03f, 0.01f, 0.07f, 0.07f, -0.073f);
                    Part(Dye.Dark, -0.015f, 0.03f, 0.016f, 0.014f, 0.04f, -0.08f);
                    Cut(Dye.Dark, 0.017f, (-0.05f, 0.03f), (-0.16f, 0.022f), (-0.2f, -0.01f), (-0.2f, -0.09f), (-0.17f, -0.11f), (-0.04f, -0.1f), (-0.04f, -0.075f), (-0.15f, -0.078f), (-0.17f, -0.065f), (-0.17f, -0.02f), (-0.14f, -0.005f), (-0.05f, 0f));
                    Part(Dye.Dark, 0.12f, 0.2f, 0.19f, 0.022f, 0.022f);
                    foreach (float side in new[] { -1f, 1f }) Part(Dye.Dark, -0.03f, 0.2f, 0.018f, 0.16f, 0.022f, side * 0.086f);
                    Cut(Dye.Dark, 0.06f, (0.25f, 0.05f), (0.262f, 0.05f), (0.285f, 0.14f), (0.27f, 0.145f));
                    Cut(Dye.Dark, 0.012f, (0.22f, -0.07f), (0.82f, -0.066f), (0.868f, -0.05f), (0.886f, -0.015f), (0.868f, 0.02f), (0.82f, 0.036f), (0.22f, 0.04f));
                    Cut(Dye.Skin, 0.0135f, (0.22f, -0.055f), (0.815f, -0.051f), (0.855f, -0.038f), (0.868f, -0.015f), (0.855f, 0.008f), (0.815f, 0.021f), (0.22f, 0.025f));
                    for (int i = 0; i < 11; i++)
                    {
                        float z = 0.27f + i * 0.053f;
                        Cut(Dye.Hair, 0.009f, (z, 0.036f), (z + 0.022f, 0.036f), (z + 0.016f, 0.05f));
                        Cut(Dye.Hair, 0.009f, (z + 0.022f, -0.066f), (z, -0.066f), (z + 0.006f, -0.08f));
                    }

                    // The grip of the back handle is in the hand.
                    for (int i = 2; i < model.Shape.Positions.Count; i += 3) model.Shape.Positions[i] += 0.13f;
                    break;
                case "AssaultRifle":
                    Stock(Dye.Trousers, 0.02f, -0.34f);
                    Cut(Dye.Hair, 0.021f, (-0.07f, -0.006f), (0.2f, -0.006f), (0.215f, 0.01f), (0.215f, 0.045f), (-0.07f, 0.045f));
                    // The lid is round, and its ribs catch the light.
                    Cut(Dye.Hair, 0.018f, (-0.072f, 0.044f), (0.14f, 0.044f), (0.14f, 0.066f), (0.12f, 0.076f), (-0.05f, 0.076f), (-0.072f, 0.06f));
                    for (int i = 0; i < 4; i++) Part(Dye.Dark, 0.05f, -0.03f + i * 0.035f, 0.038f, 0.02f, 0.006f);
                    Cut(Dye.Trousers, 0.017f, (-0.045f, 0f), (0.004f, -0.002f), (-0.016f, -0.094f), (-0.03f, -0.1f), (-0.064f, -0.094f));
                    Guard(0.004f, 0.078f, -0.004f, -0.044f);
                    Cut(Dye.Dark, 0.0165f, (0.1f, 0f), (0.165f, 0f), (0.174f, -0.06f), (0.196f, -0.12f), (0.23f, -0.172f), (0.18f, -0.196f), (0.142f, -0.14f), (0.112f, -0.066f));
                    for (int i = 0; i < 3; i++) Cut(Dye.Hair, 0.018f, (0.12f + i * 0.014f, -0.05f - i * 0.038f), (0.172f + i * 0.014f, -0.04f - i * 0.038f), (0.174f + i * 0.014f, -0.046f - i * 0.038f), (0.122f + i * 0.014f, -0.056f - i * 0.038f));
                    // Wood below and above the barrel, the tube for the gas, and a front sight.
                    Cut(Dye.Trousers, 0.024f, (0.215f, 0.002f), (0.24f, -0.014f), (0.4f, -0.008f), (0.42f, 0.006f), (0.42f, 0.034f), (0.215f, 0.036f));
                    Cut(Dye.Trousers, 0.019f, (0.225f, 0.05f), (0.4f, 0.05f), (0.395f, 0.074f), (0.235f, 0.078f));
                    Tube(Dye.Hair, 0.04f, 0.2f, 0.65f, 0.011f);
                    Tube(Dye.Hair, 0.064f, 0.4f, 0.52f, 0.0095f);
                    Part(Dye.Dark, 0.03f, 0.5f, 0.026f, 0.05f, 0.034f);
                    Cut(Dye.Dark, 0.0065f, (0.575f, 0.046f), (0.615f, 0.046f), (0.606f, 0.094f), (0.586f, 0.094f));
                    Cut(Dye.Dark, 0.0145f, (0.65f, 0.024f), (0.675f, 0.03f), (0.67f, 0.056f), (0.65f, 0.056f));
                    Part(Dye.Dark, 0.04f, 0.18f, 0.02f, 0.046f, 0.05f);
                    Part(Dye.Hair, 0.046f, 0.1f, 0.024f, 0.01f, 0.012f, 0.03f);
                    Tube(Dye.Hair, 0.018f, 0.42f, 0.62f, 0.004f);
                    break;
                // In the left hand, so with the middle at 0, 0, 0.
                case "PistolMagazine":
                    Part(Dye.Dark, 0f, 0f, 0.03f, 0.13f, 0.045f);
                    Part(Dye.Detail, 0.07f, 0f, 0.02f, 0.02f, 0.035f);
                    break;
                case "SmgMagazine":
                    Part(Dye.Dark, 0f, 0f, 0.032f, 0.22f, 0.05f);
                    Part(Dye.Detail, 0.115f, 0f, 0.022f, 0.02f, 0.04f);
                    break;
                case "RifleMagazine":
                    Part(Dye.Dark, 0.04f, 0f, 0.034f, 0.12f, 0.07f);
                    Part(Dye.Dark, -0.06f, 0.02f, 0.034f, 0.1f, 0.07f);
                    Part(Dye.Detail, 0.105f, 0f, 0.024f, 0.02f, 0.055f);
                    break;
                case "Shell":
                    Part(Dye.Trousers, 0f, 0.025f, 0.045f, 0.045f, 0.1f);
                    Part(Dye.Detail, 0f, -0.04f, 0.05f, 0.05f, 0.04f);
                    break;
                case "Cartridges":
                    Part(Dye.Detail, 0f, 0f, 0.02f, 0.02f, 0.09f, -0.025f);
                    Part(Dye.Detail, 0f, 0f, 0.02f, 0.02f, 0.09f);
                    Part(Dye.Detail, 0f, 0f, 0.02f, 0.02f, 0.09f, 0.025f);
                    break;
                case "JerryCan":
                    // Held at the handle on its top, with the spout ahead.
                    Part(Dye.Blood, -0.38f, 0f, 0.15f, 0.33f, 0.27f);
                    Part(Dye.Dark, -0.34f, 0f, 0.157f, 0.025f, 0.2f);
                    Part(Dye.Dark, -0.13f, 0f, 0.157f, 0.025f, 0.2f);
                    Part(Dye.Dark, -0.02f, 0f, 0.028f, 0.03f, 0.18f);
                    foreach (float z in new[] { -0.075f, 0.075f }) Part(Dye.Dark, -0.055f, z, 0.028f, 0.045f, 0.028f);
                    Part(Dye.Dark, -0.075f, 0.11f, 0.05f, 0.05f, 0.05f);
                    Part(Dye.Hair, -0.062f, 0.2f, 0.03f, 0.03f, 0.18f);
                    break;
                case "FuelStream":
                    Part(Dye.Detail, -0.2f, 0f, 0.022f, 0.2f, 0.022f);
                    Part(Dye.Detail, -0.23f, 0f, 0.05f, 0.04f, 0.05f);
                    break;
                case "FuelCan":
                    Part(Dye.Detail, -0.15f, 0f, 0.12f, 0.22f, 0.2f);
                    Part(Dye.Dark, 0f, -0.02f, 0.03f, 0.03f, 0.14f);
                    Part(Dye.Dark, -0.02f, 0.13f, 0.04f, 0.04f, 0.12f);
                    break;
                case "Knife":
                    // A handle with a pommel, a cross guard, and a blade with a clipped point and teeth on its back.
                    Cut(Dye.Dark, 0.013f, (-0.075f, 0.014f), (0.045f, 0.016f), (0.045f, -0.016f), (0.01f, -0.02f), (-0.04f, -0.015f), (-0.075f, -0.02f));
                    for (int i = 0; i < 3; i++) Part(Dye.Hair, -0.017f, -0.045f + i * 0.03f, 0.028f, 0.034f, 0.006f);
                    Part(Dye.Hair, -0.019f, -0.08f, 0.026f, 0.036f, 0.014f);
                    Part(Dye.Hair, -0.031f, 0.05f, 0.016f, 0.062f, 0.012f);
                    Cut(Dye.Skin, 0.004f, (0.055f, 0.017f), (0.055f, -0.019f), (0.19f, -0.019f), (0.235f, -0.004f), (0.25f, 0.012f), (0.2f, 0.008f), (0.17f, 0.017f));
                    Cut(Dye.Hair, 0.0045f, (0.065f, 0.012f), (0.065f, 0.002f), (0.165f, 0.002f), (0.185f, 0.008f), (0.165f, 0.012f));
                    for (int i = 0; i < 5; i++) Cut(Dye.Hair, 0.003f, (0.075f + i * 0.016f, 0.016f), (0.087f + i * 0.016f, 0.016f), (0.079f + i * 0.016f, 0.023f));
                    break;
                case "Machete":
                    // It gets wider to the front, with a hooked point, a dark back and a riveted handle.
                    Cut(Dye.Trousers, 0.015f, (-0.08f, 0.02f), (0.06f, 0.018f), (0.06f, -0.018f), (0.02f, -0.022f), (-0.04f, -0.016f), (-0.07f, -0.034f), (-0.088f, -0.028f));
                    foreach (float z in new[] { -0.05f, 0f, 0.045f }) Part(Dye.Detail, -0.006f, z, 0.034f, 0.01f, 0.01f);
                    Cut(Dye.Skin, 0.004f, (0.06f, 0.016f), (0.06f, -0.018f), (0.3f, -0.032f), (0.47f, -0.046f), (0.54f, -0.032f), (0.575f, 0.002f), (0.58f, 0.03f), (0.5f, 0.02f));
                    Cut(Dye.Hair, 0.0046f, (0.06f, 0.016f), (0.06f, 0f), (0.5f, 0.002f), (0.56f, 0.014f), (0.58f, 0.03f), (0.5f, 0.02f));
                    break;
                case "SpikedBat":
                    Part(Dye.Trousers, -0.02f, 0.12f, 0.04f, 0.04f, 0.4f);
                    Part(Dye.Trousers, -0.035f, 0.54f, 0.07f, 0.07f, 0.44f);
                    for (int i = 0; i < 5; i++)
                    {
                        float z = 0.4f + i * 0.08f;
                        if (i % 2 == 0) Part(Dye.Hair, -0.004f, z, 0.17f, 0.012f, 0.012f);
                        else Part(Dye.Hair, -0.085f, z, 0.012f, 0.17f, 0.012f);
                    }

                    break;
                case "Axe":
                    Part(Dye.Trousers, -0.02f, 0.2f, 0.036f, 0.045f, 0.72f);
                    Part(Dye.Trousers, -0.03f, -0.14f, 0.045f, 0.06f, 0.07f);
                    Part(Dye.Hair, -0.05f, 0.5f, 0.045f, 0.1f, 0.1f);
                    Part(Dye.Hair, -0.12f, 0.5f, 0.032f, 0.08f, 0.13f);
                    Part(Dye.Skin, -0.19f, 0.5f, 0.016f, 0.08f, 0.19f);
                    break;
                case "CrashAxe":
                    Part(Dye.Dark, -0.02f, 0.02f, 0.038f, 0.045f, 0.2f);
                    Part(Dye.Blood, -0.018f, 0.27f, 0.032f, 0.04f, 0.32f);
                    Part(Dye.Hair, -0.045f, 0.43f, 0.04f, 0.09f, 0.075f);
                    Part(Dye.Skin, -0.13f, 0.43f, 0.018f, 0.09f, 0.14f);
                    Part(Dye.Hair, 0.045f, 0.43f, 0.022f, 0.09f, 0.028f);
                    break;
                case "Crowbar":
                    Part(Dye.Blood, -0.015f, 0.2f, 0.03f, 0.03f, 0.62f);
                    Part(Dye.Dark, -0.018f, 0f, 0.036f, 0.036f, 0.16f);
                    Part(Dye.Hair, -0.03f, 0.52f, 0.034f, 0.05f, 0.05f);
                    Part(Dye.Hair, -0.08f, 0.545f, 0.032f, 0.07f, 0.035f);
                    Part(Dye.Skin, -0.11f, 0.52f, 0.032f, 0.032f, 0.07f);
                    Part(Dye.Hair, -0.012f, -0.13f, 0.04f, 0.018f, 0.07f);
                    break;
                case "Extinguisher":
                    Part(Dye.Dark, -0.02f, 0.02f, 0.035f, 0.04f, 0.16f);
                    Part(Dye.Hair, -0.03f, 0.12f, 0.05f, 0.05f, 0.06f);
                    Part(Dye.Dark, -0.075f, 0.14f, 0.025f, 0.05f, 0.09f);
                    Part(Dye.Blood, -0.075f, 0.37f, 0.15f, 0.15f, 0.42f);
                    Part(Dye.Skin, -0.078f, 0.36f, 0.156f, 0.156f, 0.13f);
                    Part(Dye.Dark, -0.078f, 0.56f, 0.156f, 0.156f, 0.03f);
                    break;
                case "Spear":
                    Part(Dye.Trousers, -0.016f, 0.42f, 0.032f, 0.032f, 1.5f);
                    Part(Dye.Dark, -0.02f, 1.1f, 0.042f, 0.042f, 0.14f);
                    Part(Dye.Dark, -0.019f, 0.02f, 0.038f, 0.038f, 0.18f);
                    Part(Dye.Skin, -0.03f, 1.28f, 0.01f, 0.06f, 0.24f);
                    Part(Dye.Skin, -0.014f, 1.44f, 0.008f, 0.028f, 0.1f);
                    break;
                case "Sledgehammer":
                    Part(Dye.Trousers, -0.02f, 0.34f, 0.038f, 0.04f, 0.94f);
                    Part(Dye.Dark, -0.024f, 0.02f, 0.045f, 0.047f, 0.22f);
                    Part(Dye.Hair, -0.14f, 0.84f, 0.11f, 0.28f, 0.11f);
                    Part(Dye.Skin, -0.155f, 0.84f, 0.12f, 0.03f, 0.12f);
                    Part(Dye.Skin, 0.125f, 0.84f, 0.12f, 0.03f, 0.12f);
                    break;
                case "PipeBomb":
                    Part(Dye.Hair, -0.11f, 0f, 0.07f, 0.22f, 0.07f);
                    Part(Dye.Skin, -0.13f, 0f, 0.09f, 0.035f, 0.09f);
                    Part(Dye.Skin, 0.095f, 0f, 0.09f, 0.035f, 0.09f);
                    Part(Dye.Dark, -0.03f, 0f, 0.076f, 0.06f, 0.076f);
                    Part(Dye.Detail, 0.13f, 0f, 0.014f, 0.06f, 0.014f);
                    break;
                case "Wrench":
                    Part(Dye.Hair, -0.015f, 0.14f, 0.022f, 0.034f, 0.42f);
                    Part(Dye.Skin, -0.045f, 0.37f, 0.034f, 0.09f, 0.075f);
                    Part(Dye.Skin, -0.065f, 0.43f, 0.032f, 0.035f, 0.07f);
                    Part(Dye.Skin, 0.012f, 0.43f, 0.032f, 0.03f, 0.06f);
                    Part(Dye.Blood, -0.02f, 0f, 0.028f, 0.044f, 0.15f);
                    break;
                // The bird at the beach, standing on 0, 0, 0 and looking along z, and its right wing.
                case "GullBody":
                    Part(Dye.Skin, 0.08f, -0.01f, 0.11f, 0.12f, 0.26f);
                    Part(Dye.Skin, 0.1f, -0.17f, 0.07f, 0.045f, 0.1f);
                    Part(Dye.Dark, 0.105f, -0.235f, 0.06f, 0.03f, 0.05f);
                    Part(Dye.Skin, 0.17f, 0.11f, 0.075f, 0.1f, 0.08f);
                    Part(Dye.Detail, 0.205f, 0.175f, 0.024f, 0.026f, 0.07f);
                    Part(Dye.Dark, 0.228f, 0.128f, 0.08f, 0.016f, 0.018f);
                    Part(Dye.Detail, 0f, 0f, 0.016f, 0.09f, 0.016f, -0.028f);
                    Part(Dye.Detail, 0f, 0f, 0.016f, 0.09f, 0.016f, 0.028f);
                    break;
                case "GullWing":
                    Part(Dye.Hair, 0f, 0f, 0.2f, 0.016f, 0.13f, 0.13f);
                    Part(Dye.Hair, 0f, -0.012f, 0.18f, 0.014f, 0.1f, 0.3f);
                    Part(Dye.Dark, 0f, -0.03f, 0.13f, 0.012f, 0.07f, 0.44f);
                    break;
                // Thrown, so with the middle at 0, 0, 0.
                case "Grenade":
                    Part(Dye.Dark, -0.05f, 0f, 0.075f, 0.09f, 0.075f);
                    Part(Dye.Hair, -0.038f, 0f, 0.084f, 0.015f, 0.084f);
                    Part(Dye.Hair, -0.008f, 0f, 0.084f, 0.015f, 0.084f);
                    Part(Dye.Hair, 0.04f, 0f, 0.034f, 0.03f, 0.034f);
                    Part(Dye.Skin, 0f, 0.04f, 0.02f, 0.072f, 0.012f);
                    Part(Dye.Detail, 0.045f, -0.035f, 0.012f, 0.034f, 0.034f);
                    break;
                case "Molotov":
                    Part(Dye.Shirt, -0.12f, 0f, 0.075f, 0.15f, 0.075f);
                    Part(Dye.Skin, -0.085f, 0f, 0.079f, 0.07f, 0.079f);
                    Part(Dye.Shirt, 0.03f, 0f, 0.034f, 0.08f, 0.034f);
                    Part(Dye.Skin, 0.1f, 0.006f, 0.03f, 0.05f, 0.03f);
                    Part(Dye.Detail, 0.14f, 0.01f, 0.022f, 0.035f, 0.022f);
                    break;
                case "GasBomb":
                    Part(Dye.Hair, -0.11f, 0f, 0.085f, 0.2f, 0.085f);
                    Part(Dye.Detail, -0.055f, 0f, 0.09f, 0.08f, 0.09f);
                    Part(Dye.Dark, 0.09f, 0f, 0.03f, 0.03f, 0.03f);
                    Part(Dye.Blood, 0.105f, 0.02f, 0.02f, 0.014f, 0.07f);
                    break;
                case "Torch":
                    Part(Dye.Dark, -0.02f, 0.02f, 0.04f, 0.04f, 0.17f);
                    Part(Dye.Hair, -0.032f, 0.13f, 0.064f, 0.064f, 0.06f);
                    Part(Dye.Skin, -0.025f, 0.163f, 0.05f, 0.05f, 0.008f);
                    break;
                default: return null;
            }

            return model.Shape;
        }

        /// <summary>Something on the ground, standing on 0, 0, 0. Everything without a shape of its own is a sack.</summary>
        public static MeshShape Thing(string name)
        {
            var model = new BodyModel(false, 0f, 0f);
            void Part(Dye dye, float x, float y, float z, float width, float height, float depth, float narrower = 0f) =>
                model.Box(Bone.Hips, dye, x, y, z, width, height, depth, (narrower, narrower));

            // White is Skin, steel is Hair, blue is Shirt, wood is Trousers, olive is Shoes, brass is Detail, black is Dark and red is Blood.
            switch (name)
            {
                case "Bandage":
                    Part(Dye.Skin, 0f, 0f, 0f, 0.17f, 0.13f, 0.17f, 0.012f);
                    Part(Dye.Hair, 0f, 0.128f, 0f, 0.05f, 0.006f, 0.05f);
                    Part(Dye.Skin, 0.12f, 0f, 0.04f, 0.16f, 0.012f, 0.1f);
                    Part(Dye.Blood, 0.02f, 0.045f, 0.086f, 0.05f, 0.05f, 0.004f);
                    break;
                case "FirstAidKit":
                case "MedicalKit":
                    bool isLarge = name == "MedicalKit";
                    Part(isLarge ? Dye.Skin : Dye.Blood, 0f, 0f, 0f, 0.36f, 0.15f, 0.25f);
                    Part(Dye.Dark, 0f, 0.092f, 0f, 0.364f, 0.01f, 0.254f);
                    Part(isLarge ? Dye.Blood : Dye.Skin, 0f, 0.15f, 0f, 0.15f, 0.006f, 0.05f);
                    Part(isLarge ? Dye.Blood : Dye.Skin, 0f, 0.15f, 0f, 0.05f, 0.007f, 0.15f);
                    Part(Dye.Dark, 0f, 0.09f, 0.14f, 0.12f, 0.03f, 0.035f);
                    break;
                case "Painkillers":
                    Part(Dye.Skin, 0f, 0f, 0f, 0.11f, 0.15f, 0.11f);
                    Part(Dye.Blood, 0f, 0.04f, 0f, 0.114f, 0.07f, 0.114f);
                    Part(Dye.Skin, 0f, 0.15f, 0f, 0.12f, 0.04f, 0.12f, 0.006f);
                    foreach (float s in new[] { -1f, 1f }) Part(Dye.Skin, 0.11f, 0f, s * 0.05f, 0.03f, 0.018f, 0.03f);
                    break;
                case "Disinfectant":
                    Part(Dye.Trousers, 0f, 0f, 0f, 0.12f, 0.17f, 0.12f, 0.004f);
                    Part(Dye.Skin, 0f, 0.04f, 0f, 0.125f, 0.09f, 0.125f);
                    Part(Dye.Trousers, 0f, 0.17f, 0f, 0.06f, 0.03f, 0.06f);
                    Part(Dye.Dark, 0f, 0.2f, 0f, 0.07f, 0.045f, 0.07f);
                    break;
                case "Splint":
                    foreach (float s in new[] { -1f, 1f }) Part(Dye.Trousers, s * 0.065f, 0f, 0f, 0.055f, 0.03f, 0.46f);
                    foreach (float z in new[] { -0.13f, 0.13f }) Part(Dye.Skin, 0f, 0f, z, 0.2f, 0.042f, 0.07f);
                    break;
                case "WaterBottle":
                    Part(Dye.Shirt, 0f, 0f, 0f, 0.12f, 0.23f, 0.12f, 0.004f);
                    Part(Dye.Skin, 0f, 0.09f, 0f, 0.125f, 0.075f, 0.125f);
                    Part(Dye.Shirt, 0f, 0.23f, 0f, 0.07f, 0.035f, 0.07f, 0.01f);
                    Part(Dye.Skin, 0f, 0.265f, 0f, 0.055f, 0.03f, 0.055f);
                    break;
                case "Liquor":
                    Part(Dye.Trousers, 0f, 0f, 0f, 0.11f, 0.19f, 0.11f);
                    Part(Dye.Skin, 0f, 0.05f, 0f, 0.114f, 0.09f, 0.114f);
                    Part(Dye.Trousers, 0f, 0.19f, 0f, 0.05f, 0.1f, 0.05f);
                    Part(Dye.Detail, 0f, 0.28f, 0f, 0.056f, 0.035f, 0.056f);
                    break;
                case "CannedFood":
                    Part(Dye.Hair, 0f, 0f, 0f, 0.15f, 0.17f, 0.15f);
                    Part(Dye.Blood, 0f, 0.025f, 0f, 0.156f, 0.12f, 0.156f);
                    Part(Dye.Detail, 0f, 0.065f, 0f, 0.158f, 0.04f, 0.158f);
                    break;
                case "RawMeat":
                case "CookedMeat":
                    Dye meat = name == "RawMeat" ? Dye.Blood : Dye.Trousers;
                    Part(meat, 0f, 0f, 0f, 0.26f, 0.07f, 0.18f, 0.012f);
                    Part(meat, 0.05f, 0.01f, 0.05f, 0.14f, 0.075f, 0.14f, 0.012f);
                    Part(Dye.Skin, -0.05f, 0.068f, -0.02f, 0.06f, 0.012f, 0.05f);
                    Part(Dye.Skin, -0.16f, 0.02f, 0f, 0.09f, 0.03f, 0.035f);
                    break;
                case "Nails":
                    Part(Dye.Trousers, 0f, 0f, 0f, 0.2f, 0.09f, 0.14f);
                    Part(Dye.Skin, 0f, 0.02f, 0.071f, 0.12f, 0.05f, 0.004f);
                    for (int i = 0; i < 7; i++) Part(Dye.Hair, -0.07f + i * 0.023f, 0.09f, (i % 3 - 1) * 0.03f, 0.009f, 0.03f + i % 2 * 0.015f, 0.009f);
                    break;
                case "DuctTape":
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Part(Dye.Hair, s * 0.075f, 0f, 0f, 0.045f, 0.075f, 0.12f);
                        Part(Dye.Hair, 0f, 0f, s * 0.075f, 0.12f, 0.075f, 0.045f);
                        Part(Dye.Hair, s * 0.055f, 0f, 0.055f, 0.05f, 0.075f, 0.05f);
                        Part(Dye.Hair, s * 0.055f, 0f, -0.055f, 0.05f, 0.075f, 0.05f);
                    }

                    break;
                case "Gunpowder":
                    Part(Dye.Dark, 0f, 0f, 0f, 0.14f, 0.2f, 0.14f);
                    Part(Dye.Blood, 0f, 0.06f, 0f, 0.145f, 0.07f, 0.145f);
                    Part(Dye.Detail, 0f, 0.2f, 0f, 0.1f, 0.03f, 0.1f);
                    break;
                case "EmptyBottle":
                    Part(Dye.Shoes, 0f, 0f, 0f, 0.1f, 0.18f, 0.1f);
                    Part(Dye.Shoes, 0f, 0.18f, 0f, 0.045f, 0.1f, 0.045f);
                    break;
                case "Leather":
                    Part(Dye.Trousers, 0f, 0f, 0f, 0.36f, 0.025f, 0.28f);
                    Part(Dye.Trousers, 0.01f, 0.025f, -0.01f, 0.3f, 0.025f, 0.22f);
                    Part(Dye.Dark, 0.01f, 0.05f, -0.01f, 0.29f, 0.006f, 0.02f);
                    break;
                case "Herbs":
                    for (int i = 0; i < 7; i++) Part(Dye.Shoes, (i - 3) * 0.022f, 0f, (i % 3 - 1) * 0.03f, 0.03f, 0.1f + i % 3 * 0.04f, 0.03f, 0.01f);
                    Part(Dye.Trousers, 0f, 0.02f, 0f, 0.15f, 0.025f, 0.1f);
                    break;
                case "Vegetables":
                    Part(Dye.Detail, -0.06f, 0f, 0f, 0.07f, 0.07f, 0.22f, 0.02f);
                    Part(Dye.Shoes, -0.06f, 0.02f, 0.14f, 0.05f, 0.03f, 0.07f);
                    Part(Dye.Blood, 0.07f, 0f, 0.03f, 0.1f, 0.1f, 0.1f, 0.02f);
                    Part(Dye.Shoes, 0.07f, 0.1f, 0.03f, 0.04f, 0.02f, 0.04f);
                    break;
                case "HerbalTea":
                    Part(Dye.Hair, 0f, 0f, 0f, 0.12f, 0.13f, 0.12f);
                    Part(Dye.Shoes, 0f, 0.13f, 0f, 0.1f, 0.006f, 0.1f);
                    Part(Dye.Hair, 0.08f, 0.03f, 0f, 0.05f, 0.07f, 0.02f);
                    break;
                case "Stew":
                    Part(Dye.Dark, 0f, 0f, 0f, 0.24f, 0.12f, 0.24f);
                    Part(Dye.Trousers, 0f, 0.12f, 0f, 0.21f, 0.008f, 0.21f);
                    Part(Dye.Detail, 0.04f, 0.126f, 0.03f, 0.04f, 0.015f, 0.04f);
                    Part(Dye.Blood, -0.05f, 0.126f, -0.02f, 0.05f, 0.015f, 0.04f);
                    Part(Dye.Hair, 0.15f, 0.08f, 0f, 0.08f, 0.02f, 0.04f);
                    break;
                case "Cloth":
                    Part(Dye.Shirt, 0f, 0f, 0f, 0.3f, 0.035f, 0.22f);
                    Part(Dye.Skin, 0.006f, 0.035f, 0.004f, 0.29f, 0.035f, 0.21f);
                    Part(Dye.Shirt, -0.005f, 0.07f, 0f, 0.28f, 0.035f, 0.205f, 0.006f);
                    break;
                case "Scrap":
                    Part(Dye.Hair, 0f, 0f, 0f, 0.3f, 0.02f, 0.19f);
                    Part(Dye.Dark, 0.06f, 0.02f, -0.02f, 0.05f, 0.04f, 0.32f);
                    Part(Dye.Hair, -0.08f, 0.02f, 0.05f, 0.11f, 0.06f, 0.11f);
                    Part(Dye.Detail, -0.08f, 0.08f, 0.05f, 0.05f, 0.02f, 0.05f);
                    Part(Dye.Trousers, 0f, 0.02f, -0.12f, 0.24f, 0.03f, 0.035f);
                    break;
                case "Wood":
                    foreach (float x in new[] { -0.095f, 0f, 0.095f }) Part(Dye.Trousers, x, 0f, x * 0.2f, 0.085f, 0.045f, 0.6f);
                    foreach (float x in new[] { -0.05f, 0.05f }) Part(Dye.Trousers, x, 0.045f, -x * 0.5f, 0.085f, 0.045f, 0.56f);
                    Part(Dye.Dark, 0f, 0f, 0.13f, 0.29f, 0.094f, 0.02f);
                    break;
                case "PistolAmmo":
                case "RifleAmmo":
                case "ShotgunShells":
                    Dye box = name == "PistolAmmo" ? Dye.Trousers : name == "RifleAmmo" ? Dye.Shoes : Dye.Blood;
                    Part(box, 0f, 0f, 0f, 0.22f, 0.11f, 0.15f);
                    Part(Dye.Skin, 0f, 0.03f, 0.076f, 0.13f, 0.05f, 0.004f);
                    for (int i = 0; i < 8; i++)
                    {
                        float x = -0.075f + i % 4 * 0.05f, z = i < 4 ? -0.035f : 0.035f;
                        Part(name == "ShotgunShells" ? Dye.Blood : Dye.Detail, x, 0.11f, z, 0.032f, name == "RifleAmmo" ? 0.07f : 0.035f, 0.032f, 0.006f);
                    }

                    break;
                case "FuelCan":
                    Part(Dye.Blood, 0f, 0f, 0f, 0.17f, 0.36f, 0.3f);
                    foreach (float s in new[] { -1f, 1f }) Part(Dye.Dark, s * 0.086f, 0.07f, 0f, 0.004f, 0.2f, 0.17f);
                    foreach (float z in new[] { -0.09f, 0.05f }) Part(Dye.Blood, 0f, 0.36f, z, 0.05f, 0.05f, 0.03f);
                    Part(Dye.Blood, 0f, 0.41f, -0.02f, 0.05f, 0.025f, 0.17f);
                    Part(Dye.Dark, 0f, 0.36f, 0.11f, 0.06f, 0.06f, 0.06f);
                    break;
                case "SmallBag":
                case "Backpack":
                case "HikingPack":
                    float size = name == "SmallBag" ? 0.75f : name == "Backpack" ? 1f : 1.25f;
                    Dye cloth = name == "SmallBag" ? Dye.Trousers : name == "Backpack" ? Dye.Shoes : Dye.Blood;
                    Part(cloth, 0f, 0f, 0f, 0.32f * size, 0.36f * size, 0.18f * size, 0.02f);
                    Part(cloth, 0f, 0.02f, 0.11f * size, 0.22f * size, 0.17f * size, 0.07f * size, 0.01f);
                    Part(Dye.Dark, 0f, 0.27f * size, 0f, 0.33f * size, 0.025f, 0.19f * size);
                    Part(Dye.Detail, 0f, 0.13f * size, 0.146f * size, 0.04f, 0.03f, 0.008f);
                    foreach (float s in new[] { -1f, 1f }) Part(Dye.Dark, s * 0.08f * size, 0.03f, -0.1f * size, 0.045f, 0.3f * size, 0.02f);
                    if (name == "HikingPack") Part(Dye.Shirt, 0f, 0.45f, 0f, 0.42f, 0.12f, 0.12f, 0.01f);
                    break;
                case "ArmorVest":
                    Part(Dye.Dark, 0f, 0f, 0f, 0.4f, 0.09f, 0.36f, 0.01f);
                    foreach (float s in new[] { -1f, 1f }) Part(Dye.Dark, s * 0.12f, 0.01f, 0.23f, 0.09f, 0.06f, 0.12f);
                    for (int i = 0; i < 3; i++) Part(Dye.Hair, -0.12f + i * 0.12f, 0.09f, -0.07f, 0.1f, 0.035f, 0.13f, 0.005f);
                    break;
                case "ArmorHelmet":
                    Part(Dye.Shoes, 0f, 0.02f, 0f, 0.27f, 0.11f, 0.31f);
                    Part(Dye.Shoes, 0f, 0.13f, 0f, 0.25f, 0.06f, 0.28f, 0.035f);
                    Part(Dye.Shoes, 0f, 0.05f, 0.16f, 0.22f, 0.025f, 0.05f);
                    foreach (float s in new[] { -1f, 1f }) Part(Dye.Dark, s * 0.125f, 0f, 0.03f, 0.02f, 0.05f, 0.03f);
                    break;
                default:
                    Part(Dye.Trousers, 0f, 0f, 0f, 0.36f, 0.22f, 0.32f, 0.03f);
                    Part(Dye.Dark, 0f, 0.22f, 0f, 0.08f, 0.03f, 0.08f);
                    Part(Dye.Trousers, 0f, 0.25f, 0f, 0.13f, 0.06f, 0.13f);
                    break;
            }

            return model.Shape;
        }

        private void Joint(Bone bone, float x, float y, float z) => joints[(int)bone] = (x, y, z);

        private void Box(Bone bone, Dye dye, float x, float bottom, float z, float width, float height, float depth,
            (float, float) taper = default)
        {
            int first = Shape.Uvs.Count;
            Shape.AddBox(x, bottom, z, width, height, depth, taper);
            Paint(bone, dye, first);
        }

        private void Blob(Bone bone, Dye dye, float x, float y, float z, float radius, float height, int seed)
        {
            int first = Shape.Uvs.Count;
            Shape.AddBlob(x, y, z, radius, height, seed);
            Paint(bone, dye, first);
        }

        private void Paint(Bone bone, Dye dye, int first)
        {
            for (int i = first; i < Shape.Uvs.Count; i += 2)
            {
                Shape.Uvs[i] = ((int)dye + 0.5f) / Dyes;
                Shape.Uvs[i + 1] = 0.5f / Outfits.Rows;
                Weights.Add(bone);
            }
        }
    }

    /// <summary>The colours that figures wear. Each one is a row of the palette and a material.</summary>
    public static class Outfits
    {
        public const int Rows = 64;

        // Skin, hair, shirt, trousers, shoes, detail, dark, blood.
        private static readonly (string Name, string Colors)[] All =
        {
            ("Player1", "c99c7a 3a2a20 5f5b3d 454338 3f2c1f b7a98c 1f1f1e 7a2a22"),
            ("Player2", "8d6148 1f1a18 6e4c31 3b3f46 33271f 9a9484 1f1f22 40576b"),
            ("Player3", "d8b08e 7a5530 4b575e 4d4539 463122 c2b79f 1f1f22 8c6a2c"),
            ("Player4", "b98564 2a2320 63403a 3c3f38 2f241d a8a394 1f1f22 6f7450"),
            ("Zombie1", "8f9582 2c2620 7b4038 3f434d 26221f e6dfa6 141414 7a120d"),
            ("Zombie2", "9a9c8a 5a4a30 4d6172 4b4436 26221f e6dfa6 141414 7a120d"),
            ("Zombie3", "868d7e 24211d 6e6a5c 34373d 2b241d e6dfa6 141414 7a120d"),
            ("Zombie4", "989e8a 6a6458 596b45 5a5348 26221f e6dfa6 141414 7a120d"),
            ("Zombie5", "8b9284 2c2622 a0702c 3a3a44 2b241d e6dfa6 141414 7a120d"),
            ("Zombie6", "92957f 47382a 6a4468 484c50 26221f e6dfa6 141414 7a120d"),
            ("ZombieCop", "8f9582 24211d 2c3a5c 1d2330 131313 e2c25a 0f0f10 7a120d"),
            ("ZombieMedic", "9a9c8a 5a4a30 b9cfcb 6fa09c c9c6bc e6dfa6 141414 8f140e"),
            ("ZombieWorker", "8b9284 2c2622 c06a22 3a4050 3a2c1c e8c62c 141414 7a120d"),
            ("ZombieSuit", "9a9c8a 2c2622 2d2f36 26282e 141210 e6dfa6 101010 8f140e"),
            ("Runner", "a3a58c 2a2622 8a2f2a 2e333c b8b4a8 f0d060 141414 86140f"),
            ("Screamer", "c2c6ba dcd8cc b9b6ac 8f8d86 8a7f72 f2f0e0 100c0c 9a1610"),
            ("Tank", "7d8574 201d1a 3a3d42 2c2e33 1c1a18 ead9a0 111111 80120d"),
            ("Bloater", "a7a878 3c3624 8d8a58 4d4a3a 26221f d9d27a 141414 8a2412"),
            ("Stalker", "5e645c 141414 1f2124 191a1d 111111 ff5a2a 08080a a01810"),
            ("Deer", "c9b48e 5f4330 8a6040 6b4a32 2a2018 b49a78 1c1512 6a1f1a"),
            ("InfectedDeer", "b8ab8c 3f3a2c 5d5a44 6b4a32 2a2018 6f6a54 1c1512 7a1a12"),
            ("Wolf", "c9c2b2 3f4044 6c6c6e 6b4a32 2a2018 98958c 16161a 6a1f1a"),
            ("InfectedWolf", "b8b09a 2c2e2a 4c5048 6b4a32 2a2018 66685a 141414 8a1a12"),
            ("Bear", "c9b48e 2c1f18 463225 6b4a32 1f1712 6b5038 120e0c 6a1f1a"),
            ("InfectedBear", "b8ab8c 23231c 3a3c30 6b4a32 1f1712 54543f 120e0c 8a1a12"),
            ("Boar", "ded3b8 1d1814 4d3f33 6b4a32 1c1714 3f342b 120e0c 6a1f1a"),
            ("Leopard", "d9c7a0 2b2118 b98a4a 6b4a32 1f1712 d8c49a 14110e 6a1f1a"),
            ("Snake", "c8b27a 3d3322 7d7440 6b4a32 1f1712 b9ad76 15120d 8c2a22"),
            ("Rabbit", "d8c8b0 6e5a47 8b7560 6b4a32 1f1712 d9d0c0 15120f 6a1f1a"),
            ("Lurker", "a9ab9f 0c0c0d 19181b 131214 0d0d0d e9e4cc 050505 5e0f0c"),
            // In the order of Role.
            ("Role1", "c99c7a 2a2320 28344f 232a38 1c1a19 b9a24e 151619 3a4866"),
            ("Role2", "d8b08e 5a3d28 c9cdc4 5a6b74 4a3a2e 7fa6a0 26282b a5352a"),
            ("Role3", "b98564 1f1a18 a8602a 3f4a56 3a2a1e c9b48a 1f1f22 4a5a66"),
            ("Role4", "8d6148 3a2a20 6a5a42 4b4a3c 4a3322 a59a80 211f1d 7d3b24"),
            ("Role5", "c99c7a 6a4426 8f7a34 4a4334 26211d d8d24a 1b1b1c 9a3020"),
            ("Role6", "d8b08e 7a5530 4a5334 5a4d36 3e2c1e 8d8a5c 1f201c b0622a"),
            ("Weapon", "b4b8ba 4a4e52 7a5636 6b4a32 2a2018 a8894c 232426 6a1f1a"),
            // Skin is not used. Hair is the blanket and Shoes the mat.
            ("GearSmallBag", "c99c7a c9b276 6d5a3c 7f6a48 4d6a78 c9a14a 4e3f29 6a1f1a"),
            ("GearBackpack", "c99c7a c9b276 4f6340 5f754d 4d6a78 c9a14a 2f3a27 6a1f1a"),
            ("GearHikingPack", "c99c7a c9b276 a5482a b9572f 4d6a78 c9a14a 2a2523 6a1f1a"),
            ("GearVest", "c99c7a c9b276 2b323b 38414c 4d6a78 c9a14a 1a1d21 6a1f1a"),
            ("GearHelmet", "c99c7a c9b276 4a5240 3a4133 4d6a78 c9a14a 1f1f1c 6a1f1a"),
            ("Things", "e4e0d4 868d92 4583b4 8f6239 5b6a42 cda64e 26272a a8322b")
        };

        public static int Count => All.Length;

        public static string NameOf(int row) => All[row].Name;

        /// <summary>Row of an outfit by name.</summary>
        public static int Find(string name)
        {
            int row = Array.FindIndex(All, outfit => outfit.Name == name);
            if (row < 0) throw new ArgumentException($"No outfit is called {name}", nameof(name));
            return row;
        }

        /// <summary>Colour from 0 to 255 per part.</summary>
        public static (byte R, byte G, byte B) ColorOf(int row, int dye)
        {
            int color = Convert.ToInt32(All[row].Colors.Split(' ')[dye], 16);
            return ((byte)(color >> 16), (byte)(color >> 8), (byte)color);
        }
    }
}

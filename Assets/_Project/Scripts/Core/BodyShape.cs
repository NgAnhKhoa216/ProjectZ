using System;

namespace ProjectZ.Core
{
    /// <summary>
    /// The picture of a body for the health screen, made of rounded limbs. It is seen from the front, so
    /// its left side is on the right. Positions count from the upper left corner.
    /// </summary>
    public static class BodyShape
    {
        public const int Width = 110;
        public const int Height = 230;

        /// <summary>How far next to a part a click still counts.</summary>
        private const float ClickMargin = 5f;

        // From one point to another, with a radius at each. The left side is a mirror image.
        private static readonly (BodyPart Part, float X0, float Y0, float R0, float X1, float Y1, float R1)[] Limbs =
        {
            (BodyPart.Head, 55f, 18f, 11.5f, 55f, 27f, 9f), (BodyPart.Head, 55f, 34f, 5.5f, 55f, 44f, 6.5f),
            (BodyPart.Chest, 41f, 57f, 8f, 69f, 57f, 8f), (BodyPart.Chest, 55f, 66f, 18f, 55f, 82f, 15.5f),
            (BodyPart.Stomach, 55f, 98f, 14.5f, 55f, 108f, 16f), (BodyPart.Stomach, 47f, 115f, 9.5f, 63f, 115f, 9.5f),
            (BodyPart.RightArm, 32f, 61f, 7f, 25f, 95f, 5.6f), (BodyPart.RightArm, 25f, 95f, 5.6f, 17f, 128f, 4f),
            (BodyPart.RightArm, 16f, 133f, 5f, 14f, 141f, 3.6f),
            (BodyPart.RightLeg, 45f, 130f, 9.6f, 43f, 168f, 7f), (BodyPart.RightLeg, 43f, 168f, 7f, 42f, 210f, 4.4f),
            (BodyPart.RightLeg, 42f, 215f, 4.6f, 36f, 219f, 3.6f)
        };

        /// <summary>From a place to the edge of a part. Negative inside.</summary>
        public static float Distance(BodyPart part, float x, float y)
        {
            bool isLeft = part == BodyPart.LeftArm || part == BodyPart.LeftLeg;
            if (isLeft)
            {
                x = Width - x;
                part = part == BodyPart.LeftArm ? BodyPart.RightArm : BodyPart.RightLeg;
            }

            float nearest = float.PositiveInfinity;
            foreach (var limb in Limbs)
            {
                if (limb.Part != part) continue;
                float dx = limb.X1 - limb.X0, dy = limb.Y1 - limb.Y0;
                float along = ((x - limb.X0) * dx + (y - limb.Y0) * dy) / (dx * dx + dy * dy);
                along = Math.Max(0f, Math.Min(1f, along));
                float ox = x - limb.X0 - dx * along, oy = y - limb.Y0 - dy * along;
                float radius = limb.R0 + (limb.R1 - limb.R0) * along;
                nearest = Math.Min(nearest, (float)Math.Sqrt(ox * ox + oy * oy) - radius);
            }

            return nearest;
        }

        /// <summary>The part at a place, or null next to the body.</summary>
        public static BodyPart? PartAt(float x, float y)
        {
            BodyPart? found = null;
            float nearest = ClickMargin;
            for (int i = 0; i < Wounds.PartCount; i++)
            {
                float distance = Distance((BodyPart)i, x, y);
                if (distance >= nearest) continue;
                nearest = distance;
                found = (BodyPart)i;
            }

            return found;
        }
    }
}

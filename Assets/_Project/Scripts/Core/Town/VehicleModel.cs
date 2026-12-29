using System;
using ProjectZ.Core;

namespace ProjectZ.TownPlan
{
    /// <summary>Everything that can be driven, around its own middle on the ground, and looking along z.</summary>
    public static class VehicleModel
    {
        private static readonly float[] Sides = { -1f, 1f };

        /// <param name="kind">Which one.</param>
        /// <param name="paint">Of the body.</param>
        public static TownModel.Model Of(VehicleKind kind, Look paint)
        {
            var model = new TownModel.Model();
            MeshShape body = model.Of(paint), dark = model.Of(Look.DarkMetal), glass = model.Of(Look.Glass);
            VehicleSpec spec = VehicleSpec.Of(kind);
            float wide = spec.Width, front = spec.Length / 2f;
            switch (kind)
            {
                case VehicleKind.Sedan:
                    body.AddBox(0f, 0.3f, 0f, wide, 0.32f, 4.3f, (0.02f, 0.05f));
                    body.AddBox(0f, 0.62f, 0f, wide - 0.05f, 0.2f, 4.2f, (0.05f, 0.1f));
                    Cabin(-0.2f, 0.82f, 2.35f, 0.5f, 0.5f);
                    // Lines of the bonnet and the boot.
                    dark.AddBox(0f, 0.815f, 1.02f, wide - 0.4f, 0.012f, 0.02f);
                    dark.AddBox(0f, 0.815f, -1.52f, wide - 0.4f, 0.012f, 0.02f);
                    Doors(0.36f, 0.42f, 0.78f, -0.2f, -1.12f);
                    Ends(0.34f, 0.6f);
                    Wheels(0.34f, 1.36f, -1.36f);
                    break;

                case VehicleKind.Pickup:
                    body.AddBox(0f, 0.42f, 0f, wide, 0.3f, 5f, (0.02f, 0.03f));
                    body.AddBox(0f, 0.72f, 1.62f, wide - 0.04f, 0.3f, 1.7f, (0.06f, 0.08f));
                    body.AddBox(0f, 0.72f, 0.1f, wide - 0.04f, 0.3f, 1.4f);
                    Cabin(0.08f, 1.02f, 1.45f, 0.56f, 0.3f);
                    // The bed is open, with something left in it.
                    foreach (float side in Sides) body.AddBox(side * (wide / 2f - 0.08f), 0.72f, -1.58f, 0.1f, 0.36f, 1.92f);
                    body.AddBox(0f, 0.72f, -2.49f, wide - 0.06f, 0.36f, 0.08f);
                    dark.AddBox(0f, 0.72f, -1.55f, wide - 0.3f, 0.03f, 1.8f);
                    model.Of(Look.Planks).AddBox(0.4f, 0.75f, -1.9f, 0.6f, 0.4f, 0.6f);
                    model.Of(Look.Rubber).AddCylinder(-0.45f, 0.87f, -1.75f, 0.33f, 0.22f, 1, 10);
                    // A bar over the cabin.
                    foreach (float side in Sides) dark.AddBox(side * 0.8f, 1.08f, -0.78f, 0.06f, 0.6f, 0.06f);
                    dark.AddBox(0f, 1.64f, -0.78f, 1.66f, 0.06f, 0.06f);
                    Doors(0.48f, 0.52f, 0.72f, 0.05f, 0.05f);
                    Ends(0.46f, 0.76f);
                    Wheels(0.4f, 1.62f, -1.55f);
                    break;

                case VehicleKind.Van:
                    body.AddBox(0f, 0.38f, 0f, wide, 0.6f, 5f, (0.02f, 0.03f));
                    // The box behind, with a sloping front.
                    body.AddBox(0f, 0.98f, -0.55f, wide - 0.05f, 1.14f, 3.85f, (0.07f, 0.05f));
                    glass.AddBox(0f, 0.98f, 1.55f, wide - 0.12f, 0.72f, 1.1f, (0.1f, 0.42f));
                    body.AddBox(0f, 1.68f, 1.18f, wide - 0.3f, 0.3f, 0.5f, (0.06f, 0.14f));
                    foreach (float side in Sides)
                    {
                        glass.AddBox(side * (wide / 2f - 0.05f), 1.22f, 0.72f, 0.05f, 0.5f, 0.8f, (0f, 0.03f));
                        dark.AddBox(side * (wide / 2f - 0.005f), 0.5f, -0.02f, 0.02f, 1.3f, 0.025f);
                        dark.AddBox(side * (wide / 2f - 0.005f), 1.1f, -0.95f, 0.025f, 0.04f, 1.7f);
                        glass.AddBox(side * 0.45f, 1.28f, -2.46f, 0.6f, 0.45f, 0.05f);
                    }

                    dark.AddBox(0f, 0.5f, -2.5f, 0.025f, 1.45f, 0.04f);
                    foreach (float z in new[] { -1.9f, -0.9f, 0.1f }) dark.AddBox(0f, 2.12f, z, wide - 0.3f, 0.05f, 0.06f);
                    Ends(0.4f, 0.72f);
                    Wheels(0.37f, 1.62f, -1.58f);
                    break;

                case VehicleKind.Truck:
                    // The cabin over the engine.
                    body.AddBox(0f, 0.62f, 2.72f, wide - 0.05f, 0.85f, 1.7f, (0.02f, 0.02f));
                    glass.AddBox(0f, 1.47f, 2.72f, wide - 0.12f, 0.72f, 1.62f, (0.05f, 0.12f));
                    body.AddBox(0f, 2.17f, 2.66f, wide - 0.16f, 0.16f, 1.44f, (0.08f, 0.1f));
                    foreach (float side in Sides) body.AddBox(side * (wide / 2f - 0.1f), 1.47f, 2f, 0.12f, 0.72f, 0.16f);
                    dark.AddBox(0f, 0.72f, 3.57f, 1.3f, 0.55f, 0.05f);
                    foreach (float side in Sides) model.Of(Look.Trim).AddBox(side * 0.92f, 0.92f, 3.57f, 0.36f, 0.22f, 0.06f);
                    // The frame, the tank and a tall exhaust.
                    dark.AddBox(0f, 0.6f, -0.6f, 1f, 0.24f, 5.7f);
                    model.Of(Look.MetalSheet).AddCylinder(-1.02f, 0.62f, 1.05f, 0.27f, 0.95f, 2, 10);
                    model.Of(Look.MetalSheet).AddCylinder(0.98f, 1.85f, 1.72f, 0.07f, 2f, 1, 8);
                    // The load under a canvas over ribs.
                    model.Of(Look.Planks).AddBox(0f, 0.86f, -1.15f, wide, 0.5f, 4.85f);
                    MeshShape canvas = model.Of(paint == Look.ArmyGreen ? Look.ArmyGreen : Look.Goods);
                    canvas.AddBox(0f, 1.36f, -1.15f, wide - 0.04f, 1.1f, 4.75f);
                    canvas.AddBox(0f, 2.46f, -1.15f, wide - 0.04f, 0.34f, 4.75f, (0.42f, 0.02f));
                    for (int i = 0; i < 5; i++)
                    {
                        float z = 1.15f - i * 1.15f;
                        foreach (float side in Sides) canvas.AddBox(side * (wide / 2f - 0.01f), 1.36f, z, 0.04f, 1.12f, 0.09f);
                    }

                    Ends(0.5f, 0.92f);
                    Wheels(0.5f, 2.55f, -1.5f, -2.75f);
                    break;

                case VehicleKind.Motorbike:
                    foreach (float z in new[] { 0.74f, -0.7f })
                    {
                        model.Of(Look.Rubber).AddCylinder(0f, 0.33f, z, 0.33f, 0.13f, 0, 14);
                        model.Of(Look.MetalSheet).AddCylinder(0f, 0.33f, z, 0.17f, 0.15f, 0, 10);
                        body.AddBox(0f, 0.62f, z - 0.03f, 0.16f, 0.05f, 0.42f, (0.02f, 0.1f));
                    }

                    // Engine, exhaust, tank and seat.
                    dark.AddBox(0f, 0.28f, 0.03f, 0.27f, 0.32f, 0.46f, (0.03f, 0.05f));
                    model.Of(Look.MetalSheet).AddCylinder(0.03f, 0.55f, 0.08f, 0.1f, 0.3f, 0, 8);
                    model.Of(Look.MetalSheet).AddCylinder(0.19f, 0.32f, -0.5f, 0.055f, 0.85f, 2, 8);
                    dark.AddBox(0f, 0.55f, -0.1f, 0.12f, 0.12f, 1.05f);
                    body.AddBox(0f, 0.66f, 0.2f, 0.3f, 0.23f, 0.52f, (0.05f, 0.1f));
                    model.Of(Look.Rubber).AddBox(0f, 0.68f, -0.42f, 0.27f, 0.1f, 0.78f, (0.03f, 0.04f));
                    body.AddBox(0f, 0.6f, -0.86f, 0.2f, 0.13f, 0.24f, (0.04f, 0.05f));
                    // The fork in steps, handlebars, mirrors and lamps.
                    foreach (float side in Sides)
                    {
                        for (int i = 0; i < 4; i++) dark.AddBox(side * 0.1f, 0.33f + i * 0.17f, 0.74f - i * 0.055f, 0.035f, 0.19f, 0.06f);
                        dark.AddBox(side * 0.24f, 1f, 0.46f, 0.24f, 0.035f, 0.04f);
                        model.Of(Look.Rubber).AddBox(side * 0.33f, 0.99f, 0.44f, 0.11f, 0.05f, 0.05f);
                        dark.AddBox(side * 0.27f, 1.03f, 0.5f, 0.1f, 0.07f, 0.02f);
                    }

                    dark.AddBox(0f, 0.96f, 0.52f, 0.26f, 0.05f, 0.07f);
                    dark.AddBox(0f, 0.82f, 0.64f, 0.19f, 0.18f, 0.12f, (0.02f, 0.02f));
                    model.Of(Look.Trim).AddBox(0f, 0.84f, 0.71f, 0.14f, 0.13f, 0.03f);
                    model.Of(Look.Hydrant).AddBox(0f, 0.66f, -0.99f, 0.12f, 0.05f, 0.03f);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }

            return model;

            // Glass all around, a roof on four posts, and mirrors.
            void Cabin(float z, float bottom, float length, float height, float slope)
            {
                glass.AddBox(0f, bottom, z, wide - 0.12f, height, length, (0.13f, slope));
                body.AddBox(0f, bottom + height - 0.02f, z, wide - 0.36f, 0.06f, length - slope * 2f + 0.06f, (0.02f, 0.02f));
                foreach (float side in Sides)
                {
                    // Between the doors, leaning with the glass.
                    for (int i = 0; i < 3; i++)
                    {
                        body.AddBox(side * (wide / 2f - 0.075f - i * 0.045f), bottom + i * height / 3f, z, 0.05f, height / 3f + 0.01f, 0.09f);
                    }

                    dark.AddBox(side * (wide / 2f + 0.04f), bottom + 0.05f, z + length / 2f - slope * 0.75f, 0.14f, 0.11f, 0.07f);
                }
            }

            void Doors(float bottom, float height, params float[] lines)
            {
                foreach (float side in Sides)
                {
                    foreach (float z in lines)
                    {
                        dark.AddBox(side * (wide / 2f - 0.012f), bottom, z, 0.03f, height, 0.02f);
                        dark.AddBox(side * (wide / 2f + 0.002f), bottom + height * 0.72f, z + 0.16f, 0.03f, 0.03f, 0.13f);
                    }
                }
            }

            // Bumpers, lamps, grille and number plates.
            void Ends(float bumper, float lamps)
            {
                foreach (float end in Sides)
                {
                    float z = end * front;
                    dark.AddBox(0f, bumper, z - end * 0.07f, wide * 0.97f, 0.17f, 0.16f);
                    model.Of(Look.RoadLine).AddBox(0f, bumper + 0.02f, z + end * 0.015f, 0.42f, 0.11f, 0.02f);
                    foreach (float side in Sides)
                    {
                        model.Of(end > 0f ? Look.Trim : Look.Hydrant).AddBox(side * wide * 0.37f, lamps, z - end * 0.09f, 0.32f, 0.14f, 0.08f);
                    }
                }

                dark.AddBox(0f, lamps, front - 0.09f, wide * 0.42f, 0.14f, 0.06f);
            }

            void Wheels(float radius, params float[] places)
            {
                foreach (float z in places)
                {
                    foreach (float side in Sides)
                    {
                        float x = side * (wide / 2f - 0.1f);
                        dark.AddBox(x, radius * 0.9f, z, 0.215f, radius * 1.25f, radius * 2.5f, (0f, radius * 0.45f));
                        model.Of(Look.Rubber).AddCylinder(x + side * 0.02f, radius, z, radius, 0.24f, 0, 14);
                        model.Of(Look.MetalSheet).AddCylinder(x + side * 0.03f, radius, z, radius * 0.55f, 0.24f, 0, 8);
                    }
                }
            }
        }
    }
}

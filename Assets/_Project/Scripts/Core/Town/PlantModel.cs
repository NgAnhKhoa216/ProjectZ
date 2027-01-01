using System;

namespace ProjectZ.TownPlan
{
    /// <summary>The large things of factories, prisons, shops and the power plant, made like those of ThingModel.</summary>
    internal static class PlantModel
    {
        private static readonly float[] Two = { -1f, 1f };

        // None of them is the colour of the box behind it.
        private static readonly Look[] Goods = { Look.CarRed, Look.Goods, Look.CarBlue, Look.LeavesGold, Look.Trim, Look.SidingGreen };

        public static void Add(TownModel.Model model, BlockKind kind, float w, float d, float h, int variant, int seed)
        {
            float back = d / 2f, front = -d / 2f;
            switch (kind)
            {
                case BlockKind.BunkBed:
                    foreach (float s in Two) foreach (float t in Two) P(Look.DarkMetal, s * (w / 2f - 0.03f), 0f, t * (d / 2f - 0.03f), 0.06f, h, 0.06f);
                    foreach (float y in new[] { 0.36f, h - 0.42f })
                    {
                        P(Look.DarkMetal, 0f, y, 0f, w - 0.02f, 0.05f, d - 0.02f);
                        P(Look.Plaster, 0f, y + 0.05f, 0f, w - 0.12f, 0.13f, d - 0.12f);
                        P(variant == 1 ? Look.ArmyGreen : Look.CarBlue, 0f, y + 0.18f, -d * 0.16f, w - 0.1f, 0.04f, d * 0.6f);
                        P(Look.Trim, 0f, y + 0.18f, back - 0.26f, w * 0.6f, 0.09f, 0.3f, (0.03f, 0.04f));
                    }

                    for (int i = 0; i < 4; i++) P(Look.MetalSheet, w / 2f + 0.02f, 0.3f + i * 0.3f, front + 0.25f, 0.03f, 0.03f, 0.3f);
                    break;

                case BlockKind.CellBars:
                    for (float x = -w / 2f + 0.06f; x < w / 2f; x += 0.16f) model.Of(Look.DarkMetal).AddCylinder(x, h / 2f, 0f, 0.022f, h, 1, 5);
                    foreach (float y in new[] { 0f, h * 0.45f, h - 0.08f }) P(Look.DarkMetal, 0f, y, 0f, w, 0.08f, 0.07f);
                    break;

                case BlockKind.TallRack:
                    foreach (float s in Two) foreach (float t in Two) P(Look.CarBlue, s * (w / 2f - 0.05f), 0f, t * (d / 2f - 0.05f), 0.09f, h, 0.09f);
                    for (int row = 0; row < 3; row++)
                    {
                        float y = 0.1f + row * (h - 0.2f) / 3f;
                        foreach (float t in Two) P(Look.CarRust, 0f, y, t * (d / 2f - 0.05f), w - 0.19f, 0.1f, 0.05f);
                        P(Look.Planks, 0f, y + 0.1f, 0f, w - 0.02f, 0.035f, d - 0.24f);
                        for (int i = 0; i < 3; i++)
                        {
                            float roll = Roll(seed + row * 11 + i);
                            if (roll < 0.22f) continue;
                            float tall = 0.3f + 0.36f * roll, x = (i - 1) * w * 0.31f;
                            P(roll > 0.72f ? Goods[(row + i + variant) % Goods.Length] : Look.Cardboard, x, y + 0.135f, 0.02f, w * 0.27f, tall, d * 0.66f);
                            if (roll < 0.6f) P(Look.Goods, x, y + 0.135f + tall, 0.02f, w * 0.06f, 0.006f, d * 0.67f);
                        }
                    }

                    break;

                case BlockKind.Conveyor:
                    P(Look.Rubber, 0f, h - 0.13f, 0f, w - 0.1f, 0.06f, d - 0.24f);
                    foreach (float s in Two) P(Look.RoadLine, 0f, h - 0.2f, s * (d / 2f - 0.05f), w, 0.18f, 0.08f);
                    for (float x = -w / 2f + 0.3f; x < w / 2f; x += 1.1f) foreach (float s in Two) P(Look.DarkMetal, x, 0f, s * (d / 2f - 0.06f), 0.07f, h - 0.2f, 0.07f);
                    foreach (float s in Two) model.Of(Look.MetalSheet).AddCylinder(s * (w / 2f - 0.07f), h - 0.12f, 0f, 0.085f, d - 0.26f, 2, 8);
                    for (int i = 0; i < (int)(w / 1.3f); i++)
                    {
                        float roll = Roll(seed + i * 5), size = 0.3f + 0.24f * roll;
                        if (roll > 0.25f) P(i % 2 == variant % 2 ? Look.Cardboard : Look.DarkMetal, -w / 2f + 0.8f + i * 1.3f, h - 0.07f, (roll - 0.6f) * 0.2f, size, size * 0.8f, size);
                    }

                    break;

                case BlockKind.Press:
                    // A frame with a stamp in it, a control box and yellow stripes at the floor.
                    P(Look.DarkMetal, 0f, 0f, 0f, w, 0.3f, d);
                    P(Look.SidingBlue, 0f, 0.3f, 0f, w * 0.72f, h * 0.28f, d * 0.8f);
                    foreach (float s in Two) P(Look.SidingBlue, s * w * 0.3f, 0.3f + h * 0.28f, 0f, w * 0.12f, h * 0.46f - 0.3f, d * 0.7f);
                    P(Look.SidingBlue, 0f, h * 0.74f, 0f, w * 0.78f, h * 0.26f, d * 0.84f, (0.08f, 0.08f));
                    model.Of(Look.MetalSheet).AddCylinder(0f, h * 0.64f, 0f, 0.15f, h * 0.22f, 1, 10);
                    P(Look.MetalSheet, 0f, h * 0.47f, 0f, w * 0.4f, h * 0.09f, d * 0.5f);
                    P(Look.RoadLine, 0f, 0.1f, front - 0.006f, w - 0.06f, 0.09f, 0.02f);
                    P(Look.DarkMetal, w * 0.44f, 0.3f, front + 0.2f, 0.24f, 0.95f, 0.24f);
                    P(Look.Hydrant, w * 0.44f, 1.05f, front + 0.07f, 0.08f, 0.08f, 0.04f);
                    P(Look.Leaves, w * 0.44f, 0.9f, front + 0.07f, 0.08f, 0.08f, 0.04f);
                    model.Of(Look.DarkMetal).AddCylinder(-w * 0.43f, 0.65f, back - 0.25f, 0.13f, 0.7f, 1, 8);
                    break;

                case BlockKind.Turbine:
                    P(Look.Concrete, 0f, 0f, 0f, w, 0.45f, d);
                    model.Of(Look.SidingGreen).AddCylinder(-w * 0.2f, h * 0.54f, 0f, h * 0.44f, w * 0.44f, 0, 16);
                    model.Of(Look.MetalSheet).AddCylinder(w * 0.06f, h * 0.5f, 0f, h * 0.3f, w * 0.14f, 0, 14);
                    model.Of(Look.SidingBlue).AddCylinder(w * 0.29f, h * 0.5f, 0f, h * 0.36f, w * 0.34f, 0, 14);
                    for (int i = 0; i < 5; i++) model.Of(Look.DarkMetal).AddCylinder(-w * 0.38f + i * w * 0.09f, h * 0.54f, 0f, h * 0.452f, 0.07f, 0, 16);
                    foreach (float s in Two) P(Look.DarkMetal, w * 0.29f, 0.45f, s * h * 0.26f, w * 0.3f, 0.35f, 0.16f);
                    model.Of(Look.Hydrant).AddCylinder(w * 0.3f, h * 0.9f, 0f, 0.1f, 0.24f, 1, 8);
                    P(Look.DarkMetal, w * 0.06f, 0.45f, front + 0.2f, 0.7f, 0.9f, 0.24f);
                    P(Look.Glass, w * 0.06f, 0.9f, front + 0.075f, 0.5f, 0.28f, 0.02f);
                    break;

                case BlockKind.Console:
                    P(Look.MetalSheet, 0f, 0f, 0.05f, w, 0.72f, d - 0.1f);
                    P(Look.DarkMetal, 0f, 0.72f, 0f, w + 0.02f, 0.05f, d);
                    P(Look.MetalSheet, 0f, 0.77f, back - 0.16f, w, h - 0.77f, 0.3f);
                    for (int i = 0; i < 3; i++) P(i == variant ? Look.Leaves : Look.Glass, (i - 1) * w * 0.31f, 0.84f, back - 0.32f, w * 0.26f, h - 0.9f, 0.03f);
                    for (int i = 0; i < 9; i++) P(i % 4 == 0 ? Look.Hydrant : i % 3 == 0 ? Look.LeavesGold : Look.Trim, -w * 0.42f + i * w * 0.105f, 0.77f, front + 0.16f + i % 2 * 0.12f, 0.05f, 0.025f, 0.05f);
                    break;

                case BlockKind.CarLift:
                    foreach (float s in Two)
                    {
                        P(Look.CarBlue, s * (w / 2f - 0.13f), 0f, 0f, 0.26f, h + 0.5f, 0.3f);
                        P(Look.DarkMetal, s * (w / 2f - 0.22f), 0f, 0f, 0.4f, 0.05f, 0.7f);
                        P(Look.CarRed, s * (w / 2f - 0.42f), 0.82f, 0.55f, 0.34f, 0.1f, 1.2f);
                        P(Look.CarRed, s * (w / 2f - 0.42f), 0.82f, -0.75f, 0.34f, 0.1f, 1.2f);
                    }

                    // The car on it, without one of its wheels.
                    Look paint = variant == 0 ? Look.CarWhite : variant == 1 ? Look.CarBlue : Look.CarRust;
                    float wide = w - 1.02f, length = d - 0.3f;
                    P(Look.Rubber, 0f, 0.93f, 0f, wide - 0.1f, 0.13f, length - 0.5f);
                    P(paint, 0f, 1.06f, 0f, wide, 0.42f, length);
                    P(paint, 0f, 1.48f, 0.15f, wide - 0.1f, 0.4f, length * 0.48f, (0.14f, 0.34f));
                    P(Look.Glass, 0f, 1.52f, 0.15f, wide - 0.07f, 0.24f, length * 0.44f, (0.1f, 0.24f));
                    foreach (float s in Two)
                    {
                        foreach (float t in Two)
                        {
                            if (s > 0f && t > 0f) continue;
                            model.Of(Look.Rubber).AddCylinder(s * (wide / 2f - 0.08f), 0.98f, t * length * 0.31f, 0.3f, 0.2f, 0, 12);
                        }

                        P(Look.Trim, s * wide * 0.33f, 1.22f, front + 0.14f, 0.26f, 0.13f, 0.04f);
                        P(Look.CarRed, s * wide * 0.35f, 1.24f, back - 0.14f, 0.24f, 0.12f, 0.04f);
                    }

                    break;

                case BlockKind.CanteenTable:
                    P(Look.Trim, 0f, 0.72f, 0f, w, 0.05f, 0.78f);
                    foreach (float s in Two)
                    {
                        P(Look.DarkMetal, s * w * 0.34f, 0f, 0f, 0.07f, 0.72f, 0.6f);
                        P(Look.DarkMetal, s * w * 0.34f, 0.24f, 0f, 0.05f, 0.05f, d - 0.3f);
                        P(Look.CarBlue, 0f, 0.42f, s * (d / 2f - 0.15f), w - 0.06f, 0.05f, 0.28f);
                        foreach (float t in Two) P(Look.DarkMetal, t * w * 0.34f, 0f, s * (d / 2f - 0.15f), 0.05f, 0.42f, 0.05f);
                    }

                    for (int i = 0; i < 4; i++)
                    {
                        if (Roll(seed + i) < 0.4f) continue;
                        P(i % 2 == 0 ? Look.BarnRed : Look.SidingGreen, -w * 0.38f + i * w * 0.25f, 0.77f, (i % 2 - 0.5f) * 0.34f, 0.34f, 0.02f, 0.24f);
                        P(Look.Goods, -w * 0.4f + i * w * 0.25f, 0.79f, (i % 2 - 0.5f) * 0.34f, 0.1f, 0.06f, 0.1f);
                    }

                    break;

                case BlockKind.Cubicle:
                    P(Look.SidingBlue, 0f, 0f, back - 0.03f, w, h, 0.05f);
                    P(Look.SidingBlue, -w / 2f + 0.025f, 0f, -0.03f, 0.05f, h, d - 0.07f);
                    P(Look.Trim, 0f, h, back - 0.03f, w, 0.03f, 0.06f);
                    P(Look.Planks, 0.03f, 0.7f, back - 0.4f, w - 0.08f, 0.05f, 0.68f);
                    P(Look.DarkMetal, w / 2f - 0.2f, 0f, back - 0.4f, 0.36f, 0.7f, 0.6f);
                    P(Look.Rubber, -0.1f, 0.75f, back - 0.24f, 0.22f, 0.03f, 0.16f);
                    P(Look.Rubber, -0.1f, 0.78f, back - 0.22f, 0.5f, 0.34f, 0.06f);
                    P(Look.Glass, -0.1f, 0.81f, back - 0.256f, 0.44f, 0.28f, 0.01f);
                    P(Look.Trim, -0.1f, 0.75f, back - 0.5f, 0.42f, 0.02f, 0.15f);
                    P(Look.Plaster, 0.35f, 0.75f, back - 0.45f, 0.22f, 0.015f + 0.05f * variant, 0.3f);
                    // The chair, pushed back.
                    P(Look.DarkMetal, -0.15f, 0.06f, front + 0.3f, 0.06f, 0.36f, 0.06f);
                    P(Look.DarkMetal, -0.15f, 0.03f, front + 0.3f, 0.44f, 0.035f, 0.08f);
                    P(Look.Rubber, -0.15f, 0.42f, front + 0.3f, 0.44f, 0.08f, 0.42f);
                    P(Look.Rubber, -0.15f, 0.55f, front + 0.08f, 0.4f, 0.45f, 0.07f);
                    break;

                case BlockKind.ClothesRack:
                    foreach (float s in Two)
                    {
                        P(Look.DarkMetal, s * (w / 2f - 0.03f), 0.04f, 0f, 0.04f, h - 0.04f, 0.04f);
                        P(Look.DarkMetal, s * (w / 2f - 0.03f), 0f, 0f, 0.05f, 0.04f, d);
                    }

                    P(Look.DarkMetal, 0f, h - 0.05f, 0f, w - 0.1f, 0.04f, 0.035f);
                    for (int i = 0; i < (int)(w / 0.13f) - 1; i++)
                    {
                        float roll = Roll(seed + i * 3);
                        if (roll < 0.2f) continue;
                        float tall = 0.6f + 0.35f * roll;
                        P(Goods[(i * 2 + variant + (int)(roll * 5f)) % Goods.Length], -w / 2f + 0.16f + i * 0.13f, h - 0.08f - tall, 0f, 0.07f, tall, d * (0.7f + 0.2f * roll));
                    }

                    break;

                case BlockKind.Checkout:
                    P(Look.SidingWhite, 0f, 0f, 0f, w, 0.8f, d);
                    P(Look.Rubber, -w * 0.16f, 0.8f, -d * 0.12f, w * 0.62f, 0.05f, d * 0.56f);
                    P(Look.MetalSheet, w * 0.33f, 0.8f, -d * 0.1f, w * 0.3f, 0.04f, d * 0.6f);
                    P(Look.DarkMetal, w * 0.1f, 0.8f, back - 0.16f, 0.4f, 0.16f, 0.26f);
                    P(Look.Glass, w * 0.1f, 0.96f, back - 0.14f, 0.34f, 0.24f, 0.05f);
                    P(Look.CarRed, 0f, 0.5f, front - 0.006f, w - 0.1f, 0.12f, 0.02f);
                    P(Look.DarkMetal, -w / 2f + 0.07f, 0.8f, back - 0.07f, 0.05f, 1.1f, 0.05f);
                    P(Look.LeavesGold, -w / 2f + 0.07f, 1.9f, back - 0.07f, 0.28f, 0.28f, 0.07f);
                    for (int i = 0; i < 4; i++) if (Roll(seed + i) > 0.35f) P(Goods[(i + variant) % Goods.Length], -w * 0.38f + i * w * 0.13f, 0.85f, -d * 0.12f, 0.13f, 0.12f + 0.14f * Roll(seed + i + 9), 0.13f);
                    break;

                case BlockKind.WeightBench:
                    P(Look.Rubber, 0f, 0.42f, -0.1f, 0.34f, 0.09f, d - 0.4f);
                    foreach (float s in Two) P(Look.DarkMetal, 0f, 0f, s * d * 0.28f - 0.1f, 0.4f, 0.42f, 0.07f);
                    foreach (float s in Two) P(Look.DarkMetal, s * 0.36f, 0f, back - 0.3f, 0.06f, h - 0.1f, 0.06f);
                    model.Of(Look.MetalSheet).AddCylinder(0f, h - 0.06f, back - 0.36f, 0.02f, w, 0, 6);
                    foreach (float s in Two) model.Of(Look.DarkMetal).AddCylinder(s * (w / 2f - 0.12f), h - 0.06f, back - 0.36f, 0.19f, 0.11f, 0, 12);
                    break;

                case BlockKind.WashBrush:
                    P(Look.DarkMetal, 0f, h - 0.14f, 0f, 0.24f, 0.14f, 0.24f);
                    model.Of(variant == 1 ? Look.CarRed : Look.CarBlue).AddCylinder(0f, h * 0.48f, 0f, w * 0.46f, h * 0.82f, 1, 11);
                    for (int i = 0; i < 4; i++) model.Of(Look.SidingWhite).AddCylinder(0f, h * (0.16f + 0.2f * i), 0f, w * 0.48f, 0.12f, 1, 11);
                    model.Of(Look.MetalSheet).AddCylinder(0f, 0.04f, 0f, 0.15f, 0.08f, 1, 8);
                    break;

                case BlockKind.FuelPump:
                    P(Look.Concrete, 0f, 0f, 0f, w + 0.3f, 0.12f, d + 0.3f);
                    P(variant == 0 ? Look.CarRed : Look.SidingWhite, 0f, 0.12f, 0f, w, h - 0.5f, d);
                    P(Look.SidingWhite, 0f, h - 0.38f, 0f, w * 0.98f, 0.38f, d * 0.94f);
                    foreach (float s in Two)
                    {
                        P(Look.Glass, 0f, h * 0.55f, s * (d / 2f + 0.004f), w * 0.66f, 0.3f, 0.02f);
                        P(Look.DarkMetal, s * (w / 2f + 0.03f), 0.8f, -0.03f, 0.06f, 0.34f, 0.12f);
                        P(Look.Rubber, s * (w / 2f + 0.025f), 0.3f, 0.1f, 0.035f, 0.66f, 0.035f);
                    }

                    break;

                case BlockKind.Transformer:
                    P(Look.Concrete, 0f, 0f, 0f, w, 0.25f, d);
                    P(Look.SidingGreen, 0f, 0.25f, 0f, w * 0.6f, h * 0.5f, d * 0.62f);
                    for (int i = 0; i < 6; i++) foreach (float s in Two) P(Look.DarkMetal, -w * 0.25f + i * w * 0.1f, 0.35f, s * d * 0.37f, 0.06f, h * 0.38f, d * 0.12f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * w * 0.2f;
                        model.Of(Look.BarnRed).AddCylinder(x, 0.25f + h * 0.6f, 0f, 0.07f, h * 0.2f, 1, 8);
                        for (int j = 0; j < 3; j++) model.Of(Look.BarnRed).AddCylinder(x, 0.25f + h * (0.53f + 0.055f * j), 0f, 0.13f, 0.04f, 1, 8);
                        model.Of(Look.MetalSheet).AddCylinder(x, h - 0.06f, 0f, 0.035f, 0.18f, 1, 6);
                    }

                    model.Of(Look.SidingGreen).AddCylinder(w * 0.36f, h * 0.55f, 0f, 0.2f, d * 0.5f, 2, 10);
                    P(Look.LeavesGold, 0f, h * 0.35f, -d * 0.43f - 0.014f, 0.36f, 0.3f, 0.02f);
                    break;

                case BlockKind.CoolingTower:
                    // It gets narrower up to two thirds of its height, and then a little wider.
                    float wideFoot = w / 2f;
                    (float Y, float R)[] rings = { (0f, 1f), (0.2f, 0.86f), (0.4f, 0.75f), (0.62f, 0.68f), (0.82f, 0.69f), (1f, 0.74f) };
                    for (int i = 0; i + 1 < rings.Length; i++)
                    {
                        Shell(Look.Concrete, rings[i].Y * h, rings[i].R * wideFoot, rings[i + 1].Y * h, rings[i + 1].R * wideFoot, true);
                    }

                    Shell(Look.DarkMetal, h * 0.55f, wideFoot * 0.66f, h, wideFoot * 0.7f, false);
                    Shell(Look.CarRed, h * 0.9f, wideFoot * 0.724f, h * 0.95f, wideFoot * 0.738f, true);
                    model.Of(Look.DarkMetal).AddCylinder(0f, h * 0.55f, 0f, wideFoot * 0.67f, 0.1f, 1, 20);
                    break;

                case BlockKind.Smokestack:
                    model.Of(Look.Concrete).AddCylinder(0f, 0.5f, 0f, w / 2f, 1f, 1, 12);
                    model.Of(Look.BrickRed).AddCone(0f, 1f, 0f, w * 0.42f, w * 0.27f, h - 1f, 12);
                    for (int i = 0; i < 2; i++) model.Of(Look.SidingWhite).AddCylinder(0f, h * (0.78f + 0.13f * i), 0f, w * 0.325f - i * w * 0.02f, h * 0.05f, 1, 12);
                    model.Of(Look.Rubber).AddCylinder(0f, h + 0.01f, 0f, w * 0.21f, 0.04f, 1, 12);
                    break;

                case BlockKind.StorageTank:
                    model.Of(Look.Concrete).AddCylinder(0f, 0.1f, 0f, w / 2f, 0.2f, 1, 18);
                    model.Of(variant == 1 ? Look.SidingBlue : Look.SidingWhite).AddCylinder(0f, 0.2f + (h - 0.7f) / 2f, 0f, w * 0.46f, h - 0.7f, 1, 18);
                    model.Of(Look.MetalSheet).AddCone(0f, h - 0.5f, 0f, w * 0.47f, 0.3f, 0.5f, 18);
                    foreach (float y in new[] { 0.34f, 0.67f }) model.Of(Look.DarkMetal).AddCylinder(0f, y * h, 0f, w * 0.465f, 0.08f, 1, 18);
                    foreach (float s in Two) P(Look.DarkMetal, s * 0.2f, 0.2f, front + 0.06f, 0.04f, h - 0.6f, 0.04f);
                    for (int i = 0; i < (int)(h / 0.45f) - 1; i++) P(Look.DarkMetal, 0f, 0.5f + i * 0.45f, front + 0.06f, 0.36f, 0.03f, 0.03f);
                    break;

                case BlockKind.Generator:
                    P(Look.DarkMetal, 0f, 0f, 0f, w, 0.18f, d);
                    P(Look.LeavesGold, 0f, 0.18f, 0f, w * 0.96f, h - 0.3f, d * 0.92f, (0.03f, 0.03f));
                    for (int i = 0; i < 6; i++) P(Look.Rubber, -w * 0.36f + i * 0.14f, h * 0.35f, front + 0.02f, 0.07f, h * 0.34f, 0.04f);
                    P(Look.Glass, w * 0.3f, h * 0.48f, front + 0.02f, 0.4f, 0.26f, 0.04f);
                    model.Of(Look.DarkMetal).AddCylinder(-w * 0.34f, h + 0.1f, 0.1f, 0.07f, 0.46f, 1, 8);
                    break;

                case BlockKind.Dumpster:
                    P(Look.ArmyGreen, 0f, 0.1f, 0f, w, h - 0.25f, d, (-0.03f, -0.03f));
                    P(Look.Rubber, -w * 0.25f, h - 0.15f, 0f, w * 0.49f, 0.06f, d + 0.06f);
                    if (variant != 1) P(Look.Rubber, w * 0.25f, h - 0.15f, 0f, w * 0.49f, 0.06f, d + 0.06f);
                    else for (int i = 0; i < 3; i++) P(i == 1 ? Look.Cardboard : Look.Rubber, w * (0.14f + 0.11f * i), h - 0.15f, (i - 1) * 0.15f, 0.3f, 0.16f + 0.05f * i, 0.36f, (0.06f, 0.06f));
                    foreach (float s in Two) P(Look.DarkMetal, s * (w / 2f + 0.03f), h * 0.45f, 0f, 0.05f, 0.1f, d * 0.7f);
                    foreach (float s in Two) foreach (float t in Two) model.Of(Look.DarkMetal).AddCylinder(s * w * 0.4f, 0.07f, t * d * 0.36f, 0.07f, 0.06f, 0, 8);
                    break;

                case BlockKind.Floodlight:
                    model.Of(Look.DarkMetal).AddCylinder(0f, h / 2f, 0f, 0.08f, h, 1, 7);
                    P(Look.Concrete, 0f, 0f, 0f, 0.4f, 0.3f, 0.4f);
                    P(Look.DarkMetal, 0f, h - 0.1f, 0f, 1.5f, 0.08f, 0.08f);
                    for (int i = 0; i < 3; i++)
                    {
                        P(Look.DarkMetal, (i - 1) * 0.5f, h - 0.02f, -0.06f, 0.4f, 0.32f, 0.16f);
                        P(Look.WindowGlass, (i - 1) * 0.5f, h + 0.02f, -0.15f, 0.34f, 0.24f, 0.03f);
                    }

                    break;

                case BlockKind.Hoop:
                    P(Look.DarkMetal, 0f, 0f, back - 0.1f, 0.14f, h - 0.3f, 0.14f);
                    P(Look.DarkMetal, 0f, h - 0.9f, 0f, 0.1f, 0.1f, d - 0.3f);
                    P(Look.SidingWhite, 0f, h - 1.1f, front + 0.36f, w, 1.1f, 0.06f);
                    P(Look.CarRed, 0f, h - 0.86f, front + 0.322f, 0.5f, 0.38f, 0.02f);
                    foreach (float s in Two) P(Look.Hydrant, s * 0.22f, h - 0.92f, front + 0.11f, 0.03f, 0.03f, 0.42f);
                    P(Look.Hydrant, 0f, h - 0.92f, front - 0.09f, 0.47f, 0.03f, 0.03f);
                    break;

                case BlockKind.Ladder:
                    foreach (float s in Two)
                    {
                        P(Look.MetalSheet, s * (w / 2f - 0.025f), 0f, 0f, 0.05f, h, 0.05f);
                        foreach (float y in new[] { 0.4f, h * 0.5f, h - 1.1f }) P(Look.DarkMetal, s * (w / 2f - 0.025f), y, back + 0.06f, 0.04f, 0.04f, 0.2f);
                    }

                    for (int i = 0; i < (int)(h / 0.3f); i++) model.Of(Look.MetalSheet).AddCylinder(0f, 0.25f + i * 0.3f, 0f, 0.018f, w - 0.08f, 0, 6);
                    break;

                case BlockKind.BlastDoor:
                    // It lies on its face, bent and burnt.
                    P(Look.DarkMetal, 0f, 0.03f, 0f, w, 0.13f, d);
                    P(Look.CarRust, -w * 0.1f, 0.16f, d * 0.08f, w * 0.72f, 0.02f, d * 0.7f);
                    foreach (float s in Two) foreach (float t in Two) P(Look.MetalSheet, s * w * 0.42f, 0.16f, t * d * 0.43f, 0.09f, 0.05f, 0.09f);
                    model.Of(Look.MetalSheet).AddCylinder(0f, 0.25f, 0f, 0.3f, 0.05f, 1, 12);
                    model.Of(Look.DarkMetal).AddCylinder(0f, 0.26f, 0f, 0.22f, 0.05f, 1, 12);
                    foreach (float s in Two) P(Look.MetalSheet, s * 0.11f, 0.262f, 0f, 0.05f, 0.03f, 0.44f);
                    for (int i = 0; i < 4; i++) P(i % 2 == 0 ? Look.RoadLine : Look.Rubber, -w * 0.3f + i * w * 0.2f, 0.18f, -d * 0.36f, w * 0.2f, 0.012f, 0.14f);
                    break;

                case BlockKind.Rubble:
                    for (int i = 0; i < 9; i++)
                    {
                        float size = 0.12f + 0.3f * Roll(seed + i), x = (Roll(seed + i + 20) - 0.5f) * (w - size), z = (Roll(seed + i + 40) - 0.5f) * (d - size);
                        P(i % 4 == 3 ? Look.DarkMetal : Look.Concrete, x, 0.006f * (i + 1), z, size, size * (0.5f + 0.01f * i), size * 0.8f, (size * 0.12f, size * 0.1f));
                    }

                    break;

                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }

            void P(Look look, float x, float y, float z, float wide, float high, float deep, (float, float) taper = default) =>
                model.Of(look).AddBox(x, y, z, wide, high, deep, taper);

            // A ring of slanted faces, seen from outside or from inside.
            void Shell(Look look, float low, float lowRadius, float high, float highRadius, bool isOutside)
            {
                const int sides = 20;
                for (int i = 0; i < sides; i++)
                {
                    double a = 2 * Math.PI * i / sides, b = 2 * Math.PI * (i + 1) / sides, middle = (a + b) / 2;
                    float sign = isOutside ? 1f : -1f;
                    model.Of(look).AddFace(((float)Math.Cos(middle) * sign, 0f, (float)Math.Sin(middle) * sign), At(a, low, lowRadius), At(a, high, highRadius), At(b, high, highRadius), At(b, low, lowRadius));
                }
            }

            (float, float, float) At(double angle, float y, float radius) => ((float)Math.Cos(angle) * radius, y, (float)Math.Sin(angle) * radius);
        }

        private static float Roll(int seed) => MeshShape.Noise(seed);
    }
}

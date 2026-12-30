using System;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// Furniture that is placed by the rooms: around its own middle on the floor, with its front along
    /// negative z. The same kind and size share a few shapes, and the game turns them.
    /// </summary>
    public static class ThingModel
    {
        public const int Variants = 3;

        private static readonly Look[] Cloths = { Look.CarBlue, Look.ArmyGreen, Look.CarRust };
        private static readonly Look[] Goods = { Look.CarRed, Look.Goods, Look.CarBlue, Look.Leaves, Look.Cardboard, Look.LeavesGold, Look.Trim };

        public static bool Knows(BlockKind kind) => kind >= BlockKind.Couch;

        public static int VariantAt(float x, float z) => Math.Abs((int)(x * 17f + z * 41f)) % Variants;

        /// <param name="kind">What it is.</param>
        /// <param name="w">Along the wall.</param>
        /// <param name="d">From the wall into the room.</param>
        /// <param name="h">Height.</param>
        /// <param name="variant">Which of the shapes.</param>
        public static TownModel.Model Of(BlockKind kind, float w, float d, float h, int variant)
        {
            var model = new TownModel.Model();
            float back = d / 2f, front = -d / 2f;
            Look cloth = Cloths[variant % Cloths.Length], wood = variant == 1 ? Look.Bark : Look.Planks;
            int seed = (int)kind * 40 + variant * 9;
            switch (kind)
            {
                case BlockKind.Couch:
                case BlockKind.Armchair:
                    P(cloth, 0f, 0.1f, 0f, w, 0.32f, d);
                    P(cloth, 0f, 0.42f, back - 0.13f, w, h - 0.42f, 0.26f);
                    foreach (float s in Two) P(cloth, s * (w / 2f - 0.1f), 0.42f, 0f, 0.2f, 0.2f, d);
                    int seats = kind == BlockKind.Couch ? 2 : 1;
                    for (int i = 0; i < seats; i++) P(Look.Plaster, (i - (seats - 1) / 2f) * (w - 0.44f) / seats, 0.42f, -0.1f, (w - 0.5f) / seats, 0.08f, d - 0.36f);
                    // A cushion and a blanket over the arm.
                    P(Look.LeavesGold, -w / 2f + 0.36f, 0.5f, back - 0.34f, 0.32f, 0.3f, 0.13f, (0.04f, 0.02f));
                    if (seats == 2) P(Look.BarnRed, w / 2f - 0.1f, 0.38f, -0.12f, 0.225f, 0.255f, 0.42f);
                    break;

                case BlockKind.Television:
                    P(wood, 0f, 0f, 0f, w, 0.45f, d);
                    P(Look.Rubber, 0f, 0.45f, 0.08f, 0.4f, 0.05f, 0.2f);
                    P(Look.Rubber, 0f, 0.5f, 0.1f, w * 0.78f, h - 0.5f, 0.07f);
                    P(Look.Glass, 0f, 0.53f, 0.06f, w * 0.72f, h - 0.57f, 0.02f);
                    if (variant == 1) P(Look.DarkMetal, w * 0.36f, 0.45f, -0.05f, 0.2f, 0.08f, 0.25f);
                    // Doors, a player below the picture, and films.
                    foreach (float s in Two)
                    {
                        P(Look.Bark, s * w * 0.24f, 0.06f, front - 0.005f, w * 0.44f, 0.33f, 0.02f);
                        P(Look.Trim, s * w * 0.06f, 0.2f, front - 0.025f, 0.03f, 0.08f, 0.02f);
                    }

                    for (int i = 0; i < 4; i++) P(Goods[(i + variant) % Goods.Length], -w * 0.44f + i * 0.035f, 0.45f, 0.02f, 0.028f, 0.19f, 0.13f);
                    break;

                case BlockKind.Bookshelf:
                    Case(wood, 4);
                    for (int row = 0; row < 4; row++)
                    {
                        float x = -w / 2f + 0.1f;
                        for (int i = 0; x < w / 2f - 0.14f; i++)
                        {
                            float wide = 0.05f + 0.06f * MeshShape.Noise(seed + row * 13 + i), high = 0.24f + 0.12f * MeshShape.Noise(seed + row * 7 + i + 50);
                            // Some are missing.
                            if (MeshShape.Noise(seed + row * 5 + i + 90) > 0.25f) P(Goods[(i + row * 3 + variant) % Goods.Length], x + wide / 2f, row * (h - 0.1f) / 4f + 0.08f, -0.02f, wide, high, d - 0.12f);
                            x += wide + 0.012f;
                        }
                    }

                    break;

                case BlockKind.Plant:
                    model.Of(Look.BarnRed).AddCone(0f, 0f, 0f, 0.15f, 0.21f, 0.34f, 8);
                    model.Of(Look.Bark).AddCone(0f, 0.3f, 0f, 0.025f, 0.02f, 0.4f, 5);
                    for (int i = 0; i < 4; i++) model.Of(i % 2 == 0 ? Look.Leaves : Look.LeavesLight).AddBlob((i - 1.5f) * 0.09f, 0.68f + i * 0.13f, (i % 2 - 0.5f) * 0.16f, 0.21f, 0.2f, seed + i);
                    break;

                case BlockKind.Piano:
                    P(Look.Bark, 0f, 0f, 0.12f, w, h, d - 0.24f);
                    P(Look.Bark, 0f, 0.62f, front + 0.14f, w, 0.12f, 0.28f);
                    P(Look.Trim, 0f, 0.74f, front + 0.13f, w - 0.16f, 0.015f, 0.2f);
                    for (int i = 0; i < 12; i++) P(Look.Rubber, -w / 2f + 0.16f + i * (w - 0.32f) / 11f, 0.755f, front + 0.17f, 0.03f, 0.015f, 0.11f);
                    foreach (float s in Two) P(Look.Bark, s * (w / 2f - 0.05f), 0f, front + 0.1f, 0.07f, 0.62f, 0.07f);
                    break;

                case BlockKind.Dresser:
                case BlockKind.Nightstand:
                    P(wood, 0f, 0.05f, 0f, w, (kind == BlockKind.Dresser ? h : 0.55f) - 0.05f, d);
                    int drawers = kind == BlockKind.Dresser ? 3 : 2;
                    float top = kind == BlockKind.Dresser ? h : 0.55f;
                    for (int i = 0; i < drawers; i++)
                    {
                        P(Look.Bark, 0f, 0.1f + i * (top - 0.14f) / drawers, front - 0.005f, w - 0.1f, (top - 0.14f) / drawers - 0.04f, 0.02f);
                        P(Look.Trim, 0f, 0.1f + (i + 0.45f) * (top - 0.14f) / drawers, front - 0.03f, 0.14f, 0.025f, 0.03f);
                    }

                    if (kind == BlockKind.Dresser)
                    {
                        // A mirror, or a lamp and pictures of people who are gone.
                        if (variant == 0)
                        {
                            P(wood, 0f, h, back - 0.04f, w * 0.62f, 0.62f, 0.04f);
                            P(Look.WindowGlass, 0f, h + 0.05f, back - 0.065f, w * 0.54f, 0.52f, 0.015f);
                        }
                        else
                        {
                            model.Of(Look.Trim).AddCone(-w * 0.32f, h, 0f, 0.05f, 0.03f, 0.18f, 6);
                            model.Of(Look.Goods).AddCone(-w * 0.32f, h + 0.17f, 0f, 0.14f, 0.09f, 0.19f, 8);
                            for (int i = 0; i < 2; i++)
                            {
                                P(Look.Bark, w * (0.08f + 0.22f * i), h, 0.05f, 0.17f, 0.21f, 0.025f);
                                P(Look.Trim, w * (0.08f + 0.22f * i), h + 0.03f, 0.033f, 0.12f, 0.15f, 0.012f);
                            }
                        }

                        break;
                    }

                    model.Of(Look.Trim).AddCone(0f, 0.55f, 0f, 0.05f, 0.03f, 0.18f, 6);
                    model.Of(Look.Goods).AddCone(0f, 0.72f, 0f, 0.15f, 0.09f, 0.2f, 8);
                    break;

                case BlockKind.Refrigerator:
                    P(variant == 2 ? Look.ArmyGreen : Look.Trim, 0f, 0f, 0.03f, w, h, d - 0.06f);
                    P(Look.Rubber, 0f, h * 0.68f, front + 0.02f, w, 0.02f, 0.05f);
                    foreach (float y in new[] { h * 0.35f, h * 0.74f }) P(Look.DarkMetal, w * 0.38f, y, front - 0.01f, 0.03f, 0.3f, 0.04f);
                    // Notes and magnets, and what never found another place.
                    P(Look.LeavesGold, -w * 0.15f, h * 0.5f, front + 0.02f, 0.12f, 0.14f, 0.03f);
                    P(Look.Plaster, w * 0.08f, h * 0.53f, front + 0.02f, 0.15f, 0.2f, 0.03f);
                    P(Look.CarRed, w * 0.08f, h * 0.63f, front + 0.015f, 0.03f, 0.03f, 0.03f);
                    P(Look.CarBlue, -w * 0.2f, h * 0.8f, front + 0.02f, 0.1f, 0.08f, 0.03f);
                    P(variant == 0 ? Look.Cardboard : Look.BarnRed, -w * 0.12f, h, 0.06f, w * 0.5f, 0.2f, d * 0.45f);
                    P(Look.Goods, w * 0.28f, h, 0.02f, 0.14f, 0.27f, 0.2f);
                    foreach (float s in Two) P(Look.Rubber, s * w * 0.36f, 0f, front + 0.028f, w * 0.2f, 0.05f, 0.02f);
                    break;

                case BlockKind.Stove:
                    P(Look.Trim, 0f, 0f, 0f, w, h - 0.05f, d);
                    P(Look.Rubber, 0f, h - 0.05f, 0f, w, 0.05f, d);
                    P(Look.Glass, 0f, 0.2f, front - 0.005f, w * 0.72f, 0.36f, 0.02f);
                    P(Look.DarkMetal, 0f, 0.62f, front - 0.03f, w * 0.72f, 0.03f, 0.03f);
                    foreach (float s in Two) foreach (float t in Two) model.Of(Look.DarkMetal).AddCylinder(s * w * 0.23f, h + 0.01f, t * d * 0.22f, 0.11f, 0.02f, 1, 8);
                    model.Of(Look.MetalSheet).AddCylinder(-w * 0.23f, h + 0.1f, d * 0.22f, 0.12f, 0.17f, 1, 9);
                    break;

                case BlockKind.KitchenSink:
                    P(Look.SidingWhite, 0f, 0f, 0f, w, 0.86f, d);
                    P(Look.Stone, 0f, 0.86f, 0f, w + 0.02f, 0.05f, d + 0.02f);
                    P(Look.MetalSheet, w * 0.15f, 0.905f, -0.02f, 0.52f, 0.012f, 0.4f);
                    P(Look.Rubber, w * 0.15f, 0.912f, -0.02f, 0.42f, 0.01f, 0.3f);
                    P(Look.MetalSheet, w * 0.15f, 0.91f, back - 0.1f, 0.04f, 0.24f, 0.04f);
                    P(Look.MetalSheet, w * 0.15f, 1.12f, back - 0.17f, 0.04f, 0.03f, 0.18f);
                    foreach (float s in Two) P(Look.Trim, s * w * 0.06f, 0.5f, front - 0.02f, 0.03f, 0.16f, 0.03f);
                    for (int i = 0; i < 3; i++) P(Goods[(i + variant) % Goods.Length], -w * 0.36f + i * 0.14f, 0.91f, 0.1f, 0.1f, 0.12f + 0.05f * i, 0.1f);
                    break;

                case BlockKind.Cupboard:
                case BlockKind.Wardrobe:
                    Look body = kind == BlockKind.Cupboard ? Look.SidingWhite : wood;
                    // Ends within the board, or both would flicker.
                    P(body, 0f, 0f, 0.015f, w, h - 0.03f, d - 0.05f);
                    P(Look.Bark, 0f, h - 0.06f, 0f, w + 0.03f, 0.06f, d);
                    if (variant == 0)
                    {
                        P(kind == BlockKind.Cupboard ? Look.Cardboard : Look.BarnRed, -w * 0.18f, h, 0.02f, w * 0.42f, 0.2f, d * 0.7f);
                        P(kind == BlockKind.Cupboard ? Look.Trim : Look.DarkMetal, -w * 0.18f, h + 0.08f, front + d * 0.15f + 0.01f, 0.14f, 0.04f, 0.03f);
                    }
                    else if (variant == 1) for (int i = 0; i < 3; i++) P(Goods[i + 1], w * (0.1f + 0.14f * i), h, 0f, 0.12f, 0.14f + 0.05f * i, 0.16f);
                    foreach (float s in Two)
                    {
                        P(body, s * w / 4f, 0.08f, front + 0.01f, w / 2f - 0.05f, h - 0.2f, 0.03f);
                        P(Look.DarkMetal, s * 0.05f, h * 0.45f, front - 0.02f, 0.025f, 0.2f, 0.03f);
                    }

                    break;

                case BlockKind.Washer:
                    P(Look.Trim, 0f, 0f, 0f, w, h, d);
                    P(Look.CarBlue, -w * 0.24f, h, 0.08f, 0.17f, 0.26f, 0.12f);
                    P(Look.Plaster, w * 0.14f, h, 0.04f, 0.34f, 0.12f, 0.3f, (0.03f, 0.03f));
                    model.Of(Look.DarkMetal).AddCylinder(0f, h * 0.46f, front, w * 0.33f, 0.05f, 2, 12);
                    model.Of(Look.Glass).AddCylinder(0f, h * 0.46f, front - 0.02f, w * 0.25f, 0.05f, 2, 12);
                    P(Look.MetalSheet, 0f, h - 0.16f, front - 0.005f, w - 0.08f, 0.1f, 0.02f);
                    break;

                case BlockKind.DoubleBed:
                case BlockKind.SingleBed:
                case BlockKind.HospitalBed:
                    bool isClinic = kind == BlockKind.HospitalBed;
                    // Whoever sleeps lies at the same height in each.
                    const float mattress = 0.31f;
                    Look frame = isClinic ? Look.MetalSheet : Look.Bark;
                    if (isClinic) foreach (float s in Two) foreach (float t in Two) P(frame, s * (w / 2f - 0.08f), 0f, t * (d / 2f - 0.15f), 0.05f, mattress, 0.05f);
                    P(frame, 0f, mattress - 0.18f, 0f, w, 0.16f, d);
                    P(Look.Trim, 0f, mattress - 0.02f, 0f, w - 0.06f, 0.2f, d - 0.08f);
                    P(isClinic ? Look.SidingBlue : cloth, 0f, mattress, -0.28f, w, 0.21f, d - 0.6f, (0.02f, 0.02f));
                    P(frame, 0f, 0f, back - 0.03f, w, h, 0.06f);
                    int pillows = kind == BlockKind.DoubleBed ? 2 : 1;
                    for (int i = 0; i < pillows; i++) P(Look.Plaster, (i - (pillows - 1) / 2f) * w * 0.46f, mattress + 0.18f, back - 0.3f, w / pillows * 0.7f, 0.1f, 0.36f, (0.04f, 0.04f));
                    if (isClinic) foreach (float s in Two) P(frame, s * (w / 2f), mattress + 0.12f, 0f, 0.03f, 0.2f, d * 0.5f);
                    break;

                case BlockKind.Bathtub:
                    P(Look.Trim, 0f, 0f, 0f, w, h, d, (-0.02f, -0.02f));
                    P(variant == 0 ? Look.Glass : Look.Stone, 0f, h - 0.005f, 0f, w - 0.18f, 0.012f, d - 0.18f);
                    P(Look.MetalSheet, w / 2f - 0.12f, h, 0f, 0.05f, 0.2f, 0.05f);
                    break;

                case BlockKind.Toilet:
                    P(Look.Trim, 0f, 0f, -0.05f, 0.26f, 0.34f, 0.42f);
                    P(Look.Trim, 0f, 0.34f, -0.08f, 0.4f, 0.08f, 0.5f, (0.02f, 0.04f));
                    P(Look.Trim, 0f, 0.34f, back - 0.1f, 0.44f, h - 0.36f, 0.19f);
                    P(Look.Glass, 0f, 0.415f, -0.1f, 0.22f, 0.01f, 0.28f);
                    break;

                case BlockKind.Basin:
                    P(Look.Trim, 0f, 0f, 0.08f, 0.2f, 0.72f, 0.2f);
                    P(Look.Trim, 0f, 0.72f, 0f, w, 0.16f, d, (-0.03f, -0.02f));
                    P(Look.Stone, 0f, 0.876f, -0.03f, w - 0.2f, 0.01f, d - 0.2f);
                    P(Look.MetalSheet, 0f, 0.88f, back - 0.08f, 0.04f, 0.14f, 0.04f);
                    P(Look.WindowGlass, 0f, 1.15f, back - 0.02f, w - 0.06f, 0.55f, 0.02f);
                    P(Look.MetalSheet, 0f, 1.12f, back - 0.01f, w, 0.61f, 0.015f);
                    break;

                case BlockKind.OfficeDesk:
                    P(wood, 0f, 0.71f, 0f, w, 0.05f, d);
                    P(Look.DarkMetal, -w / 2f + 0.22f, 0f, 0f, 0.4f, 0.71f, d - 0.1f);
                    P(Look.DarkMetal, w / 2f - 0.03f, 0f, 0f, 0.04f, 0.71f, d - 0.1f);
                    P(Look.Rubber, 0.1f, 0.76f, 0.15f, 0.2f, 0.12f, 0.12f);
                    P(Look.Rubber, 0.1f, 0.86f, 0.13f, 0.56f, 0.34f, 0.05f);
                    P(variant == 1 ? Look.CarBlue : Look.Glass, 0.1f, 0.89f, 0.1f, 0.5f, 0.28f, 0.01f);
                    P(Look.DarkMetal, 0.1f, 0.76f, -0.16f, 0.44f, 0.025f, 0.15f);
                    P(Look.Trim, -w * 0.32f, 0.76f, -0.05f, 0.22f, 0.05f, 0.3f);
                    break;

                case BlockKind.FileCabinet:
                    P(Look.MetalSheet, 0f, 0f, 0f, w, h, d);
                    for (int i = 0; i < 4; i++)
                    {
                        P(Look.MetalSheet, 0f, 0.05f + i * (h - 0.08f) / 4f, front, w - 0.05f, (h - 0.08f) / 4f - 0.03f, 0.02f);
                        P(Look.Rubber, 0f, 0.2f + i * (h - 0.08f) / 4f, front - 0.02f, 0.16f, 0.03f, 0.02f);
                        P(Look.Trim, 0f, 0.27f + i * (h - 0.08f) / 4f, front - 0.012f, 0.12f, 0.05f, 0.012f);
                    }

                    P(Look.Cardboard, -0.02f, h, 0.05f, w * 0.7f, 0.2f, d * 0.5f);

                    break;

                case BlockKind.Copier:
                    P(Look.Trim, 0f, 0f, 0f, w, 0.9f, d);
                    P(Look.Rubber, 0f, 0.9f, 0f, w, 0.06f, d);
                    P(Look.Trim, 0f, 0.96f, 0.1f, w * 0.8f, h - 0.96f, d * 0.6f);
                    P(Look.Plaster, w / 2f + 0.02f, 0.62f, 0f, 0.2f, 0.03f, 0.32f);
                    P(Look.CarBlue, -w * 0.25f, 0.96f, front + 0.12f, 0.2f, 0.02f, 0.12f);
                    break;

                case BlockKind.WaterCooler:
                    P(Look.Trim, 0f, 0f, 0f, w, 0.95f, d);
                    model.Of(Look.SidingBlue).AddCylinder(0f, 1.15f, 0f, 0.14f, 0.38f, 1, 10);
                    P(Look.Rubber, 0f, 0.62f, front - 0.01f, 0.2f, 0.16f, 0.02f);
                    break;

                case BlockKind.ShopRack:
                    P(Look.DarkMetal, 0f, 0f, 0f, w, 0.12f, d);
                    P(Look.MetalSheet, 0f, 0.12f, h > 1.7f ? back - 0.02f : 0f, w, h - 0.12f, 0.03f);
                    int shelves = h > 1.7f ? 4 : 3;
                    for (int row = 0; row < shelves; row++)
                    {
                        float y = 0.12f + row * (h - 0.2f) / shelves;
                        P(Look.MetalSheet, 0f, y, 0f, w, 0.03f, d - 0.04f);
                        foreach (float s in h > 1.7f ? new[] { -1f } : Two)
                        {
                            for (int i = 0; i < 9; i++)
                            {
                                // Looted, but not empty.
                                if (MeshShape.Noise(seed + row * 19 + i * 3 + (int)s) < 0.42f) continue;
                                P(Goods[(i / 2 + row + variant) % Goods.Length], -w / 2f + 0.13f + i * (w - 0.26f) / 8f, y + 0.03f, s * d * 0.24f,
                                    0.13f, 0.14f + 0.12f * MeshShape.Noise(seed + i + row), d * 0.26f);
                            }
                        }
                    }

                    break;

                case BlockKind.Freezer:
                    P(Look.Trim, 0f, 0f, 0f, w, h - 0.08f, d);
                    P(Look.DarkMetal, 0f, h - 0.08f, 0f, w + 0.02f, 0.06f, d + 0.02f);
                    P(Look.WindowGlass, 0f, h - 0.03f, 0f, w - 0.12f, 0.02f, d - 0.12f);
                    P(Look.CarBlue, 0f, 0.3f, front - 0.005f, w - 0.1f, 0.18f, 0.012f);
                    break;

                case BlockKind.Vending:
                    P(variant == 1 ? Look.CarBlue : Look.CarRed, 0f, 0f, 0f, w, h, d);
                    P(Look.Glass, -w * 0.12f, h * 0.35f, front - 0.005f, w * 0.6f, h * 0.55f, 0.02f);
                    for (int i = 0; i < 12; i++) P(Goods[(i + variant) % Goods.Length], -w * 0.33f + i % 4 * w * 0.14f, h * 0.4f + i / 4 * h * 0.17f, front - 0.018f, 0.08f, 0.17f, 0.012f);
                    P(Look.Rubber, w * 0.34f, h * 0.55f, front - 0.01f, 0.13f, 0.3f, 0.02f);
                    P(Look.Rubber, -w * 0.12f, 0.2f, front - 0.01f, w * 0.55f, 0.2f, 0.02f);
                    break;

                case BlockKind.Register:
                    P(wood, 0f, 0f, 0f, w, 0.92f, d);
                    P(Look.DarkMetal, 0f, 0.92f, 0f, w + 0.04f, 0.05f, d + 0.04f);
                    P(Look.DarkMetal, w * 0.22f, 0.97f, 0f, 0.42f, 0.16f, 0.4f);
                    P(Look.Rubber, w * 0.22f, 1.13f, 0.1f, 0.34f, h - 1.14f, 0.06f);
                    P(Look.Hydrant, -w * 0.28f, 0.97f, 0f, 0.3f, 0.12f, 0.22f);
                    break;

                case BlockKind.Boxes:
                    for (int i = 0; i < 5; i++)
                    {
                        float size = 0.38f + 0.14f * MeshShape.Noise(seed + i);
                        float x = i < 3 ? (i - 1) * w * 0.32f : (i - 3.5f) * w * 0.4f, y = i < 3 ? 0f : 0.45f;
                        P(Look.Cardboard, x, y, (i % 2 - 0.5f) * 0.2f, size, size * 0.85f, size);
                        P(Look.Trim, x, y + size * 0.85f, (i % 2 - 0.5f) * 0.2f, 0.06f, 0.008f, size + 0.012f);
                    }

                    P(Look.Cardboard, 0.06f, 0.84f, 0f, 0.4f, h - 0.85f, 0.4f);
                    break;

                case BlockKind.Barrels:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = (i - 0.5f) * w * 0.52f;
                        Look paint = (i + variant) % 3 == 0 ? Look.CarBlue : (i + variant) % 3 == 1 ? Look.CarRust : Look.Leaves;
                        model.Of(paint).AddCylinder(x, h / 2f, 0f, 0.3f, h, 1, 12);
                        foreach (float y in new[] { h * 0.33f, h * 0.66f, h - 0.02f }) model.Of(Look.DarkMetal).AddCylinder(x, y, 0f, 0.315f, 0.035f, 1, 12);
                    }

                    break;

                case BlockKind.Pallet:
                    foreach (float s in new[] { -1f, 0f, 1f }) P(Look.Planks, s * (w / 2f - 0.06f), 0f, 0f, 0.1f, 0.1f, d);
                    for (int i = 0; i < 5; i++) P(Look.Planks, 0f, 0.1f, (i - 2) * d * 0.21f, w, 0.03f, d * 0.16f);
                    if (variant == 1)
                    {
                        for (int i = 0; i < 6; i++) P(Look.Goods, (i % 2 - 0.5f) * w * 0.46f, 0.13f + i / 2 * 0.24f, 0f, w * 0.44f, 0.22f, d * 0.8f, (0.05f, 0.05f));
                    }
                    else
                    {
                        for (int i = 0; i < 4; i++) P(i == 3 ? Look.Goods : Look.Cardboard, (i % 2 - 0.5f) * w * 0.46f, 0.13f, (i / 2 - 0.5f) * d * 0.46f, w * 0.42f, (h - 0.13f) * (0.7f + 0.3f * MeshShape.Noise(seed + i)), d * 0.42f);
                    }

                    break;

                case BlockKind.MetalRack:
                    foreach (float s in Two) foreach (float t in Two) P(Look.CarBlue, s * (w / 2f - 0.03f), 0f, t * (d / 2f - 0.03f), 0.05f, h, 0.05f);
                    for (int row = 0; row < 4; row++)
                    {
                        float y = 0.12f + row * (h - 0.2f) / 3.2f;
                        P(Look.MetalSheet, 0f, y, 0f, w, 0.04f, d);
                        for (int i = 0; i < 3 && row < 3; i++)
                        {
                            if (MeshShape.Noise(seed + row * 7 + i) < 0.3f) continue;
                            P(i % 2 == 0 ? Look.Cardboard : Goods[(row + i + variant) % Goods.Length], (i - 1) * w * 0.31f, y + 0.04f, 0f, w * 0.26f, 0.22f + 0.2f * MeshShape.Noise(seed + row + i * 3), d * 0.75f);
                        }
                    }

                    break;

                case BlockKind.ToolChest:
                    P(Look.CarRed, 0f, 0.1f, 0f, w, h - 0.1f, d);
                    foreach (float s in Two) model.Of(Look.Rubber).AddCylinder(s * w * 0.4f, 0.06f, 0f, 0.06f, 0.05f, 0, 8);
                    for (int i = 0; i < 5; i++) P(Look.MetalSheet, 0f, 0.2f + i * 0.17f, front - 0.015f, w - 0.1f, 0.03f, 0.02f);
                    break;

                case BlockKind.Workbench:
                    P(Look.Planks, 0f, 0.82f, 0f, w, 0.09f, d);
                    foreach (float s in Two) foreach (float t in Two) P(Look.Bark, s * (w / 2f - 0.08f), 0f, t * (d / 2f - 0.08f), 0.1f, 0.82f, 0.1f);
                    P(Look.Planks, 0f, 0.2f, 0f, w - 0.1f, 0.04f, d - 0.15f);
                    P(Look.Planks, 0f, 0.91f, back - 0.02f, w, h - 0.91f, 0.03f);
                    for (int i = 0; i < 5; i++)
                    {
                        P(i % 2 == 0 ? Look.DarkMetal : Look.Hydrant, -w * 0.38f + i * w * 0.19f, 1.08f, back - 0.05f, 0.05f, 0.3f, 0.03f);
                        P(Look.DarkMetal, -w * 0.38f + i * w * 0.19f, 1.34f, back - 0.058f, 0.14f, 0.06f, 0.04f);
                    }

                    P(Look.DarkMetal, w * 0.3f, 0.91f, -0.05f, 0.3f, 0.16f, 0.2f);
                    P(Look.CarRed, -w * 0.25f, 0.24f, 0f, 0.5f, 0.28f, 0.3f);
                    break;

                case BlockKind.Tires:
                    for (int i = 0; i < 4; i++) model.Of(Look.Rubber).AddCylinder((i % 2 - 0.5f) * 0.05f, 0.12f + i * 0.23f, (i % 3 - 1) * 0.03f, 0.39f, 0.21f, 1, 14);
                    model.Of(Look.DarkMetal).AddCylinder(0.02f, 0.93f, 0f, 0.2f, 0.02f, 1, 10);
                    break;

                case BlockKind.Machine:
                    P(Look.SidingGreen, 0f, 0f, 0f, w, h * 0.55f, d);
                    P(Look.SidingGreen, -w * 0.22f, h * 0.55f, 0.08f, w * 0.5f, h * 0.45f, d * 0.7f, (0.05f, 0.05f));
                    model.Of(Look.DarkMetal).AddCylinder(w * 0.26f, h * 0.68f, 0f, 0.24f, d * 0.8f, 2, 12);
                    P(Look.RoadLine, 0f, h * 0.3f, front - 0.01f, w - 0.1f, 0.07f, 0.02f);
                    P(Look.Rubber, -w * 0.25f, h * 0.7f, front + 0.2f, 0.36f, 0.22f, 0.04f);
                    foreach (float s in Two) P(s < 0f ? Look.Hydrant : Look.Leaves, -w * 0.25f + s * 0.08f, h * 0.62f, front + 0.19f, 0.06f, 0.06f, 0.04f);
                    break;

                case BlockKind.Monitor:
                    foreach (float s in Two) P(Look.DarkMetal, s * 0.12f, 0f, 0f, 0.05f, 0.05f, 0.42f);
                    P(Look.MetalSheet, 0f, 0.05f, 0f, 0.05f, 1.05f, 0.05f);
                    P(Look.Trim, 0f, 1.08f, 0f, 0.42f, 0.32f, 0.16f);
                    P(Look.Rubber, 0f, 1.12f, -0.085f, 0.35f, 0.24f, 0.01f);
                    P(Look.LeavesLight, 0f, 1.23f, -0.095f, 0.3f, 0.02f, 0.006f);
                    P(Look.SidingBlue, 0.12f, 1.4f, 0f, 0.1f, h - 1.4f, 0.06f);
                    break;

                case BlockKind.Blackboard:
                    foreach (float s in Two) P(Look.Bark, s * (w / 2f - 0.05f), 0f, 0f, 0.07f, h, 0.07f);
                    P(Look.Bark, 0f, 0.85f, 0.02f, w, h - 0.85f, 0.05f);
                    P(Look.Needles, 0f, 0.93f, -0.01f, w - 0.14f, h - 1.01f, 0.03f);
                    for (int i = 0; i < 4; i++) P(Look.Trim, -w * 0.22f + i % 2 * 0.2f, 1.2f + i * 0.2f, -0.03f, w * (0.5f - 0.08f * i), 0.02f, 0.006f);
                    P(Look.Bark, 0f, 0.82f, -0.05f, w * 0.7f, 0.03f, 0.08f);
                    break;

                case BlockKind.SchoolDesk:
                    P(Look.Planks, 0f, 0.7f, -0.2f, w, 0.04f, 0.5f);
                    foreach (float s in Two) P(Look.DarkMetal, s * (w / 2f - 0.05f), 0f, -0.2f, 0.04f, 0.7f, 0.4f);
                    P(Look.Planks, 0f, 0.42f, back - 0.18f, 0.44f, 0.04f, 0.36f);
                    P(Look.Planks, 0f, 0.58f, back - 0.02f, 0.44f, 0.24f, 0.03f);
                    foreach (float s in Two) P(Look.DarkMetal, s * 0.19f, 0f, back - 0.1f, 0.03f, 0.58f, 0.03f);
                    if (variant > 0) P(variant == 1 ? Look.Trim : Look.CarRed, -0.2f, 0.74f, -0.2f, 0.2f, 0.03f, 0.27f);
                    break;

                case BlockKind.Jukebox:
                    P(Look.CarRed, 0f, 0f, 0f, w, h * 0.72f, d);
                    P(Look.LeavesGold, 0f, h * 0.72f, 0f, w, h * 0.28f, d, (0.18f, 0f));
                    P(Look.Rubber, 0f, h * 0.52f, front - 0.01f, w * 0.7f, h * 0.24f, 0.02f);
                    foreach (float s in Two) P(Look.LeavesLight, s * w * 0.42f, 0.1f, front - 0.01f, 0.07f, h * 0.7f, 0.02f);
                    P(Look.MetalSheet, 0f, 0.12f, front - 0.01f, w * 0.62f, h * 0.3f, 0.02f);
                    break;

                case BlockKind.LockerRow:
                    P(Look.CarBlue, 0f, 0f, 0.02f, w, h, d - 0.04f);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -w / 2f + (i + 0.5f) * w / 4f;
                        if (i == variant + 1) P(Look.Rubber, x, 0.06f, front + 0.012f, w / 4f - 0.05f, h - 0.12f, 0.02f);
                        else P(Look.CarBlue, x, 0.05f, front + 0.01f, w / 4f - 0.03f, h - 0.1f, 0.03f);
                        for (int j = 0; j < 3; j++) P(Look.Rubber, x, h - 0.3f + j * 0.06f, front - 0.008f, w * 0.12f, 0.015f, 0.01f);
                    }

                    break;

                case BlockKind.GunRack:
                    P(Look.Bark, 0f, 0f, 0.05f, w, h, d - 0.1f);
                    P(Look.Rubber, 0f, 0.3f, -0.1f, w - 0.12f, h - 0.4f, 0.02f);
                    for (int i = 0; i < 5; i++)
                    {
                        // Two are left.
                        if (i % 2 == variant % 2) continue;
                        float x = -w * 0.36f + i * w * 0.18f;
                        P(Look.Bark, x, 0.4f, -0.14f, 0.07f, 0.4f, 0.05f);
                        P(Look.DarkMetal, x, 0.75f, -0.14f, 0.04f, 0.75f, 0.04f);
                    }

                    P(Look.Leaves, 0f, 0f, front + 0.12f, w * 0.8f, 0.24f, 0.24f);
                    break;

                case BlockKind.Bench:
                case BlockKind.Pew:
                    P(Look.Planks, 0f, 0.42f, 0f, w, 0.05f, d);
                    foreach (float s in Two) P(Look.Bark, s * (w / 2f - 0.12f), 0f, 0f, 0.08f, 0.42f, d - 0.06f);
                    if (kind == BlockKind.Pew) P(Look.Planks, 0f, 0.47f, back - 0.04f, w, h - 0.47f, 0.05f);
                    break;

                case BlockKind.Altar:
                    P(Look.Stone, 0f, 0f, 0f, w, h - 0.06f, d, (-0.05f, -0.03f));
                    P(Look.Trim, 0f, h - 0.06f, 0f, w + 0.1f, 0.06f, d + 0.1f);
                    P(Look.LeavesGold, 0f, h, 0.1f, 0.07f, 0.7f, 0.05f);
                    P(Look.LeavesGold, 0f, h + 0.42f, 0.1f, 0.36f, 0.07f, 0.05f);
                    foreach (float s in Two) P(Look.Goods, s * w * 0.36f, h, 0f, 0.07f, 0.28f, 0.07f);
                    break;

                case BlockKind.HayStack:
                    for (int i = 0; i < 5; i++)
                    {
                        float y = i < 3 ? 0f : 0.72f, x = i < 3 ? (i - 1) * w * 0.33f : (i - 3.5f) * w * 0.36f;
                        P(i % 2 == 0 ? Look.LeavesDry : Look.LeavesGold, x, y, 0f, w * 0.32f, 0.7f, d - 0.1f * (i % 2));
                        P(Look.Bark, x, y + 0.2f, front + 0.02f, w * 0.33f, 0.03f, 0.05f);
                    }

                    break;

                case BlockKind.Tractor:
                    P(variant == 1 ? Look.CarBlue : Look.CarRed, 0f, 0.7f, front + 0.85f, 0.75f, 0.6f, 1.6f, (0.03f, 0.05f));
                    P(Look.DarkMetal, 0f, 0.5f, 0f, 0.6f, 0.25f, d - 0.5f);
                    P(Look.DarkMetal, 0f, 0.75f, front + 0.03f, 0.6f, 0.45f, 0.05f);
                    model.Of(Look.DarkMetal).AddCylinder(0.25f, 1.6f, front + 0.6f, 0.05f, 0.8f, 1, 7);
                    foreach (float s in Two)
                    {
                        model.Of(Look.Rubber).AddCylinder(s * (w / 2f - 0.17f), 0.72f, back - 0.75f, 0.72f, 0.33f, 0, 16);
                        model.Of(Look.RoadLine).AddCylinder(s * (w / 2f - 0.16f), 0.72f, back - 0.75f, 0.36f, 0.35f, 0, 10);
                        model.Of(Look.Rubber).AddCylinder(s * (w / 2f - 0.28f), 0.38f, front + 0.5f, 0.38f, 0.22f, 0, 12);
                        P(variant == 1 ? Look.CarBlue : Look.CarRed, s * (w / 2f - 0.2f), 1.45f, back - 0.75f, 0.4f, 0.06f, 1f);
                    }

                    P(Look.Rubber, 0f, 0.95f, back - 0.7f, 0.5f, 0.12f, 0.5f);
                    P(Look.Rubber, 0f, 1.05f, back - 0.42f, 0.5f, 0.45f, 0.08f);
                    P(Look.DarkMetal, 0f, 1.3f, 0.1f, 0.4f, 0.04f, 0.3f);
                    break;

                case BlockKind.DinnerTable:
                case BlockKind.LowTable:
                    float leg = h - 0.06f;
                    P(wood, 0f, leg, 0f, w, 0.06f, d);
                    foreach (float s in Two) foreach (float t in Two) P(wood, s * (w / 2f - 0.08f), 0f, t * (d / 2f - 0.08f), 0.07f, leg, 0.07f);
                    for (int i = 0; i < 3; i++)
                    {
                        if (MeshShape.Noise(seed + i) < 0.35f) continue;
                        model.Of(i == 1 ? Look.CarRed : Look.Trim).AddCylinder((i - 1) * w * 0.27f, h + 0.02f, (i % 2 - 0.5f) * d * 0.3f, i == 1 ? 0.05f : 0.11f, i == 1 ? 0.12f : 0.025f, 1, 8);
                    }

                    break;

                case BlockKind.Chair:
                    P(wood, 0f, 0.43f, 0f, w, 0.05f, d);
                    P(wood, 0f, 0.48f, back - 0.03f, w, h - 0.48f, 0.05f);
                    foreach (float s in Two) foreach (float t in Two) P(wood, s * (w / 2f - 0.04f), 0f, t * (d / 2f - 0.04f), 0.05f, 0.43f, 0.05f);
                    break;

                case BlockKind.Container:
                    Look steel = variant == 0 ? Look.CarBlue : variant == 1 ? Look.CarRust : Look.SidingGreen;
                    P(steel, 0f, 0.1f, 0f, w - 0.08f, h - 0.16f, d - 0.08f);
                    foreach (float s in Two)
                    {
                        foreach (float t in Two) P(Look.DarkMetal, s * (w / 2f - 0.06f), 0f, t * (d / 2f - 0.06f), 0.13f, h, 0.13f);
                        for (float z = front + 0.4f; z < back - 0.2f; z += 0.42f) P(steel, s * (w / 2f - 0.03f), 0.18f, z, 0.05f, h - 0.36f, 0.2f);
                        P(Look.MetalSheet, s * 0.2f, 0.25f, front + 0.02f, 0.05f, h - 0.5f, 0.05f);
                    }

                    break;

                case BlockKind.Boat:
                    P(Look.Trim, 0f, 0.35f, 0f, w, 0.55f, d * 0.72f, (-0.12f, 0f));
                    P(Look.Trim, 0f, 0.45f, front + d * 0.09f, w * 0.7f, 0.45f, d * 0.22f, (-0.1f, -0.1f));
                    P(Look.CarBlue, 0f, 0.78f, 0f, w + 0.02f, 0.1f, d * 0.73f);
                    P(Look.Planks, 0f, 0.905f, 0f, w - 0.2f, 0.02f, d * 0.66f);
                    P(Look.Trim, 0f, 0.9f, d * 0.06f, w * 0.62f, h - 0.95f, d * 0.24f, (0.06f, 0.1f));
                    P(Look.Glass, 0f, 1.25f, -d * 0.062f, w * 0.5f, 0.35f, 0.04f);
                    P(Look.DarkMetal, 0f, 0.4f, back - 0.25f, 0.4f, 0.8f, 0.35f);
                    foreach (float t in Two) P(Look.Bark, 0f, 0f, t * d * 0.22f, w * 0.8f, 0.36f, 0.2f);
                    break;

                case BlockKind.Tent:
                    Look canvas = variant == 0 ? Look.LeavesGold : variant == 1 ? Look.ArmyGreen : Look.CarBlue;
                    model.Of(canvas).AddBox(0f, 0f, 0f, w, h, d, (w * 0.48f, 0.03f));
                    P(Look.Rubber, 0f, 0f, front - 0.005f, w * 0.34f, h * 0.7f, 0.02f, (w * 0.15f, 0f));
                    break;

                case BlockKind.PicnicTable:
                    P(Look.Planks, 0f, 0.72f, 0f, w, 0.06f, 0.75f);
                    foreach (float s in Two)
                    {
                        P(Look.Planks, 0f, 0.42f, s * (d / 2f - 0.15f), w, 0.05f, 0.28f);
                        P(Look.Bark, s * w * 0.35f, 0.38f, 0f, 0.09f, 0.07f, d - 0.1f);
                        P(Look.Bark, s * w * 0.35f, 0f, 0f, 0.09f, 0.72f, 0.5f);
                    }

                    break;

                case BlockKind.HayRoll:
                    model.Of(Look.LeavesGold).AddCylinder(0f, h / 2f, 0f, h / 2f, w, 0, 14);
                    foreach (float s in Two) model.Of(Look.LeavesDry).AddCylinder(s * w * 0.28f, h / 2f, 0f, h / 2f + 0.01f, 0.05f, 0, 14);
                    break;

                case BlockKind.Rock:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i - 1.5f) * w * 0.26f, size = 0.75f + 0.35f * MeshShape.Noise(seed + i);
                        model.Of(i % 2 == 0 ? Look.Stone : Look.Concrete).AddBlob(x, h * 0.28f, (i % 2 - 0.5f) * d * 0.3f, w * 0.24f * size, h * 0.72f * size, seed + i);
                    }

                    break;

                case BlockKind.PlaneBody:
                    // Lies on its belly, broken off at the back.
                    model.Of(Look.Trim).AddCylinder(0f, h / 2f, d * 0.04f, h / 2f, d * 0.8f, 2, 14);
                    model.Of(Look.Rubber).AddCylinder(0f, h / 2f, back - d * 0.055f, h * 0.44f, 0.05f, 2, 14);
                    // The nose, in rings that get smaller.
                    for (int i = 0; i < 4; i++) model.Of(i == 1 ? Look.Rubber : Look.Trim).AddCylinder(0f, h * (0.48f - i * 0.03f), front + d * 0.14f - i * 0.42f, h * (0.46f - i * 0.075f), 0.44f, 2, 14);
                    foreach (float s in Two)
                    {
                        P(Look.CarBlue, s * (w / 2f - 0.005f), h * 0.36f, d * 0.04f, 0.04f, 0.2f, d * 0.78f);
                        for (int i = 0; i < 8; i++) P(Look.Rubber, s * (w / 2f - 0.02f), h * 0.55f, front + d * 0.2f + i * d * 0.085f, 0.06f, 0.3f, 0.24f);
                    }

                    // A door that somebody kicked out.
                    P(Look.Rubber, -w / 2f + 0.03f, 0.35f, front + d * 0.3f, 0.1f, 1.9f, 0.95f);
                    for (int i = 0; i < 6; i++) P(Look.MetalSheet, (i - 2.5f) * w * 0.17f, h * (0.12f + 0.75f * MeshShape.Noise(seed + i)), back - 0.35f, 0.35f, 0.3f, 0.5f + 0.5f * MeshShape.Noise(seed + i + 9));
                    model.Of(Look.Dirt).AddPatch(0f, 0.03f, back, w * 0.95f, seed);
                    break;

                case BlockKind.PlaneWing:
                    P(Look.Trim, 0f, 0.15f, 0f, w, 0.3f, d, (w * 0.1f, 0.1f));
                    P(Look.MetalSheet, w * 0.42f, 0.17f, 0f, 0.3f, 0.2f, d * 0.92f);
                    P(Look.CarBlue, 0f, 0.16f, front + 0.25f, w * 0.8f, 0.31f, 0.4f, (w * 0.08f, 0f));
                    model.Of(Look.DarkMetal).AddCylinder(-w * 0.1f, h * 0.55f, d * 0.12f, 0.5f, 1.7f, 0, 12);
                    model.Of(Look.Rubber).AddCylinder(-w * 0.1f - 0.86f, h * 0.55f, d * 0.12f, 0.4f, 0.06f, 0, 12);
                    break;

                case BlockKind.PlaneTail:
                    for (int i = 0; i < 4; i++) model.Of(Look.Trim).AddCylinder(0f, 0.95f + i * 0.08f, front + d * (0.14f + i * 0.2f), 0.95f - i * 0.17f, d * 0.21f, 2, 12);
                    model.Of(Look.Rubber).AddCylinder(0f, 0.95f, front + 0.02f, 0.86f, 0.05f, 2, 12);
                    P(Look.CarBlue, 0f, 1.3f, back - d * 0.24f, 0.16f, h - 1.3f, d * 0.42f, (0.02f, d * 0.1f));
                    P(Look.Trim, 0f, 1.35f, back - d * 0.2f, w, 0.12f, d * 0.26f, (0.1f, 0.06f));
                    break;

                case BlockKind.PlaneSeats:
                    foreach (float s in Two)
                    {
                        P(Look.CarBlue, s * w * 0.25f, 0.34f, -0.04f, w * 0.44f, 0.14f, d - 0.12f);
                        P(Look.CarBlue, s * w * 0.25f, 0.48f, back - 0.09f, w * 0.44f, h - 0.48f, 0.15f);
                        P(Look.Trim, s * w * 0.25f, h - 0.22f, back - 0.175f, w * 0.3f, 0.2f, 0.03f);
                        P(Look.DarkMetal, s * w * 0.25f, 0f, 0f, 0.06f, 0.34f, d * 0.6f);
                    }

                    break;

                case BlockKind.Shipwreck:
                    // The bow is on the sand, and the stern in the water.
                    P(Look.CarRust, 0f, 0f, d * 0.1f, w, h * 0.56f, d * 0.74f, (-0.35f, 0f));
                    P(Look.CarRust, 0f, 0f, front + d * 0.16f, w * 0.82f, h * 0.56f, d * 0.14f, (-0.3f, -0.25f));
                    P(Look.CarRust, 0f, 0.1f, front + d * 0.05f, w * 0.42f, h * 0.55f, d * 0.1f, (-0.2f, -0.3f));
                    P(Look.BarnRed, 0f, 0f, d * 0.1f, w * 0.96f, 0.5f, d * 0.76f, (-0.12f, 0f));
                    P(Look.Planks, 0f, h * 0.56f, d * 0.08f, w + 0.4f, 0.06f, d * 0.72f);
                    P(Look.SidingWhite, 0f, h * 0.58f, d * 0.26f, w * 0.6f, h * 0.3f, d * 0.24f);
                    P(Look.Glass, 0f, h * 0.7f, d * 0.139f, w * 0.52f, h * 0.12f, 0.04f);
                    P(Look.SidingWhite, 0f, h * 0.88f, d * 0.26f, w * 0.66f, 0.1f, d * 0.27f);
                    model.Of(Look.CarRed).AddCylinder(0f, h * 0.88f + 0.9f, d * 0.31f, 0.55f, 1.7f, 1, 12);
                    model.Of(Look.DarkMetal).AddCylinder(0f, h + 0.9f, -d * 0.12f, 0.09f, h * 0.9f, 1, 7);
                    P(Look.DarkMetal, 0f, h * 1.02f, -d * 0.2f, 0.1f, 0.1f, d * 0.16f);
                    // Holes in the side, and what fell out of them.
                    foreach (float s in Two) P(Look.Rubber, s * (w / 2f + 0.06f), 0.5f, s * d * 0.09f, 0.12f, 1.1f, 2.2f, (0f, 0.4f));
                    for (int i = 0; i < 5; i++) P(Look.DarkMetal, (i % 2 - 0.5f) * (w + 0.3f), h * 0.58f, (i - 2f) * d * 0.13f, 0.06f, 0.75f, 0.06f);
                    break;

                case BlockKind.Mound:
                    // The slope goes on beyond the solid part, down to the ground.
                    const float foot = 1.6f;
                    MeshShape earth = model.Of(Look.Grass);
                    earth.AddFace((0f, 1f, -1f), (-w / 2f - foot, 0f, front - foot), (w / 2f + foot, 0f, front - foot), (w / 2f, h, back - 0.3f), (-w / 2f, h, back - 0.3f));
                    earth.AddFace((0f, 1f, 0f), (-w / 2f, h, back - 0.3f), (w / 2f, h, back - 0.3f), (w / 2f, h, back + 0.35f), (-w / 2f, h, back + 0.35f));
                    foreach (float s in Two) earth.AddFace((s, 0.5f, 0f), (s * (w / 2f + foot), 0f, front - foot), (s * w / 2f, h, back - 0.3f), (s * w / 2f, h, back + 0.35f), (s * (w / 2f + 0.2f), 0f, back + 0.35f));
                    break;

                case BlockKind.RadarTower:
                    const int floors = 5;
                    float body2 = h * 0.78f, storey = body2 / floors;
                    foreach (float s in Two)
                    {
                        foreach (float t in Two)
                        {
                            for (int i = 0; i < floors; i++)
                            {
                                float low = w / 2f * (1f - i * 0.11f);
                                P(Look.MetalSheet, s * (low - 0.13f), i * storey, t * (low - 0.13f), 0.14f, storey + 0.05f, 0.14f);
                            }
                        }
                    }

                    for (int i = 1; i <= floors; i++)
                    {
                        float half = w / 2f * (1f - (i - 1) * 0.11f) - 0.13f;
                        foreach (float s in Two)
                        {
                            P(Look.MetalSheet, 0f, i * storey - 0.1f, s * half, half * 2f, 0.09f, 0.09f);
                            P(Look.MetalSheet, s * half, i * storey - 0.1f, 0f, 0.09f, 0.09f, half * 2f);
                            Brace(s * half, (i - 1) * storey, i * storey, half, i % 2 == 0);
                        }
                    }

                    P(Look.DarkMetal, 0f, body2, 0f, w * 0.75f, 0.12f, d * 0.75f);
                    P(Look.DarkMetal, 0f, body2 + 0.12f, 0f, 0.5f, 0.8f, 0.5f);
                    // The dish, bent in three parts, and what it catches.
                    P(Look.SidingWhite, 0f, body2 + 0.7f, -0.35f, 1.9f, h * 0.17f, 0.12f);
                    foreach (float s in Two) P(Look.SidingWhite, s * 1.45f, body2 + 0.7f, -0.6f, 1.1f, h * 0.17f, 0.12f);
                    P(Look.DarkMetal, 0f, body2 + 0.9f, -1.1f, 0.12f, 0.12f, 1.5f);
                    P(Look.CarRed, 0f, body2 + 0.85f, -1.85f, 0.26f, 0.26f, 0.26f);
                    P(Look.CarRed, 0f, h - 0.15f, 0f, 0.14f, 0.3f, 0.14f);
                    P(Look.Concrete, 0f, 0f, 0f, w + 0.4f, 0.18f, d + 0.4f);
                    break;

                case BlockKind.Palisade:
                    int trunks = Math.Max(2, (int)Math.Round(w / 0.34f));
                    for (int i = 0; i < trunks; i++)
                    {
                        float tall = h * (0.82f + 0.2f * MeshShape.Noise(seed + i)), at = -w / 2f + (i + 0.5f) * w / trunks, aside2 = (MeshShape.Noise(seed + i + 200) - 0.5f) * 0.12f;
                        Look bark = i % 5 == 2 ? Look.Bark : Look.DeadWood;
                        model.Of(bark).AddCylinder(at, tall * 0.42f, aside2, 0.17f, tall * 0.84f, 1, 6);
                        model.Of(Look.Planks).AddCone(at, tall * 0.84f, aside2, 0.17f, 0.01f, tall * 0.16f, 6);
                    }

                    foreach (float y in new[] { 0.6f, 1.6f }) P(Look.Bark, 0f, y, back + 0.03f, w, 0.13f, 0.09f);
                    break;

                case BlockKind.Sandbags:
                    int rows = Math.Max(1, (int)Math.Round(h / 0.24f));
                    for (int row = 0; row < rows; row++)
                    {
                        int bags = Math.Max(2, (int)(w / 0.6f)) - row % 2;
                        float deep = d * (1f - row * 0.1f);
                        for (int i = 0; i < bags; i++) P(i % 3 == row % 3 ? Look.Cardboard : Look.Sand, (i - (bags - 1) / 2f) * w / Math.Max(2, (int)(w / 0.6f)), row * h / rows, 0f, w / Math.Max(2, (int)(w / 0.6f)) - 0.03f, h / rows - 0.01f, deep, (0.05f, 0.06f));
                    }

                    break;

                case BlockKind.Grill:
                    model.Of(Look.CarRed).AddCone(0f, 0.55f, 0f, 0.14f, w * 0.48f, 0.24f, 10);
                    model.Of(Look.DarkMetal).AddCylinder(0f, 0.8f, 0f, w * 0.46f, 0.03f, 1, 10);
                    for (int i = 0; i < 3; i++) P(Look.DarkMetal, (float)Math.Sin(i * 2.09) * w * 0.3f, 0f, (float)Math.Cos(i * 2.09) * w * 0.3f, 0.04f, 0.6f, 0.04f);
                    foreach (float s in Two) P(Look.MetalSheet, s * 0.1f, 0.82f, 0f, 0.12f, 0.04f, 0.16f);
                    break;

                case BlockKind.CookPot:
                    for (int i = 0; i < 8; i++) P(Look.Stone, (float)Math.Sin(i * 0.785) * w * 0.42f, 0f, (float)Math.Cos(i * 0.785) * w * 0.42f, 0.27f, 0.2f, 0.24f);
                    for (int i = 0; i < 3; i++) P(Look.Bark, (i - 1) * 0.16f, 0.02f, 0f, 0.1f, 0.12f, 0.6f);
                    foreach (float s in Two) P(Look.Bark, s * w * 0.56f, 0f, 0f, 0.07f, h, 0.07f);
                    P(Look.DarkMetal, 0f, h - 0.08f, 0f, w * 1.3f, 0.04f, 0.04f);
                    P(Look.DarkMetal, 0f, 0.78f, 0f, 0.02f, h - 0.86f, 0.02f);
                    model.Of(Look.DarkMetal).AddCylinder(0f, 0.58f, 0f, 0.24f, 0.38f, 1, 12);
                    model.Of(Look.BarnRed).AddCylinder(0f, 0.765f, 0f, 0.2f, 0.02f, 1, 12);
                    break;

                case BlockKind.Post:
                    P(Look.Bark, 0f, 0f, 0f, w, h, d);
                    break;

                case BlockKind.FloorLamp:
                    model.Of(Look.DarkMetal).AddCylinder(0f, 0.02f, 0f, 0.16f, 0.04f, 1, 10);
                    model.Of(Look.DarkMetal).AddCylinder(0f, h * 0.45f, 0f, 0.018f, h * 0.9f, 1, 6);
                    model.Of(variant == 1 ? Look.BarnRed : Look.Goods).AddCone(0f, h - 0.3f, 0f, 0.2f, 0.12f, 0.3f, 10);
                    break;

                case BlockKind.CoatRack:
                    model.Of(Look.Bark).AddCylinder(0f, 0.03f, 0f, 0.19f, 0.05f, 1, 8);
                    model.Of(Look.Bark).AddCylinder(0f, h / 2f, 0f, 0.028f, h, 1, 6);
                    foreach (float s in Two)
                    {
                        P(Look.Bark, 0f, h - 0.16f + s * 0.05f, 0f, s < 0f ? 0.42f : 0.05f, 0.035f, s < 0f ? 0.05f : 0.38f);
                        P(s < 0f ? cloth : Look.BarnRed, s * 0.13f, h - 0.92f, -0.02f, 0.2f, 0.72f, 0.26f, (0.05f, 0.05f));
                    }

                    model.Of(Look.LeavesDry).AddCylinder(0f, h + 0.02f, 0f, 0.15f, 0.05f, 1, 9);
                    break;

                case BlockKind.Basket:
                    P(Look.Goods, 0f, 0f, 0f, w, h - 0.08f, d, (-0.03f, -0.03f));
                    P(Look.Planks, 0f, h * 0.35f, 0f, w + 0.05f, 0.04f, d + 0.05f);
                    for (int i = 0; i < 4; i++) P(i % 2 == 0 ? cloth : Look.Plaster, (i % 2 - 0.5f) * 0.17f, h - 0.1f, (i / 2 - 0.5f) * 0.15f, 0.24f, 0.09f + 0.03f * i, 0.2f, (0.04f, 0.04f));
                    break;

                case BlockKind.CounterRow:
                    P(Look.SidingWhite, 0f, 0.08f, 0f, w, h - 0.13f, d - 0.04f);
                    P(Look.Rubber, 0f, 0f, 0.03f, w - 0.04f, 0.08f, d - 0.12f);
                    P(Look.Bark, 0f, h - 0.05f, 0f, w + 0.02f, 0.05f, d + 0.02f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * w / 3f;
                        P(Look.Trim, x, 0.12f, front + 0.012f, w / 3f - 0.05f, h - 0.38f, 0.025f);
                        P(Look.Trim, x, h - 0.23f, front + 0.012f, w / 3f - 0.05f, 0.15f, 0.025f);
                        P(Look.DarkMetal, x, h - 0.17f, front - 0.012f, 0.13f, 0.025f, 0.03f);
                        P(Look.DarkMetal, x + w * 0.11f, h - 0.42f, front - 0.012f, 0.025f, 0.12f, 0.03f);
                    }

                    // A microwave or a board with a knife, and jars.
                    if (variant == 0)
                    {
                        P(Look.DarkMetal, -w * 0.27f, h, 0.06f, 0.48f, 0.28f, 0.34f);
                        P(Look.Glass, -w * 0.3f, h + 0.05f, -0.115f, 0.32f, 0.18f, 0.02f);
                    }
                    else
                    {
                        P(Look.Planks, -w * 0.25f, h, -0.02f, 0.4f, 0.025f, 0.26f);
                        P(Look.MetalSheet, -w * 0.28f, h + 0.025f, -0.02f, 0.2f, 0.01f, 0.035f);
                        P(Look.CarRed, -w * 0.15f, h + 0.025f, 0.03f, 0.07f, 0.06f, 0.07f, (0.01f, 0.01f));
                    }

                    for (int i = 0; i < 4; i++) model.Of(Goods[(i + variant * 2) % Goods.Length]).AddCylinder(w * (0.06f + 0.11f * i), h + 0.07f + 0.02f * (i % 2), 0.13f, 0.05f, 0.14f + 0.04f * (i % 2), 1, 8);
                    model.Of(Look.Trim).AddCylinder(w * 0.3f, h + 0.02f, -0.12f, 0.11f, 0.03f, 1, 10);
                    break;

                case BlockKind.BlanketChest:
                    P(wood, 0f, 0f, 0f, w, h - 0.12f, d);
                    P(Look.Bark, 0f, h - 0.12f, 0f, w + 0.03f, 0.1f, d + 0.03f, (0.02f, 0.05f));
                    foreach (float s in Two) P(Look.DarkMetal, s * w * 0.36f, 0f, 0f, 0.05f, h - 0.13f, d + 0.02f);
                    P(Look.DarkMetal, 0f, h - 0.2f, front - 0.02f, 0.09f, 0.12f, 0.03f);
                    P(cloth, w * 0.12f, h - 0.02f, 0f, w * 0.42f, 0.09f, d * 0.7f, (0.03f, 0.03f));
                    break;

                case BlockKind.WasteBin:
                    model.Of(variant == 1 ? Look.CarBlue : Look.DarkMetal).AddCone(0f, 0f, 0f, w * 0.36f, w * 0.46f, h - 0.06f, 9);
                    for (int i = 0; i < 3; i++) model.Of(i == 1 ? Look.Cardboard : Look.Trim).AddBlob((i - 1) * 0.08f, h - 0.05f, (i % 2 - 0.5f) * 0.09f, 0.08f, 0.07f, seed + i);
                    model.Of(Look.Trim).AddBlob(w * 0.6f, 0.05f, front - 0.02f, 0.06f, 0.05f, seed + 5);
                    break;

                case BlockKind.Picture:
                    P(Look.Bark, 0f, 0f, 0f, w, h, d);
                    P(Look.Trim, 0f, 0.05f, front - 0.003f, w - 0.1f, h - 0.1f, 0.014f);
                    // A landscape, or somebody.
                    if (w > h)
                    {
                        P(Look.SidingBlue, 0f, h * 0.45f, front - 0.012f, w - 0.2f, h * 0.38f, 0.012f);
                        P(variant == 1 ? Look.LeavesGold : Look.Leaves, 0f, h * 0.17f, front - 0.012f, w - 0.2f, h * 0.28f, 0.012f);
                        P(Look.Needles, -w * 0.15f, h * 0.3f, front - 0.02f, w * 0.14f, h * 0.3f, 0.01f, (0.04f, 0f));
                    }
                    else
                    {
                        P(Look.Needles, 0f, h * 0.17f, front - 0.012f, w - 0.2f, h * 0.66f, 0.012f);
                        P(cloth, 0f, h * 0.17f, front - 0.02f, w * 0.42f, h * 0.27f, 0.01f, (0.05f, 0f));
                        P(Look.Goods, 0f, h * 0.44f, front - 0.02f, w * 0.2f, h * 0.2f, 0.01f);
                    }

                    break;

                case BlockKind.Poster:
                    P(variant == 0 ? Look.Hydrant : variant == 1 ? Look.CarBlue : Look.Goods, 0f, 0f, 0f, w, h, d);
                    P(Look.Trim, 0f, h * 0.76f, front - 0.003f, w * 0.8f, h * 0.12f, 0.008f);
                    P(variant == 2 ? Look.Hydrant : Look.LeavesGold, 0f, h * 0.3f, front - 0.003f, w * 0.5f, h * 0.36f, 0.008f, (0.06f, 0f));
                    foreach (float y in new[] { 0.08f, 0.17f }) P(Look.Trim, 0f, h * y, front - 0.003f, w * 0.7f, h * 0.035f, 0.008f);
                    break;

                case BlockKind.WallClock:
                    model.Of(Look.Rubber).AddCylinder(0f, h / 2f, 0f, w / 2f, d, 2, 14);
                    model.Of(Look.Trim).AddCylinder(0f, h / 2f, front, w / 2f - 0.03f, 0.02f, 2, 14);
                    P(Look.Rubber, 0f, h / 2f, front - 0.018f, 0.02f, h * 0.32f, 0.01f);
                    P(Look.Rubber, w * 0.11f, h / 2f, front - 0.018f, w * 0.22f, 0.02f, 0.01f);
                    break;

                case BlockKind.WallShelf:
                    P(wood, 0f, 0.1f, 0f, w, 0.035f, d);
                    foreach (float s in Two) P(Look.DarkMetal, s * w * 0.36f, 0f, back - 0.05f, 0.03f, 0.1f, 0.1f);
                    for (int i = 0; i < 6; i++) P(Goods[(i + variant) % Goods.Length], -w * 0.42f + i * 0.055f, 0.135f, 0.02f, 0.045f, 0.18f + 0.07f * MeshShape.Noise(seed + i), d * 0.7f);
                    model.Of(Look.BarnRed).AddCone(w * 0.12f, 0.135f, 0f, 0.05f, 0.07f, 0.11f, 7);
                    model.Of(Look.Leaves).AddBlob(w * 0.12f, 0.31f, 0f, 0.1f, 0.1f, seed);
                    P(Look.Cardboard, w * 0.34f, 0.135f, 0.02f, 0.2f, 0.15f, d * 0.75f);
                    break;

                case BlockKind.NoticeBoard:
                    P(Look.Bark, 0f, 0f, 0f, w, h, d);
                    P(Look.Cardboard, 0f, 0.04f, front - 0.003f, w - 0.08f, h - 0.08f, 0.012f);
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i % 4 - 1.5f) * w * 0.22f + 0.05f * MeshShape.Noise(seed + i), y = i < 4 ? h * 0.52f : h * 0.14f;
                        P(i % 3 == 0 ? Look.LeavesGold : i % 3 == 1 ? Look.Trim : Look.SidingBlue, x, y, front - 0.013f, 0.16f, 0.2f + 0.06f * MeshShape.Noise(seed + i + 20), 0.01f);
                        P(Look.Hydrant, x, y + 0.17f, front - 0.024f, 0.02f, 0.02f, 0.012f);
                    }

                    break;

                case BlockKind.Radiator:
                    for (int i = 0; i < 9; i++) P(Look.Trim, (i - 4) * w / 9f, 0f, 0f, w / 9f - 0.03f, h, d);
                    foreach (float y in new[] { 0.08f, h - 0.12f }) P(Look.Trim, 0f, y, 0f, w, 0.05f, d * 0.5f);
                    P(Look.DarkMetal, w / 2f + 0.03f, 0.08f, 0f, 0.08f, 0.05f, 0.05f);
                    break;

                case BlockKind.Clothes:
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (MeshShape.Noise(seed + i) - 0.5f) * 0.4f, z = (i - 1) * 0.22f;
                        Look fabric = i == 1 ? Look.Plaster : Cloths[(variant + i) % Cloths.Length];
                        P(fabric, x, 0.02f, z, 0.32f, 0.035f + i * 0.008f, 0.24f, (0.05f, 0.05f));
                        P(fabric, x + 0.17f, 0.02f, z + 0.03f, 0.14f, 0.028f + i * 0.008f, 0.09f, (0.02f, 0.02f));
                    }

                    break;

                case BlockKind.Bottles:
                    for (int i = 0; i < 4; i++)
                    {
                        Look glass = i % 2 == 0 ? Look.Needles : i == 1 ? Look.MetalSheet : Look.CarRed;
                        float x = (i - 1.5f) * 0.18f, z = (MeshShape.Noise(seed + i) - 0.5f) * 0.4f;
                        // Some stand, and some have fallen over.
                        if (i % 2 == 1) model.Of(glass).AddCylinder(x, 0.055f, z, 0.035f, 0.12f, i == 1 ? 0 : 2, 7);
                        else
                        {
                            model.Of(glass).AddCylinder(x, 0.1f, z, 0.035f, 0.16f, 1, 7);
                            model.Of(glass).AddCylinder(x, 0.21f, z, 0.013f, 0.07f, 1, 6);
                        }
                    }

                    break;

                case BlockKind.Books:
                    for (int i = 0; i < 3; i++) P(Goods[(i + variant) % Goods.Length], 0.02f * i, 0.02f + i * 0.04f, 0.01f * i, 0.2f, 0.038f, 0.27f);
                    P(Goods[(variant + 3) % Goods.Length], -0.26f, 0.02f, 0.1f, 0.27f, 0.035f, 0.2f);
                    P(Look.Trim, 0.24f, 0.02f, -0.17f, 0.3f, 0.02f, 0.2f);
                    P(Look.Bark, 0.24f, 0.015f, -0.17f, 0.32f, 0.012f, 0.22f);
                    break;

                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }

            return model;

            void P(Look look, float x, float y, float z, float wide, float high, float deep, (float, float) taper = default) =>
                model.Of(look).AddBox(x, y, z, wide, high, deep, taper);

            // A thin bar from one corner to the other, seen from both sides of the tower.
            void Brace(float at, float from, float to, float half, bool isMirrored)
            {
                float a = isMirrored ? -half : half;
                const float thin = 0.05f;
                foreach (float s in Two)
                {
                    model.Of(Look.MetalSheet).AddFace((0f, 0f, s), (a - thin, from, at + s * 0.03f), (a + thin, from, at + s * 0.03f), (-a + thin, to, at + s * 0.03f), (-a - thin, to, at + s * 0.03f));
                    model.Of(Look.MetalSheet).AddFace((s, 0f, 0f), (at + s * 0.03f, from, a - thin), (at + s * 0.03f, from, a + thin), (at + s * 0.03f, to, -a + thin), (at + s * 0.03f, to, -a - thin));
                }
            }

            void Case(Look look, int rows)
            {
                P(look, 0f, 0f, back - 0.015f, w, h, 0.03f);
                foreach (float s in Two) P(look, s * (w / 2f - 0.02f), 0f, 0f, 0.04f, h, d);
                for (int i = 0; i <= rows; i++) P(look, 0f, i * (h - 0.04f) / rows, 0f, w, 0.04f, d);
            }
        }

        private static readonly float[] Two = { -1f, 1f };

        /// <summary>What shows that somebody has searched it: an open door or drawer. Empty for things without any.</summary>
        public static TownModel.Model OfOpened(BlockKind kind, float w, float d, float h)
        {
            var model = new TownModel.Model();
            float front = -d / 2f;
            switch (kind)
            {
                case BlockKind.Refrigerator: Door(Look.Trim, 0f, w, 0.05f, h * 0.68f - 0.06f); break;
                case BlockKind.Cupboard: Door(Look.SidingWhite, -w / 4f, w / 2f, 0.08f, h - 0.2f); break;
                case BlockKind.Wardrobe: Door(Look.Bark, -w / 4f, w / 2f, 0.08f, h - 0.2f); break;
                case BlockKind.LockerRow: Door(Look.CarBlue, -w * 0.375f, w / 4f, 0.05f, h - 0.1f); break;
                case BlockKind.CounterRow: Door(Look.Trim, -w / 3f, w / 3f, 0.12f, h - 0.38f); break;
                case BlockKind.KitchenSink: Door(Look.Trim, -w / 4f, w / 2f, 0.08f, 0.7f); break;
                case BlockKind.Dresser: Drawer(Look.Bark, 0f, w - 0.12f, h * 0.68f, h * 0.24f); break;
                case BlockKind.Nightstand: Drawer(Look.Bark, 0f, w - 0.12f, 0.34f, 0.16f); break;
                case BlockKind.FileCabinet: Drawer(Look.MetalSheet, 0f, w - 0.08f, h * 0.53f, h * 0.2f); break;
                case BlockKind.OfficeDesk: Drawer(Look.DarkMetal, -w / 2f + 0.22f, 0.34f, 0.48f, 0.18f); break;
                case BlockKind.ToolChest: Drawer(Look.CarRed, 0f, w - 0.12f, h * 0.6f, 0.14f); break;
                case BlockKind.Register: Drawer(Look.DarkMetal, w * 0.22f, 0.38f, 0.72f, 0.12f); break;
            }

            return model;

            void Door(Look look, float x, float wide, float bottom, float high)
            {
                model.Of(Look.Rubber).AddBox(x, bottom + 0.02f, front - 0.012f, wide - 0.07f, high - 0.04f, 0.012f);
                foreach (float y in new[] { 0.34f, 0.67f }) model.Of(Look.DarkMetal).AddBox(x, bottom + high * y, front - 0.022f, wide - 0.1f, 0.02f, 0.012f);
                model.Of(look).AddBox(x - wide / 2f + 0.02f, bottom, front - wide * 0.45f, 0.03f, high, wide * 0.9f);
            }

            void Drawer(Look look, float x, float wide, float bottom, float high)
            {
                const float pull = 0.26f;
                model.Of(look).AddBox(x, bottom, front - pull / 2f - 0.03f, wide, high, pull);
                model.Of(Look.Rubber).AddBox(x, bottom + high, front - pull / 2f - 0.02f, wide - 0.05f, 0.006f, pull - 0.05f);
                model.Of(Look.Trim).AddBox(x, bottom + high * 0.45f, front - pull - 0.045f, 0.12f, 0.025f, 0.03f);
            }
        }

        /// <summary>For "Search the ...".</summary>
        public static string NameOf(BlockKind kind)
        {
            switch (kind)
            {
                case BlockKind.Refrigerator: return "fridge";
                case BlockKind.KitchenSink: return "sink";
                case BlockKind.CounterRow: return "counter";
                case BlockKind.Vending: return "vending machine";
                case BlockKind.Basin: return "mirror cabinet";
                case BlockKind.BlanketChest: return "chest";
                case BlockKind.CoatRack: return "coats";
                case BlockKind.OfficeDesk: return "desk";
                case BlockKind.FileCabinet: return "files";
                case BlockKind.Register: return "cash register";
                case BlockKind.ToolChest: return "tools";
                case BlockKind.MetalRack:
                case BlockKind.ShopRack: return "shelf";
                case BlockKind.LockerRow: return "lockers";
                case BlockKind.GunRack: return "gun rack";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        /// <summary>Rugs, papers and stains, around their own middle on the floor.</summary>
        public static TownModel.Model OfDetail(in Block block, int seed)
        {
            var model = new TownModel.Model();
            const float low = 0.02f;
            float x = block.X, y = block.Bottom + low, z = block.Z;
            switch (block.Kind)
            {
                case BlockKind.Rug:
                    Look main = Cloths[seed % Cloths.Length], edge = seed % 2 == 0 ? Look.Goods : Look.Hydrant;
                    model.Of(edge).AddBox(x, y, z, block.Width, 0.008f, block.Depth);
                    model.Of(main).AddBox(x, y, z, block.Width - 0.3f, 0.014f, block.Depth - 0.3f);
                    model.Of(edge).AddBox(x, y, z, block.Width * 0.4f, 0.019f, block.Depth * 0.4f);
                    break;

                case BlockKind.Papers:
                    // Each a little higher than the last, or they flicker where they overlap.
                    for (int i = 0; i < 4; i++)
                    {
                        float dx = (MeshShape.Noise(seed + i) - 0.5f) * 1.1f, dz = (MeshShape.Noise(seed + i + 9) - 0.5f) * 1.1f;
                        model.Of(i == 3 ? Look.Cardboard : Look.Trim).AddBox(x + dx, y, z + dz, i % 2 == 0 ? 0.21f : 0.29f, 0.006f + i * 0.005f, i % 2 == 0 ? 0.29f : 0.21f);
                    }

                    break;

                default:
                    model.Of(Look.Blood).AddPatch(x, y, z, 0.35f + 0.35f * MeshShape.Noise(seed), seed);
                    model.Of(Look.Blood).AddPatch(x + 0.6f, y, z + 0.25f, 0.13f, seed + 1);
                    break;
            }

            return model;
        }
    }
}

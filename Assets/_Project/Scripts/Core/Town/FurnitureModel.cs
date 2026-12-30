using System;

namespace ProjectZ.TownPlan
{
    /// <summary>The shapes of furniture and of everything that can be searched.</summary>
    public static class FurnitureModel
    {
        private enum Storage
        {
            Crate,
            Cabinet,
            Drawers,
            Fridge,
            Locker,
            Chest,
            Carton
        }

        /// <summary>Small, normal or large. Larger ones take longer to search. Homes have few large ones.</summary>
        public static (float Width, float Height, float Depth) LootSize(Place place, Spot spot)
        {
            if (place == Place.MarketShelf) return (1.2f, 1.7f, 3f);
            bool isHome = place == Place.Home || place == Place.Apartment || place == Place.Motel;
            float chance = MeshShape.Noise((int)(spot.X * 53f + spot.Z * 17f + spot.Y)) - (isHome ? 0.25f : 0f);
            if (chance < 0.25f) return (0.7f, 0.6f, 0.6f);
            return chance < 0.65f ? (1f, 0.8f, 0.75f) : (TownLayout.LootWidth, 1.6f, TownLayout.LootDepth);
        }

        /// <summary>What is in it, by how it looks: nobody keeps wood in a fridge.</summary>
        public static Place HeldBy(Place place, Spot spot)
        {
            if (place == Place.MarketShelf) return place;
            (float _, float height, float _) = LootSize(place, spot);
            bool isHome = place == Place.Home || place == Place.Apartment || place == Place.Motel;
            switch (Pick(place, height).Item1)
            {
                case Storage.Fridge: return Place.Fridge;
                case Storage.Drawers: return isHome ? height < 0.7f ? Place.Drawers : Place.Closet : place;
                default: return place;
            }
        }

        /// <summary>Whether a box stands at a south wall, and so has its front in the north.</summary>
        public static bool FacesNorth(TownLayout layout, Spot spot)
        {
            return HasWall(-1f) && !HasWall(1f);

            bool HasWall(float side)
            {
                float z = spot.Z + side * (TownLayout.LootDepth / 2f + 0.6f);
                foreach (Block block in layout.Blocks)
                {
                    if (block.Kind != BlockKind.Wall || Math.Abs(block.Bottom - spot.Y) > 0.5f) continue;
                    if (Math.Abs(block.X - spot.X) < block.Width / 2f + 0.3f && Math.Abs(block.Z - z) < block.Depth / 2f + 0.6f) return true;
                }

                return false;
            }
        }

        /// <summary>
        /// A box to search. Its middle is at 0, 0, 0 and its front looks along negative z. An empty one
        /// stands open.
        /// </summary>
        public static TownModel.Model OfLoot(Place place, float width, float height, float depth, bool isOpen)
        {
            if (place == Place.MarketShelf) return TownModel.OfShelf(width, height, depth, !isOpen);
            (Storage storage, Look look) = Pick(place, height);
            var model = new TownModel.Model();
            float floor = -height / 2f;
            float front = -depth / 2f;
            switch (storage)
            {
                case Storage.Drawers:
                    int count = height > 0.7f ? 3 : 2;
                    model.Of(look).AddBox(0f, floor, 0.02f, width, height - 0.05f, depth - 0.04f);
                    model.Of(Look.Bark).AddBox(0f, floor + height - 0.05f, 0f, width + 0.04f, 0.05f, depth);
                    for (int i = 0; i < count; i++)
                    {
                        float tall = (height - 0.12f) / count;
                        // Pulled out by different amounts.
                        float pull = isOpen ? 0.12f + 0.14f * ((i + 1) % count) : 0f;
                        float y = floor + 0.04f + i * tall;
                        model.Of(look).AddBox(0f, y, front - pull / 2f, width - 0.1f, tall - 0.04f, 0.04f + pull);
                        if (isOpen) model.Of(Look.Rubber).AddBox(0f, y + tall - 0.045f, front - pull / 2f + 0.02f, width - 0.16f, 0.01f, pull);
                        model.Of(Look.Trim).AddBox(0f, y + tall * 0.45f, front - pull - 0.035f, 0.16f, 0.03f, 0.03f);
                    }

                    break;

                case Storage.Fridge:
                    model.Of(look).AddBox(0f, floor, 0.04f, width, height, depth - 0.08f);
                    float split = height * 0.68f;
                    Leaf(model, look, width, front, floor + 0.05f, split - 0.07f, isOpen);
                    Leaf(model, look, width, front, floor + split, height - split - 0.02f, false);
                    break;

                case Storage.Locker:
                    model.Of(look).AddBox(0f, floor, 0.03f, width, height, depth - 0.06f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float x = side * width / 4f;
                        if (isOpen && side < 0f)
                        {
                            model.Of(Look.Rubber).AddBox(x, floor + 0.05f, front + 0.03f, width / 2f - 0.06f, height - 0.1f, 0.02f);
                            model.Of(look).AddBox(-width / 2f + 0.02f, floor + 0.04f, front - width / 4f, 0.03f, height - 0.08f, width / 2f - 0.05f);
                            continue;
                        }

                        model.Of(look).AddBox(x, floor + 0.04f, front + 0.015f, width / 2f - 0.03f, height - 0.08f, 0.04f);
                        for (int i = 0; i < 3; i++)
                        {
                            model.Of(Look.Rubber).AddBox(x, floor + height - 0.24f + i * 0.05f, front - 0.008f, width * 0.25f, 0.015f, 0.01f);
                        }

                        model.Of(Look.DarkMetal).AddBox(x + width * 0.17f, floor + height * 0.48f, front - 0.02f, 0.03f, 0.12f, 0.03f);
                    }

                    break;

                case Storage.Crate:
                    // Slats with gaps, and the goods look out of it.
                    MeshShape slats = model.Of(look);
                    float rim = height * 0.78f;
                    model.Of(Look.Bark).AddBox(0f, floor, 0f, width - 0.08f, rim * 0.7f, depth - 0.08f);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = floor + 0.03f + i * rim / 3f;
                        foreach (float side in new[] { -1f, 1f })
                        {
                            slats.AddBox(0f, y, side * (depth / 2f - 0.02f), width, rim / 3f - 0.05f, 0.04f);
                            slats.AddBox(side * (width / 2f - 0.02f), y, 0f, 0.04f, rim / 3f - 0.05f, depth - 0.08f);
                        }
                    }

                    foreach (float side in new[] { -1f, 1f })
                    {
                        foreach (float end in new[] { -1f, 1f })
                        {
                            model.Of(Look.Bark).AddBox(side * (width / 2f - 0.03f), floor, end * (depth / 2f - 0.03f), 0.08f, rim, 0.08f);
                        }
                    }

                    if (isOpen) break;
                    for (int i = 0; i < 8; i++)
                    {
                        Look goods = i % 4 == 0 ? Look.CarRed : i % 4 == 1 ? Look.Goods : i % 4 == 2 ? Look.CarBlue : Look.Leaves;
                        float x = (i % 4 - 1.5f) * width * 0.21f, z = (i / 4 - 0.5f) * depth * 0.42f;
                        TownModel.AddGood(model, (i * 3 + 1) % 6, goods, i % 2 == 0 ? Look.Hydrant : Look.RoadLine, x, floor + rim * 0.7f, z, height * 0.4f);
                    }

                    break;

                case Storage.Cabinet:
                    model.Of(look).AddBox(0f, floor, 0.03f, width, height, depth - 0.06f);
                    model.Of(Look.DarkMetal).AddBox(0f, floor, 0f, width + 0.02f, 0.07f, depth);
                    model.Of(Look.DarkMetal).AddBox(0f, floor + height, 0.02f, width + 0.02f, 0.025f, depth);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float x = side * width * 0.24f;
                        bool isAway = isOpen && side < 0f;
                        // Behind glass, or an empty dark hole where the door stands open.
                        model.Of(isAway ? Look.Rubber : Look.Glass).AddBox(x, floor + height * 0.2f, front + 0.028f, width * 0.4f, height * 0.68f, 0.02f);
                        for (int i = 0; i < 3 && !isOpen; i++)
                        {
                            model.Of(i % 2 == 0 ? Look.CarBlue : Look.Goods).AddBox(x + (i - 1) * width * 0.12f, floor + height * 0.27f, front + 0.014f, width * 0.07f, height * 0.2f, 0.012f);
                            model.Of(i % 2 == 0 ? Look.Goods : Look.Hydrant).AddBox(x + (i - 1) * width * 0.12f, floor + height * 0.6f, front + 0.014f, width * 0.07f, height * 0.16f, 0.012f);
                        }

                        model.Of(look).AddBox(x, floor + height * 0.52f, front + 0.012f, width * 0.42f, height * 0.04f, 0.02f);
                        if (isAway) model.Of(look).AddBox(-width / 2f - 0.02f, floor + height * 0.16f, front - width * 0.2f, 0.03f, height * 0.76f, width * 0.42f);
                        model.Of(Look.DarkMetal).AddBox(side * width * 0.03f, floor + height * 0.45f, front, 0.025f, height * 0.16f, 0.03f);
                    }

                    AddCross(model, floor + height * 0.94f, front + 0.02f);
                    break;

                case Storage.Chest:
                    float lid = height * 0.24f;
                    model.Of(look).AddBox(0f, floor, 0f, width, height - lid, depth);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        model.Of(Look.DarkMetal).AddBox(side * width * 0.36f, floor, 0f, 0.05f, height - lid + 0.005f, depth + 0.02f);
                    }

                    if (isOpen)
                    {
                        model.Of(Look.Rubber).AddBox(0f, floor + height - lid, 0f, width - 0.1f, 0.012f, depth - 0.1f);
                        model.Of(look).AddBox(0f, floor + height - lid, depth / 2f, width, depth * 0.85f, 0.07f);
                    }
                    else
                    {
                        model.Of(look).AddBox(0f, floor + height - lid, 0f, width + 0.03f, lid, depth + 0.03f, (0.03f, 0.05f));
                        model.Of(Look.DarkMetal).AddBox(0f, floor + height - lid - 0.07f, front - 0.02f, 0.1f, 0.12f, 0.04f);
                    }

                    break;

                default:
                    model.Of(look).AddBox(0f, floor, 0f, width, height - 0.02f, depth);
                    if (isOpen)
                    {
                        model.Of(Look.Rubber).AddBox(0f, floor + height - 0.02f, 0f, width - 0.06f, 0.012f, depth - 0.06f);
                        model.Of(look).AddBox(0f, floor + height - 0.02f, front - 0.06f, width - 0.02f, 0.02f, 0.18f);
                        model.Of(look).AddBox(0f, floor + height - 0.02f, depth / 2f + 0.06f, width - 0.02f, 0.02f, 0.18f);
                    }
                    else
                    {
                        model.Of(Look.Trim).AddBox(0f, floor + height - 0.02f, 0f, 0.07f, 0.012f, depth + 0.012f);
                    }

                    break;
            }

            return model;
        }

        public static TownModel.Model OfFurniture(in Block block)
        {
            var model = new TownModel.Model();
            float x = block.X, z = block.Z, y = block.Bottom, w = block.Width, d = block.Depth;
            bool alongX = w >= d;
            float length = alongX ? w : d, wide = alongX ? d : w;
            int seed = (int)(x * 19f + z * 23f + y);
            switch (block.Kind)
            {
                case BlockKind.Bed:
                    Look cover = new[] { Look.CarRed, Look.SidingBlue, Look.SidingGreen, Look.Goods }[(int)(MeshShape.Noise(seed) * 3.99f)];
                    Part(Look.Bark, 0f, 0.12f, length, 0.16f, wide);
                    Part(Look.Trim, 0f, 0.28f, length - 0.08f, 0.2f, wide - 0.06f);
                    Part(cover, 0.22f, 0.3f, length - 0.52f, 0.21f, wide);
                    Part(Look.Bark, -length / 2f, 0f, 0.07f, 0.85f, wide);
                    int pillows = wide > 1.2f ? 2 : 1;
                    for (int i = 0; i < pillows; i++)
                    {
                        Part(Look.Plaster, -length / 2f + 0.28f, 0.48f, 0.36f, 0.1f, wide / pillows * 0.72f,
                            (i - (pillows - 1) / 2f) * wide / pillows);
                    }

                    break;

                case BlockKind.Sofa:
                    Look cloth = MeshShape.Noise(seed) < 0.5f ? Look.SidingGreen : Look.CarBlue;
                    Part(cloth, 0f, 0.08f, length, 0.34f, wide);
                    // The back stands at the nearer wall, which is the side away from the middle of the building.
                    Part(cloth, 0f, 0.42f, length, 0.4f, 0.24f, (block.IsGable ? 1f : -1f) * (wide / 2f - 0.12f));
                    foreach (float side in new[] { -1f, 1f }) Part(cloth, side * (length / 2f - 0.1f), 0.42f, 0.2f, 0.18f, wide);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Part(Look.Plaster, side * length * 0.2f, 0.42f, length * 0.36f, 0.06f, wide - 0.32f, (block.IsGable ? -1f : 1f) * 0.1f);
                    }

                    break;

                case BlockKind.Table:
                case BlockKind.Desk:
                    Part(Look.Bark, 0f, 0.71f, length, 0.05f, wide);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        foreach (float end in new[] { -1f, 1f })
                        {
                            Part(Look.Bark, end * (length / 2f - 0.07f), 0f, 0.07f, 0.71f, 0.07f, side * (wide / 2f - 0.07f));
                        }
                    }

                    if (block.Kind == BlockKind.Desk) Part(Look.Planks, length * 0.3f, 0.35f, length * 0.32f, 0.36f, wide - 0.08f);
                    // Things that were left behind.
                    if (MeshShape.Noise(seed + 1) < 0.7f) Part(Look.Trim, -length * 0.2f, 0.76f, 0.24f, 0.015f, 0.18f, wide * 0.1f);
                    if (MeshShape.Noise(seed + 2) < 0.6f) Part(Look.CarRed, length * 0.12f, 0.76f, 0.08f, 0.11f, 0.08f, -wide * 0.18f);
                    if (block.Kind == BlockKind.Desk && MeshShape.Noise(seed + 3) < 0.5f)
                    {
                        Part(Look.DarkMetal, -length * 0.05f, 0.76f, 0.44f, 0.3f, 0.05f, wide * 0.22f);
                    }

                    break;

                case BlockKind.Counter:
                    Part(Look.SidingWhite, 0f, 0f, length, 0.88f, wide - 0.05f);
                    Part(Look.DarkMetal, 0f, 0.88f, length + 0.03f, 0.05f, wide);
                    for (float at = -length / 2f + 0.3f; at < length / 2f; at += 0.6f)
                    {
                        Part(Look.Trim, at + 0.2f, 0.55f, 0.03f, 0.14f, wide);
                    }

                    if (length > 1.8f) Part(Look.Trim, -length * 0.22f, 0.925f, 0.5f, 0.01f, wide * 0.6f);
                    break;

                case BlockKind.Hay:
                    Part(Look.LeavesDry, 0f, 0f, length, 0.88f, wide);
                    foreach (float side in new[] { -0.28f, 0.28f }) Part(Look.Bark, side * length, 0f, 0.05f, 0.9f, wide + 0.02f);
                    break;

                default: throw new ArgumentOutOfRangeException(nameof(block), block.Kind, null);
            }

            return model;

            void Part(Look look, float along, float bottom, float size, float height, float deep, float across = 0f)
            {
                if (alongX) model.Of(look).AddBox(x + along, y + bottom, z + across, size, height, deep);
                else model.Of(look).AddBox(x + across, y + bottom, z + along, deep, height, size);
            }
        }

        private static void Leaf(TownModel.Model model, Look look, float width, float front, float bottom, float height, bool isOpen)
        {
            if (!isOpen)
            {
                model.Of(look).AddBox(0f, bottom, front + 0.02f, width - 0.02f, height, 0.05f);
                model.Of(Look.DarkMetal).AddBox(width * 0.4f, bottom + height * 0.3f, front - 0.025f, 0.03f, height * 0.4f, 0.035f);
                return;
            }

            model.Of(Look.Rubber).AddBox(0f, bottom, front + 0.045f, width - 0.1f, height, 0.01f);
            for (int i = 1; i < 3; i++) model.Of(Look.DarkMetal).AddBox(0f, bottom + height * i / 3f, front + 0.03f, width - 0.12f, 0.02f, 0.03f);
            model.Of(look).AddBox(-width / 2f + 0.03f, bottom, front - width / 2f + 0.05f, 0.05f, height, width - 0.05f);
        }

        private static void AddCross(TownModel.Model model, float y, float z)
        {
            model.Of(Look.Hydrant).AddBox(0f, y - 0.03f, z, 0.24f, 0.07f, 0.012f);
            model.Of(Look.Hydrant).AddBox(0f, y - 0.115f, z, 0.07f, 0.24f, 0.012f);
        }

        private static (Storage, Look) Pick(Place place, float height)
        {
            bool isSmall = height < 0.7f, isLarge = height > 1f;
            switch (place)
            {
                case Place.Home:
                case Place.Apartment:
                case Place.Motel:
                    return isLarge ? (Storage.Fridge, Look.Trim) : (Storage.Drawers, isSmall ? Look.Planks : Look.BarnRed);
                case Place.Market:
                case Place.GasStation:
                case Place.Diner:
                    return isLarge ? (Storage.Fridge, Look.Trim) : isSmall ? (Storage.Carton, Look.Cardboard) : (Storage.Crate, Look.Planks);
                case Place.Clinic:
                case Place.Hospital:
                    return isLarge ? (Storage.Locker, Look.CarBlue) : (Storage.Cabinet, Look.Trim);
                case Place.School:
                    return isLarge ? (Storage.Locker, Look.CarBlue) : isSmall ? (Storage.Carton, Look.Cardboard) : (Storage.Drawers, Look.Planks);
                case Place.Police:
                case Place.Checkpoint:
                case Place.Camp:
                case Place.Military:
                    return isLarge ? (Storage.Locker, Look.MetalSheet) : (Storage.Chest, Look.SidingGreen);
                default:
                    return isSmall ? (Storage.Carton, Look.Cardboard) : (Storage.Chest, Look.Planks);
            }
        }
    }
}

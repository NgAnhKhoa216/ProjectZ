using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>What a surface looks like. Each one is a material.</summary>
    public enum Look
    {
        None,
        Grass,
        Dirt,
        Asphalt,
        AsphaltWorn,
        Sidewalk,
        RoadLine,
        BrickRed,
        BrickTan,
        SidingWhite,
        SidingGreen,
        SidingBlue,
        BarnRed,
        Concrete,
        Plaster,
        ShinglesBrown,
        ShinglesDark,
        RoofTar,
        MetalSheet,
        FloorWood,
        FloorTile,
        Planks,
        Trim,
        DarkMetal,
        Rubber,
        Glass,
        Bark,
        Leaves,
        LeavesDry,
        CarRed,
        CarBlue,
        CarWhite,
        CarRust,
        Hydrant,
        Goods,
        Signs,
        WindowGlass,
        Cardboard,
        ArmyGreen,
        BirchBark,
        DeadWood,
        LeavesLight,
        LeavesGold,
        Needles,
        Stone,
        GrassBlade,
        GrassDry,
        Flower,
        Water,
        Sand,
        Blood,
        SidingYellow,
        SidingRose,
        SidingGrey,
        SidingNavy,
        BrickDark,
        BrickPainted,
        Cream,
        Terracotta,
        Logs,
        ShinglesRed,
        ShinglesGreen,
        ShinglesBlue,
        Tiles
    }

    /// <summary>Turns the town plan into shapes. Only looks: what is solid comes from the plan itself.</summary>
    public static class TownModel
    {
        private const float WallThickness = 0.3f;
        private const float DoorHeight = 2.3f;

        // A canopy over pumps is a little higher than the roof of a house.
        private const float WallHeightOfOneFloor = 3.1f;
        private const float RoadHalf = Road.Half;
        private const float SidewalkWidth = Road.SidewalkWidth;

        /// <summary>Bushes and stones are cut into this many parts, so that only the near ones are drawn.</summary>
        public const int NatureColumns = 12, NatureRows = 16;

        /// <summary>Rows of the texture with shop signs, from the top.</summary>
        public static readonly string[] SignNames =
        {
            "MARKET", "CLINIC", "POLICE", "SCHOOL", "FUEL", "STORAGE", "APARTMENTS", "MOTEL",
            "HOSPITAL", "FACTORY", "GARAGE", "DINER", "PHARMACY", "MALL", "PRISON", "POWER PLANT", "AUTO SHOP", "CAR WASH", "ARMY BASE"
        };

        // Thin layers on the ground, so that they do not flicker.
        private const float PatchY = 0.008f;
        private const float YardY = 0.0105f;
        private const float YardLineY = 0.0125f;
        private const float FloorY = 0.015f;
        private const float RoadY = 0.02f;
        private const float WornY = 0.026f;
        private const float LineY = 0.032f;
        private const float SidewalkY = 0.04f;

        /// <summary>Shapes that belong together, by look.</summary>
        public sealed class Model : Dictionary<Look, MeshShape>
        {
            public MeshShape Of(Look look)
            {
                if (!TryGetValue(look, out MeshShape shape)) Add(look, shape = new MeshShape());
                return shape;
            }
        }

        public static Model OfBlock(in Block block)
        {
            if (ThingModel.Knows(block.Kind)) return Placed(block);
            var model = new Model();
            int seed = (int)(block.X * 37f + block.Z * 91f);
            switch (block.Kind)
            {
                case BlockKind.Wall: AddWall(model, block); break;
                case BlockKind.Car: AddCar(model, block, seed); break;
                case BlockKind.Tree:
                    return TreeModel.Of(TreeModel.SpeciesAt(block.X, block.Z), TreeModel.VariantAt(block.X, block.Z), block.X, block.Z);
                case BlockKind.Shelf: AddShelf(model, block, seed); break;
                case BlockKind.Crate: AddCrate(model, block); break;
                case BlockKind.Barrier: AddBarrier(model, block); break;
                case BlockKind.Fence: AddFence(model, block); break;
                case BlockKind.Lamp: AddLamp(model, block); break;
                case BlockKind.Bin: AddBin(model, block); break;
                case BlockKind.Bed:
                case BlockKind.Sofa:
                case BlockKind.Table:
                case BlockKind.Desk:
                case BlockKind.Counter:
                case BlockKind.Hay: return FurnitureModel.OfFurniture(block);
                case BlockKind.Rug:
                case BlockKind.Papers:
                case BlockKind.Stain: return ThingModel.OfDetail(block, Math.Abs(seed));
                case BlockKind.Vent: AddVent(model, block.X, block.Bottom, block.Z, block.Width, block.Height, block.Depth); break;
                case BlockKind.Grave:
                    Box(model.Of(Look.Concrete), block);
                    model.Of(Look.Dirt).AddFlat(block.X, PatchY, block.Z - 1f, 0.9f, 1.8f);
                    break;
                case BlockKind.Hydrant:
                    model.Of(Look.Hydrant).AddCylinder(block.X, block.Height / 2f, block.Z, block.Width / 2f, block.Height, 1);
                    break;
                default:
                    Box(model.Of(block.Bottom > 0f ? Look.Planks : Look.Concrete), block);
                    break;
            }

            return model;
        }

        public static Model OfRoof(in Block roof)
        {
            var model = new Model();
            float top = roof.Height + TownLayout.RoofThickness;
            model.Of(roof.IsGable ? Look.Planks : roof.Look).AddBox(
                roof.X, roof.Height, roof.Z, roof.Width, TownLayout.RoofThickness, roof.Depth);
            if (roof.IsGable) RoofModel.AddSlopes(model, roof, top);
            else AddRoofEdge(model, roof, top);
            if (!roof.IsGable && roof.Width * roof.Depth > 60f) AddRoofThings(model, roof, top);
            RoofModel.AddFront(model, roof, top);
            return model;
        }

        /// <summary>Skylights and a worn patch, flat enough to walk over.</summary>
        private static void AddRoofThings(Model model, in Block roof, float top)
        {
            int seed = (int)Math.Abs(roof.X * 13f + roof.Z * 29f), count = 1 + (int)(roof.Width * roof.Depth / 150f);
            bool alongX = roof.Width >= roof.Depth;
            for (int i = 0; i < count; i++)
            {
                float along = ((i + 0.5f) / count - 0.5f) * 0.84f, across = i % 2 == 0 ? 0.24f : -0.26f;
                float x = roof.X + roof.Width * (alongX ? along : across), z = roof.Z + roof.Depth * (alongX ? across : along);
                if (MeshShape.Noise(seed + i) < 0.45f)
                {
                    model.Of(Look.AsphaltWorn).AddFlat(x, top + 0.008f, z, 2.4f + 2f * MeshShape.Noise(seed + i + 40), 1.8f + 1.4f * MeshShape.Noise(seed + i + 50));
                    continue;
                }

                model.Of(Look.MetalSheet).AddBox(x, top, z, 2.3f, 0.14f, 1.3f);
                model.Of(Look.Glass).AddBox(x, top + 0.14f, z, 2.1f, 0.02f, 1.1f);
                model.Of(Look.MetalSheet).AddBox(x, top + 0.16f, z, 0.07f, 0.015f, 1.1f);
            }
        }

        /// <summary>A box with a fan on it, and a pipe that leads into the roof.</summary>
        private static void AddVent(Model model, float x, float y, float z, float width, float height, float depth)
        {
            float fan = Math.Min(width, depth) * 0.36f;
            model.Of(Look.MetalSheet).AddBox(x, y, z, width, height, depth);
            model.Of(Look.DarkMetal).AddCylinder(x, y + height + 0.02f, z, fan, 0.05f, 1, 12);
            model.Of(Look.Rubber).AddCylinder(x, y + height + 0.035f, z, fan * 0.84f, 0.05f, 1, 12);
            model.Of(Look.MetalSheet).AddBox(x, y + height + 0.06f, z, fan * 1.6f, 0.012f, 0.1f);
            for (int i = 0; i < 4; i++) model.Of(Look.DarkMetal).AddBox(x, y + height * (0.2f + 0.17f * i), z - depth / 2f - 0.01f, width * 0.8f, 0.05f, 0.03f);
        }

        /// <param name="pieces">Of the floor.</param>
        /// <param name="details">Everything flat in the town, of which it takes what lies on this floor.</param>
        public static Model OfFloor(IEnumerable<Block> pieces, IEnumerable<Block> details)
        {
            var model = new Model();
            foreach (Block piece in pieces) Box(model.Of(Look.FloorWood), piece);
            Block[] floor = pieces.ToArray();
            foreach (Block detail in details)
            {
                if (floor.Any(piece => Math.Abs(piece.Bottom + piece.Height - detail.Bottom) < 0.05f && Math.Abs(piece.X - detail.X) < piece.Width / 2f
                    && Math.Abs(piece.Z - detail.Z) < piece.Depth / 2f)) AddTo(model, OfBlock(detail));
            }

            return model;
        }

        /// <summary>Everything that snow lies on: the ground outside, a little higher, so that it does not flicker.</summary>
        public static MeshShape SnowOnGround(Model streets)
        {
            var snow = new MeshShape();
            foreach (Look look in new[] { Look.Grass, Look.Dirt, Look.Asphalt, Look.AsphaltWorn, Look.Sidewalk, Look.Sand })
            {
                // Below the floors of the houses, which stay clean.
                if (streets.TryGetValue(look, out MeshShape shape)) AddSnow(snow, shape, 0.004f);
            }

            return snow;
        }

        /// <summary>A layer on all sides of a roof or tree that look up.</summary>
        public static MeshShape SnowOnTop(Model model)
        {
            var snow = new MeshShape();
            foreach (MeshShape shape in model.Values) AddSnow(snow, shape, 0.03f);
            return snow;
        }

        private static void AddSnow(MeshShape snow, MeshShape shape, float lift)
        {
            const float flattest = 0.35f;
            for (int i = 0; i < shape.Triangles.Count; i += 3)
            {
                int a = shape.Triangles[i] * 3, b = shape.Triangles[i + 1] * 3, c = shape.Triangles[i + 2] * 3;
                List<float> at = shape.Positions;
                float ux = at[b] - at[a], uy = at[b + 1] - at[a + 1], uz = at[b + 2] - at[a + 2];
                float vx = at[c] - at[a], vy = at[c + 1] - at[a + 1], vz = at[c + 2] - at[a + 2];
                float x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx;
                if (y <= flattest * Math.Sqrt(x * x + y * y + z * z)) continue;
                foreach (int corner in new[] { a, b, c })
                {
                    snow.Triangles.Add(snow.Positions.Count / 3);
                    snow.Positions.AddRange(new[] { at[corner], at[corner + 1] + lift, at[corner + 2] });
                    snow.Uvs.AddRange(new[] { at[corner], at[corner + 2] });
                }
            }
        }

        private static void AddTo(Model model, Model other)
        {
            foreach (KeyValuePair<Look, MeshShape> part in other)
            {
                MeshShape shape = model.Of(part.Key);
                int first = shape.Positions.Count / 3;
                shape.Positions.AddRange(part.Value.Positions);
                shape.Uvs.AddRange(part.Value.Uvs);
                foreach (int corner in part.Value.Triangles) shape.Triangles.Add(corner + first);
            }
        }

        /// <summary>A piece of furniture where it stands, turned. The game shares one shape and turns that instead.</summary>
        private static Model Placed(in Block block)
        {
            bool isTurned = block.Turn % 2 == 1;
            Model model = ThingModel.Of(block.Kind, isTurned ? block.Depth : block.Width, isTurned ? block.Width : block.Depth, block.Height,
                ThingModel.VariantAt(block.X, block.Z));
            (int cos, int sin) = block.Turn == 0 ? (1, 0) : block.Turn == 1 ? (0, 1) : block.Turn == 2 ? (-1, 0) : (0, -1);
            foreach (MeshShape shape in model.Values)
            {
                for (int i = 0; i < shape.Positions.Count; i += 3)
                {
                    float x = shape.Positions[i], z = shape.Positions[i + 2];
                    shape.Positions[i] = block.X + x * cos + z * sin;
                    shape.Positions[i + 1] += block.Bottom;
                    shape.Positions[i + 2] = block.Z - x * sin + z * cos;
                }
            }

            return model;
        }

        /// <summary>What is left of it: teeth in the frame, and pieces on the floor on both sides.</summary>
        public static Model OfBrokenPane(float width, int seed)
        {
            const float height = TownLayout.PaneHeight;
            var model = new Model();
            MeshShape glass = model.Of(Look.WindowGlass);
            int teeth = (int)(width * 5f);
            for (int i = 0; i < teeth; i++)
            {
                float x = ((i + 0.5f) / teeth - 0.5f) * (width - 0.12f);
                // Low on the sill, where people climb, and longer above.
                Tooth(x, -height / 2f, 0.04f + 0.1f * MeshShape.Noise(seed + i));
                Tooth(x, height / 2f, -0.08f - 0.4f * MeshShape.Noise(seed + i + 50) * MeshShape.Noise(seed + i + 90));
            }

            float floor = -height / 2f - TownLayout.SillHeight + 0.05f;
            for (int i = 0; i < width * 7f; i++)
            {
                float x = (MeshShape.Noise(seed + i + 200) - 0.5f) * width;
                float z = (0.25f + 0.7f * MeshShape.Noise(seed + i + 300)) * (i % 2 == 0 ? 1f : -1f);
                float size = 0.04f + 0.08f * MeshShape.Noise(seed + i + 400);
                float turn = MeshShape.Noise(seed + i + 500) * 6.28f;
                float dx = (float)Math.Sin(turn) * size, dz = (float)Math.Cos(turn) * size;
                glass.AddFace((0f, 1f, 0f), (x + dx, floor, z + dz), (x - dz, floor, z + dx * 0.6f), (x - dx * 0.7f, floor, z - dz));
            }

            return model;

            void Tooth(float x, float y, float length)
            {
                float half = width / teeth * 0.5f;
                float lean = (MeshShape.Noise(seed + (int)(x * 40f)) - 0.5f) * half;
                foreach (float side in new[] { -1f, 1f })
                {
                    glass.AddFace((0f, 0f, side), (x - half, y, 0f), (x + half, y, 0f), (x + lean, y + length, 0f));
                }
            }
        }

        /// <summary>Roads, floors and signs of the whole town, which nobody bumps into. Flat, without the grass: see Draping.</summary>
        public static Model OfStreets(TownLayout layout)
        {
            var model = new Model();
            AddLand(model, layout);
            AddRoads(model);
            foreach (Block detail in layout.Details) if (detail.Bottom < 0.1f) AddTo(model, OfBlock(detail));

            foreach (Block building in layout.Roofs.Concat(layout.WalkableRoofs))
            {
                // Below a deck there is only earth.
                if (building.Look == Look.Planks || building.Height > WallHeightOfOneFloor && building.Height < WallHeightOfOneFloor + 1f) continue;
                bool isHome = building.IsGable && building.Look != Look.MetalSheet;
                model.Of(isHome ? Look.FloorWood : Look.FloorTile)
                    .AddFlat(building.X, FloorY, building.Z, building.Width - 0.02f, building.Depth - 0.02f);
            }

            foreach (Block yard in layout.Paved) model.Of(yard.Look).AddFlat(yard.X, yard.Look == Look.RoadLine ? YardLineY : YardY, yard.Z, yard.Width, yard.Depth);
            foreach (Doorway door in layout.Doors)
            {
                int seed = (int)(door.X * 13f + door.Z * 7f);
                model.Of(Look.Dirt).AddPatch(door.X, PatchY, door.Z, 2.6f, seed);
            }

            foreach ((int name, float x, float z, bool facesSouth) in layout.SignBoards) AddSign(model, name, x, z, facesSouth);
            return model;
        }

        /// <summary>Dirt, bushes, stones and fallen trunks of one part of the town. Grass is drawn by GrassField.</summary>
        /// <param name="layout">The town.</param>
        /// <param name="part">From 0 to NatureColumns * NatureRows - 1.</param>
        public static Model OfNature(TownLayout layout, int part)
        {
            const float size = TownLand.HalfWidth * 2f / NatureColumns;
            var model = new Model();
            float west = part % NatureColumns * size - TownLand.HalfWidth;
            float south = part / NatureColumns * size - TownLand.HalfDepth;
            AddNature(model, layout, layout.Roofs.Concat(layout.WalkableRoofs).ToArray(), west, south, size, part * 100000);
            return model;
        }

        private static void Box(MeshShape shape, in Block block) =>
            shape.AddBox(block.X, block.Bottom, block.Z, block.Width, block.Height, block.Depth);

        private static void AddWall(Model model, in Block block)
        {
            Box(model.Of(block.Look == Look.None ? Look.Plaster : block.Look), block);
            bool alongX = block.Width > block.Depth;
            float length = alongX ? block.Width : block.Depth;
            bool isWindow = Math.Abs(block.Height - TownLayout.SillHeight) < 0.01f;
            bool isDoor = block.Height < 0.8f;
            if (!isWindow && !isDoor)
            {
                // Only outer walls have a look of their own.
                if (block.Look != Look.None) AddBoardedWindows(model, block, alongX, length);
                WallModel.AddTrim(model, block, alongX, length);
                return;
            }

            // Around the opening, a little thicker than the wall.
            float low = isWindow ? block.Bottom + block.Height : block.Bottom - DoorHeight;
            float high = isWindow ? low + TownLayout.WallHeight - TownLayout.SillHeight : block.Bottom;
            const float wide = 0.12f;
            float x = block.X, z = block.Z;
            MeshShape trim = model.Of(Look.Trim);
            Bar(-length / 2f, low, wide, high - low);
            Bar(length / 2f, low, wide, high - low);
            Bar(0f, high - (isWindow ? wide : 0f), length + wide, wide);
            if (isWindow) Bar(0f, low - 0.04f, length + wide * 2f, 0.07f, 0.16f);
            if (isWindow) WallModel.AddShutters(model, block, alongX, length, low, high);

            void Bar(float along, float bottom, float size, float height, float extra = 0.08f)
            {
                float thick = WallThickness + extra;
                if (alongX) trim.AddBox(x + along, bottom, z, size, height, thick);
                else trim.AddBox(x, bottom, z + along, thick, height, size);
            }
        }

        internal const float BoardedWidth = 1.3f;

        /// <summary>Where they are along an outer wall of some length, from its middle.</summary>
        internal static IEnumerable<float> BoardedWindows(float length)
        {
            const float spacing = 4.4f;
            int count = (int)(length / spacing);
            for (int i = 0; i < count; i++) yield return (i - (count - 1) / 2f) * length / count;
        }

        /// <summary>Closed windows that break up long walls. The boards say that nobody gets through.</summary>
        private static void AddBoardedWindows(Model model, in Block block, bool alongX, float length)
        {
            const float width = BoardedWidth;
            const float height = 1.25f;
            const float thick = WallThickness + 0.06f;
            float x = block.X, z = block.Z;
            float bottom = block.Bottom + 1.05f;
            foreach (float middle in BoardedWindows(length))
            {
                int seed = (int)(x * 11f + z * 5f + middle * 3f);
                Piece(Look.Glass, middle, bottom, width, height, thick);
                Piece(Look.Trim, middle - width / 2f, bottom, 0.1f, height, thick + 0.04f);
                Piece(Look.Trim, middle + width / 2f, bottom, 0.1f, height, thick + 0.04f);
                Piece(Look.Trim, middle, bottom - 0.1f, width + 0.2f, 0.1f, thick + 0.1f);
                Piece(Look.Trim, middle, bottom + height, width + 0.2f, 0.1f, thick + 0.04f);
                for (int board = 0; board < 3; board++)
                {
                    if (MeshShape.Noise(seed + board) < 0.2f) continue;
                    Piece(Look.Planks, middle, bottom + 0.1f + board * 0.4f, width + 0.16f, 0.2f, thick + 0.12f);
                }
            }

            void Piece(Look look, float along, float low, float size, float high, float deep)
            {
                if (alongX) model.Of(look).AddBox(x + along, low, z, size, high, deep);
                else model.Of(look).AddBox(x, low, z + along, deep, high, size);
            }
        }

        private static void AddRoofEdge(Model model, in Block roof, float top)
        {
            // Only at the sides away from the stairs would look odd, so the edge is low enough to step over.
            const float edge = 0.12f;
            const float wide = 0.25f;
            MeshShape trim = model.Of(roof.WallLook == Look.None ? Look.Concrete : roof.WallLook);
            foreach (float side in new[] { -1f, 1f })
            {
                trim.AddBox(roof.X, top, roof.Z + side * (roof.Depth - wide) / 2f, roof.Width, edge, wide);
                trim.AddBox(roof.X + side * (roof.Width - wide) / 2f, top, roof.Z, wide, edge, roof.Depth - wide * 2f);
            }
        }

        private static void AddCar(Model model, in Block block, int seed)
        {
            bool alongX = block.Width > block.Depth;
            Look paint = block.Look != Look.None ? block.Look : new[] { Look.CarRed, Look.CarBlue, Look.CarWhite, Look.CarRust }[
                (int)(MeshShape.Noise(seed) * 3.99f)];
            foreach (KeyValuePair<Look, MeshShape> part in VehicleModel.Abandoned(paint, Math.Abs(seed))) model.Of(part.Key).AddShape(part.Value, block.X, block.Z, alongX);
        }

        /// <summary>One around its own middle, with or without goods.</summary>
        public static Model OfShelf(float width, float height, float depth, bool isFull)
        {
            var model = new Model();
            AddShelf(model, new Block(BlockKind.Shelf, 0f, 0f, width, depth, height, -height / 2f), 7, 1f);
            if (!isFull) return model;
            // Rows on every board, also on top, which is what the camera sees most of.
            var goods = new[] { Look.CarRed, Look.Goods, Look.CarBlue, Look.Leaves, Look.Cardboard, Look.CarWhite, Look.Hydrant };
            const float step = 0.27f;
            int columns = (int)((depth - 0.2f) / step);
            for (int i = 0; i < 4 * 2 * columns; i++)
            {
                if (MeshShape.Noise(i * 3 + 11) < 0.16f) continue;
                int board = i / (2 * columns);
                float z = (i % columns - (columns - 1) / 2f) * step;
                float x = (i / columns % 2 == 0 ? 1f : -1f) * width * 0.27f;
                float tall = 0.17f + 0.17f * MeshShape.Noise(i * 7);
                float bottom = -height / 2f + board * (height - 0.05f) / 3f + 0.05f;
                // The same thing stands next to itself a few times.
                int same = i / 3 + board * 2;
                AddGood(model, same % GoodKinds, goods[same * 5 % goods.Length], goods[(same * 5 + 3) % goods.Length], x, bottom, z, tall);
            }

            return model;
        }

        public const int GoodKinds = 7;

        /// <summary>Something to buy: a can, bottle, box, carton, bag, jar or parcel. Labels look to both long sides.</summary>
        public static void AddGood(Model model, int kind, Look look, Look second, float x, float y, float z, float tall)
        {
            const float r = 0.085f;
            MeshShape main = model.Of(look), label = model.Of(second), trim = model.Of(Look.Trim);
            switch (kind)
            {
                case 0:
                    // Two cans on top of each other, with rims.
                    for (int i = 0; i < 2; i++)
                    {
                        float at = y + i * 0.135f;
                        trim.AddCylinder(x, at + 0.065f, z, r, 0.13f, 1, 10);
                        main.AddCylinder(x, at + 0.065f, z, r * 1.03f, 0.095f, 1, 10);
                        label.AddCylinder(x, at + 0.065f, z, r * 1.05f, 0.03f, 1, 10);
                    }

                    break;
                case 1:
                    main.AddCylinder(x, y + tall * 0.3f, z, r * 0.8f, tall * 0.6f, 1);
                    trim.AddCylinder(x, y + tall * 0.3f, z, r * 0.83f, tall * 0.26f, 1);
                    main.AddBox(x, y + tall * 0.6f, z, r * 1.3f, tall * 0.18f, r * 1.3f, (r * 0.4f, r * 0.4f));
                    main.AddCylinder(x, y + tall * 0.87f, z, r * 0.27f, tall * 0.2f, 1, 6);
                    label.AddCylinder(x, y + tall, z, r * 0.33f, tall * 0.09f, 1, 6);
                    break;
                case 2:
                    main.AddBox(x, y, z, 0.1f, tall * 1.15f, 0.21f);
                    trim.AddBox(x, y + tall * 0.62f, z, 0.106f, tall * 0.3f, 0.17f);
                    label.AddBox(x, y + tall * 0.14f, z, 0.106f, tall * 0.3f, 0.12f);
                    break;
                case 3:
                    trim.AddBox(x, y, z, 0.15f, tall * 0.75f, 0.15f);
                    main.AddBox(x, y + tall * 0.18f, z, 0.155f, tall * 0.3f, 0.155f);
                    trim.AddBox(x, y + tall * 0.75f, z, 0.15f, tall * 0.25f, 0.15f, (0.07f, 0f));
                    label.AddBox(x, y + tall, z, 0.018f, tall * 0.1f, 0.15f);
                    break;
                case 4:
                    // A full bag, thin at both ends.
                    main.AddBox(x, y, z, 0.06f, tall * 0.5f, 0.17f, (-0.045f, -0.025f));
                    main.AddBox(x, y + tall * 0.5f, z, 0.15f, tall * 0.5f, 0.22f, (0.06f, 0.025f));
                    label.AddBox(x, y + tall * 0.36f, z, 0.158f, tall * 0.26f, 0.13f);
                    trim.AddBox(x, y + tall, z, 0.02f, tall * 0.08f, 0.17f);
                    break;
                case 5:
                    main.AddCylinder(x, y + tall * 0.36f, z, r, tall * 0.72f, 1, 10);
                    trim.AddCylinder(x, y + tall * 0.36f, z, r * 1.03f, tall * 0.34f, 1, 10);
                    label.AddCylinder(x, y + tall * 0.79f, z, r * 0.88f, tall * 0.13f, 1, 10);
                    break;
                default:
                    model.Of(Look.Cardboard).AddBox(x, y, z, 0.24f, tall * 0.9f, 0.23f);
                    trim.AddBox(x, y + tall * 0.9f, z, 0.245f, 0.006f, 0.05f);
                    main.AddBox(x, y + tall * 0.3f, z, 0.246f, tall * 0.28f, 0.12f);
                    break;
            }
        }

        /// <param name="gaps">How much of it is sold out, from 0 to 1.</param>
        private static void AddShelf(Model model, in Block block, int seed, float gaps = 0.45f)
        {
            const int boards = 4;
            bool alongX = block.Width > block.Depth;
            MeshShape metal = model.Of(Look.DarkMetal);
            float length = alongX ? block.Width : block.Depth;
            for (int i = 0; i < boards; i++)
            {
                metal.AddBox(block.X, block.Bottom + i * (block.Height - 0.05f) / (boards - 1), block.Z, block.Width, 0.05f, block.Depth);
            }

            metal.AddBox(block.X, block.Bottom, block.Z, alongX ? block.Width : 0.06f, block.Height, alongX ? 0.06f : block.Depth);
            // What is left of the goods.
            for (int i = 0; i < length * 5f; i++)
            {
                if (MeshShape.Noise(seed + i * 3) < gaps) continue;
                float along = (MeshShape.Noise(seed + i * 7) - 0.5f) * (length - 0.4f);
                float across = i % 2 == 0 ? 0.32f : -0.32f;
                float bottom = block.Bottom + i % (boards - 1) * (block.Height - 0.05f) / (boards - 1) + 0.05f;
                float height = 0.14f + 0.2f * MeshShape.Noise(seed + i * 11);
                Look look = i % 5 == 0 ? Look.CarBlue : i % 3 == 0 ? Look.CarRed : Look.Goods;
                AddGood(model, i / 2 % GoodKinds, look, i % 4 == 0 ? Look.Leaves : Look.Hydrant, block.X + (alongX ? along : across), bottom,
                    block.Z + (alongX ? across : along), height);
            }
        }

        private static void AddCrate(Model model, in Block block)
        {
            const float edge = 0.12f;
            model.Of(Look.Planks).AddBox(block.X, 0f, block.Z, block.Width - 0.06f, block.Height - 0.03f, block.Depth - 0.06f);
            MeshShape frame = model.Of(Look.Bark);
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float end in new[] { -1f, 1f })
                {
                    frame.AddBox(block.X + side * (block.Width - edge) / 2f, 0f, block.Z + end * (block.Depth - edge) / 2f,
                        edge, block.Height, edge);
                }

                foreach (float bottom in new[] { 0f, block.Height - edge })
                {
                    frame.AddBox(block.X, bottom, block.Z + side * (block.Depth - edge) / 2f, block.Width, edge, edge);
                    frame.AddBox(block.X + side * (block.Width - edge) / 2f, bottom, block.Z, edge, edge, block.Depth);
                }
            }
        }

        private static void AddBarrier(Model model, in Block block)
        {
            // Concrete, wide at the foot.
            bool alongX = block.Width > block.Depth;
            model.Of(Look.Concrete).AddBox(block.X, 0f, block.Z, block.Width, block.Height * 0.35f, block.Depth,
                alongX ? (0f, 0.16f) : (0.16f, 0f));
            model.Of(Look.Concrete).AddBox(block.X, block.Height * 0.35f, block.Z,
                block.Width - (alongX ? 0f : 0.32f), block.Height * 0.65f, block.Depth - (alongX ? 0.32f : 0f));
            model.Of(Look.RoadLine).AddBox(block.X, block.Height * 0.62f, block.Z,
                block.Width - (alongX ? 0.3f : 0.3f), 0.14f, block.Depth - (alongX ? 0.3f : 0.3f));
        }

        private static void AddFence(Model model, in Block block)
        {
            bool alongX = block.Width > block.Depth;
            float length = alongX ? block.Width : block.Depth;
            bool isLow = block.Height < 2f;
            float x = block.X, z = block.Z;
            int posts = (int)Math.Ceiling(length / 2.4f);
            if (block.Height > 2.3f)
            {
                // Steel posts, wire between them, and three strands on top.
                MeshShape steel = model.Of(Look.MetalSheet), wire = model.Of(Look.DarkMetal);
                float top = block.Height - 0.45f;
                for (int i = 0; i <= posts; i++) Piece(steel, (i / (float)posts - 0.5f) * length, 0f, 0.09f, block.Height, 0.09f);
                foreach (float y in new[] { 0.06f, top * 0.5f, top }) Piece(steel, 0f, y, length, 0.05f, 0.045f);
                for (float along = -length / 2f + 0.15f; along < length / 2f; along += 0.3f) Piece(wire, along, 0.1f, 0.018f, top - 0.1f, 0.018f);
                for (float y = 0.35f; y < top; y += 0.3f) Piece(wire, 0f, y, length, 0.016f, 0.016f);
                for (int i = 0; i < 3; i++) Piece(wire, 0f, top + 0.15f + i * 0.13f, length, 0.02f, 0.02f);
                return;
            }

            MeshShape wood = model.Of(Look.Bark);
            for (int i = 0; i <= posts; i++) Piece(wood, (i / (float)posts - 0.5f) * length, 0f, 0.16f, block.Height, 0.16f);
            if (isLow)
            {
                foreach (float y in new[] { 0.35f, 0.75f }) Piece(wood, 0f, y, length, 0.14f, 0.07f);
                return;
            }

            Piece(model.Of(Look.Planks), 0f, 0.1f, length, block.Height - 0.25f, 0.1f);

            void Piece(MeshShape shape, float along, float bottom, float size, float height, float thick)
            {
                if (alongX) shape.AddBox(x + along, bottom, z, size, height, thick);
                else shape.AddBox(x, bottom, z + along, thick, height, size);
            }
        }

        /// <summary>Grass, sand, fields and water. The land is a plan of squares, so its edges are made uneven here.</summary>
        private static void AddLand(Model model, TownLayout layout)
        {
            Block[] roofs = layout.Roofs.Concat(layout.WalkableRoofs).ToArray();
            for (int row = -3; row < TownLand.RowCount + 3; row++)
            {
                for (int column = -3; column < TownLand.Columns + 3; column++)
                {
                    (float x, float z) = TownLand.Middle(column, row);
                    char land = TownLand.Letter(column, row);
                    int seed = column * 97 + row * 31 + 5000;
                    // The lake and the sea go on beyond the map.
                    bool isOpen = TownLand.Letter(Math.Max(0, Math.Min(TownLand.Columns - 1, column)), row) == '~';
                    if (land == '~' || isOpen) model.Of(Look.Water).AddFlat(x, 0.004f, z, TownLand.CellSize, TownLand.CellSize);
                    if (land == 's')
                    {
                        model.Of(Look.Sand).AddFlat(x, 0.007f, z, TownLand.CellSize, TownLand.CellSize);
                        // Into the water, and into the grass.
                        for (int i = 0; i < 7; i++)
                        {
                            float dx = (MeshShape.Noise(seed + i) - 0.5f) * 24f, dz = (MeshShape.Noise(seed + i + 40) - 0.5f) * 24f;
                            model.Of(Look.Sand).AddPatch(x + dx, 0.0062f, z + dz, 3f + 4f * MeshShape.Noise(seed + i + 80), seed + i);
                        }
                    }

                    if (land != 'w') continue;
                    model.Of(Look.Dirt).AddFlat(x, 0.006f, z, TownLand.CellSize, TownLand.CellSize);
                    for (float line = -9f; line < 9.5f; line += 1.5f)
                    {
                        for (float along = -8f; along < 9f; along += 4f)
                        {
                            float px = x + along, pz = z + line;
                            // Harvested in places, and never on the road.
                            if (MeshShape.Noise(seed + (int)(line * 11f + along * 3f)) < 0.16f || TownLayout.Roads.Any(road => road.Covers(px, pz, 2.5f))
                                || roofs.Any(roof => Math.Abs(px - roof.X) < roof.Width / 2f + 3f && Math.Abs(pz - roof.Z) < roof.Depth / 2f + 1.5f)) continue;
                            model.Of(Look.LeavesGold).AddBox(px, 0f, pz, 3.8f, 0.5f + 0.25f * MeshShape.Noise(seed + (int)(line * 7f + along)), 0.5f, (0f, 0.2f));
                        }
                    }
                }
            }
        }

        private static void AddRoads(Model model)
        {
            foreach ((Look look, float x, float z, float width, float depth) in RoadPieces()) model.Of(look).AddFlat(x, RoadY, z, width, depth);
            foreach (Road road in TownLayout.Roads)
            {
                float start = road.Along - road.Length / 2f, end = road.Along + road.Length / 2f;
                foreach ((float from, float to) in Pieces(road, 0f, start, end, RoadHalf + 1f))
                {
                    if (to - from < 3f) continue;
                    foreach (float line in new[] { -0.14f, 0.14f })
                    {
                        Strip(model.Of(Look.RoadLine), road, (from + to) / 2f, line, to - from, 0.12f, LineY);
                    }
                }

                foreach (float side in road.IsCountry ? new float[0] : new[] { -1f, 1f })
                {
                    float offset = side * (RoadHalf + SidewalkWidth / 2f);
                    // Those along x get the corners.
                    float more = road.IsAlongX ? SidewalkWidth : 0f;
                    foreach ((float from, float to) in Pieces(road, offset, start - more, end + more, RoadHalf + SidewalkWidth - more))
                    {
                        if (to - from <= SidewalkWidth + 0.01f) continue;
                        float middle = (from + to) / 2f;
                        float x = road.IsAlongX ? middle : road.Across + offset, z = road.IsAlongX ? road.Across + offset : middle;
                        model.Of(Look.Sidewalk).AddBox(x, 0f, z, road.IsAlongX ? to - from : SidewalkWidth, SidewalkY,
                            road.IsAlongX ? SidewalkWidth : to - from);
                    }
                }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                model.Of(Look.Trim).AddFlat(side * (RoadHalf + 0.6f), LineY, -side * RoadHalf / 2f, 0.35f, RoadHalf - 0.6f);
                model.Of(Look.Trim).AddFlat(side * RoadHalf / 2f, LineY, side * (RoadHalf + 0.6f), RoadHalf - 0.6f, 0.35f);
            }

            for (int i = 0; i < 640; i++)
            {
                Road road = TownLayout.Roads[i % TownLayout.Roads.Count];
                float along = (MeshShape.Noise(i * 5) - 0.5f) * (road.Length - 6f);
                float across = (MeshShape.Noise(i * 5 + 1) - 0.5f) * 5f;
                float radius = 0.5f + 1.1f * MeshShape.Noise(i * 5 + 2);
                model.Of(Look.AsphaltWorn).AddPatch(road.IsAlongX ? road.Along + along : road.Across + across, WornY,
                    road.IsAlongX ? road.Across + across : road.Along + along, radius, i);
            }
        }

        private static void Strip(MeshShape shape, Road road, float along, float aside, float length, float width, float y)
        {
            if (road.IsAlongX) shape.AddFlat(along, y, road.Across + aside, length, width);
            else shape.AddFlat(road.Across + aside, y, along, width, length);
        }

        /// <summary>
        /// The asphalt without a place that belongs to two roads: two looks at the same height flicker. Streets of the town go
        /// before old roads.
        /// </summary>
        public static List<(Look Look, float X, float Z, float Width, float Depth)> RoadPieces()
        {
            var done = new List<(float West, float East, float South, float North)>();
            var pieces = new List<(Look, float, float, float, float)>();
            foreach (Road road in TownLayout.Roads.OrderBy(road => road.IsCountry))
            {
                float halfX = road.IsAlongX ? road.Length / 2f : RoadHalf, halfZ = road.IsAlongX ? RoadHalf : road.Length / 2f;
                float x = road.IsAlongX ? road.Along : road.Across, z = road.IsAlongX ? road.Across : road.Along;
                var left = new List<(float West, float East, float South, float North)> { (x - halfX, x + halfX, z - halfZ, z + halfZ) };
                foreach ((float west, float east, float south, float north) in done) left = left.SelectMany(one => Without(one, west, east, south, north)).ToList();
                done.AddRange(left);
                foreach ((float west, float east, float south, float north) in left)
                {
                    pieces.Add((road.IsCountry ? Look.AsphaltWorn : Look.Asphalt, (west + east) / 2f, (south + north) / 2f, east - west, north - south));
                }
            }

            return pieces;

            IEnumerable<(float West, float East, float South, float North)> Without((float West, float East, float South, float North) one, float west, float east, float south, float north)
            {
                if (west >= one.East || east <= one.West || south >= one.North || north <= one.South)
                {
                    yield return one;
                    yield break;
                }

                if (west > one.West) yield return (one.West, west, one.South, one.North);
                if (east < one.East) yield return (east, one.East, one.South, one.North);
                float from = Math.Max(west, one.West), to = Math.Min(east, one.East);
                if (south > one.South) yield return (from, to, one.South, south);
                if (north < one.North) yield return (from, to, north, one.North);
            }
        }

        /// <summary>What is left of a strip along a road between all roads that cross it.</summary>
        private static List<(float From, float To)> Pieces(Road road, float aside, float from, float to, float gap)
        {
            var pieces = new List<(float, float)>();
            float place = road.Across + aside;
            // Those beyond its ends do not count.
            float first = from, last = to;
            foreach (Road other in TownLayout.Roads.Where(other => other.IsAlongX != road.IsAlongX
                && other.Across > first - gap && other.Across < last + gap
                && Math.Abs(place - other.Along) < other.Length / 2f).OrderBy(other => other.Across))
            {
                if (other.Across - gap > from) pieces.Add((from, other.Across - gap));
                from = Math.Max(from, other.Across + gap);
            }

            if (to > from) pieces.Add((from, to));
            return pieces;
        }

        /// <summary>A board in front of a wall that is seen from the south or the west, where the camera is.</summary>
        private static void AddSign(Model model, int name, float x, float z, bool facesSouth)
        {
            const float width = 3.6f;
            const float height = 0.62f;
            const float bottom = 2.42f;
            const float thick = 0.1f;
            MeshShape signs = model.Of(Look.Signs);
            model.Of(Look.DarkMetal).AddBox(x, bottom - 0.04f, z, facesSouth ? width + 0.1f : thick, height + 0.08f,
                facesSouth ? thick : width + 0.1f);
            int first = signs.Uvs.Count;
            float front = (facesSouth ? z : x) - thick / 2f - 0.01f;
            float half = width / 2f;
            if (facesSouth)
            {
                signs.AddFace((0f, 0f, -1f), (x - half, bottom, front), (x - half, bottom + height, front),
                    (x + half, bottom + height, front), (x + half, bottom, front));
            }
            else
            {
                signs.AddFace((-1f, 0f, 0f), (front, bottom, z + half), (front, bottom + height, z + half),
                    (front, bottom + height, z - half), (front, bottom, z - half));
            }

            float row = 1f / SignNames.Length;
            float low = 1f - (name + 1) * row;
            float[] corners = { 0f, low, 0f, low + row, 1f, low + row, 1f, low };
            for (int i = 0; i < corners.Length; i++) signs.Uvs[first + i] = corners[i];
        }

        private static void AddNature(Model model, TownLayout layout, Block[] buildings, float west, float south,
            float size, int seed)
        {
            Block[] near = buildings.Concat(layout.Blocks).Where(block => block.Bottom < 1f
                // Furniture is below a roof.
                && (block.Kind < BlockKind.Bed || block.Kind >= BlockKind.Container)
                && Math.Abs(block.X - west - size / 2f) < (block.Width + size) / 2f + 3f
                && Math.Abs(block.Z - south - size / 2f) < (block.Depth + size) / 2f + 3f).ToArray();
            Block[] walls = buildings.Where(block => Math.Abs(block.X - west - size / 2f) < (block.Width + size) / 2f + 3f
                && Math.Abs(block.Z - south - size / 2f) < (block.Depth + size) / 2f + 3f).ToArray();
            Road[] roads = TownLayout.Roads.Where(road => road.Covers(west + size / 2f, south + size / 2f, size)).ToArray();
            for (int i = 0; i < 20; i++)
            {
                (float x, float z) = Place(i * 3 + 1000);
                if (IsFree(x, z, 0.5f) && TownLand.At(x, z) != 's') model.Of(Look.Dirt).AddPatch(x, PatchY, z, 1f + 2.4f * MeshShape.Noise(i + 77), i);
            }

            for (int i = 0; i < 26; i++)
            {
                (float x, float z) = Place(i * 3 + 5000);
                if (!IsFree(x, z, 0.7f)) continue;
                // Low enough to step over. Whatever is larger is a block, see TownLayout.AddRocks.
                float stone = 0.22f + 0.26f * MeshShape.Noise(i + 600);
                GroundModel.AddRock(model, x, 0f, z, stone, stone * 0.42f, stone * 0.8f, seed + i, false, 7);
                if (i % 3 == 0) GroundModel.AddRock(model, x + stone * 0.8f, 0f, z + 0.12f, stone * 0.5f, stone * 0.24f, stone * 0.45f, seed + i + 1, false, 6);
            }

            // Fallen trunks, thin enough to step over.
            for (int i = 0; i < 7; i++)
            {
                (float x, float z) = Place(i * 3 + 7000);
                if (!IsFree(x, z, 1.8f)) continue;
                GroundModel.AddLog(model, x, z, 2.2f + MeshShape.Noise(i + 700), 0.13f + 0.05f * MeshShape.Noise(i + 720), i % 2 == 0, seed + i);
            }

            // Bushes along the walls. GrassField has those in the open.
            for (int i = 0; i < 24 && walls.Length > 0; i++)
            {
                Block wall = walls[i % walls.Length];
                float along = (MeshShape.Noise(i + 300) - 0.5f) * 0.9f;
                bool onLongSide = i % 4 == 0;
                float side = MeshShape.Noise(i + 400) < 0.5f ? -1f : 1f;
                float x = wall.X + (onLongSide ? along * wall.Width : side * (wall.Width / 2f + 0.6f));
                float z = wall.Z + (onLongSide ? side * (wall.Depth / 2f + 0.6f) : along * wall.Depth);

                if (!IsFree(x, z, 0.35f) || layout.Doors.Any(door => Near(door.X, door.Z, x, z, 2.2f))) continue;
                float bush = 0.35f + 0.4f * MeshShape.Noise(i + 500);
                bool isDry = i % 5 == 0;
                GroundModel.AddBush(model.Of(isDry ? Look.LeavesDry : Look.Leaves), model.Of(isDry ? Look.LeavesGold : Look.LeavesLight), x, z, bush, seed + i);
            }

            bool IsFree(float x, float z, float margin)
            {
                if (!TownLand.IsLand(x, z, 1.5f) || TownLand.At(x, z) == 'w') return false;
                foreach (Road road in roads) if (road.Covers(x, z, margin)) return false;
                foreach (Block yard in layout.Paved) if (Math.Abs(x - yard.X) < yard.Width / 2f + margin && Math.Abs(z - yard.Z) < yard.Depth / 2f + margin) return false;
                foreach (Block block in near) if (Math.Abs(x - block.X) < block.Width / 2f + margin && Math.Abs(z - block.Z) < block.Depth / 2f + margin) return false;
                return true;
            }

            (float X, float Z) Place(int number) =>
                (west + MeshShape.Noise(seed + number) * size, south + MeshShape.Noise(seed + number + 1) * size);
        }

        private static bool Near(float x, float z, float otherX, float otherZ, float distance) =>
            (x - otherX) * (x - otherX) + (z - otherZ) * (z - otherZ) < distance * distance;

        private static void AddLamp(Model model, in Block block)
        {
            float x = block.X, z = block.Z;
            // The arm reaches over the nearest road.
            Road road = TownLayout.Roads.OrderBy(one => one.Covers(x, z, 0f) ? Math.Abs((one.IsAlongX ? z : x) - one.Across) : float.MaxValue).First();
            float toX = road.IsAlongX ? 0f : Math.Sign(road.X - x), toZ = road.IsAlongX ? Math.Sign(road.Z - z) : 0f;
            MeshShape metal = model.Of(Look.DarkMetal);
            metal.AddCylinder(x, 2.3f, z, 0.07f, 4.6f, 1, 6);
            metal.AddBox(x + toX * 0.6f, 4.5f, z + toZ * 0.6f, 0.08f + Math.Abs(toX) * 1.2f, 0.08f,
                0.08f + Math.Abs(toZ) * 1.2f);
            model.Of(Look.Trim).AddBox(x + toX * 1.1f, 4.42f, z + toZ * 1.1f, 0.34f, 0.09f, 0.34f);
        }

        private static void AddBin(Model model, in Block block)
        {
            float x = block.X, z = block.Z;
            model.Of(Look.DarkMetal).AddCylinder(x, 0.42f, z, 0.28f, 0.84f, 1);
            model.Of(Look.Concrete).AddCylinder(x, 0.88f, z, 0.31f, 0.08f, 1);
        }
    }
}

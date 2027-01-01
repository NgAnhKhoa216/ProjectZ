using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>A name on the map. The rank tells from which zoom on it is shown: 0 is a whole area, 1 a place, 2 a home.</summary>
    internal readonly struct MapName
    {
        public MapName(string text, Vector3 position, int rank)
        {
            Text = text;
            Position = position;
            Rank = rank;
        }

        public string Text { get; }
        public Vector3 Position { get; }
        public int Rank { get; }
    }

    /// <summary>
    /// Draws the town from its plan like an old field map: ink on paper, lines of the same height, a grid, and buildings
    /// in the faded colour of what can be found there.
    /// </summary>
    internal static class TownMap
    {
        /// <summary>Of the table below the paper.</summary>
        public static readonly Color32 Outside = new Color32(26, 23, 20, 255);

        private static readonly Color32 Wild = new Color32(158, 148, 121, 255);
        private static readonly Color32 Water = new Color32(126, 142, 141, 255);
        private static readonly Color32 Shore = new Color32(74, 88, 90, 255);
        private static readonly Color32 Sand = new Color32(196, 182, 146, 255);
        private static readonly Color32 Forest = new Color32(150, 151, 115, 255);
        private static readonly Color32 Meadow = new Color32(177, 170, 134, 255);
        private static readonly Color32 Land = new Color32(191, 180, 150, 255);
        private static readonly Color32 Field = new Color32(186, 170, 124, 255);
        private static readonly Color32 Furrow = new Color32(168, 150, 106, 255);
        private static readonly Color32 Tree = new Color32(117, 121, 88, 255);
        private static readonly Color32 Height = new Color32(152, 128, 92, 255);
        private static readonly Color32 Grid = new Color32(120, 108, 88, 255);
        private static readonly Color32 RoadEdge = new Color32(78, 67, 55, 255);
        private static readonly Color32 Road = new Color32(218, 209, 184, 255);
        private static readonly Color32 CountryRoad = new Color32(201, 184, 146, 255);
        private static readonly Color32 Outline = new Color32(36, 30, 25, 255);
        private static readonly Color32 Steel = new Color32(92, 88, 82, 255);

        /// <summary>What the colours of the buildings mean, in the order of the legend.</summary>
        public static readonly (string Title, Color32 Color, Place[] Places)[] Kinds =
        {
            ("Homes", new Color32(104, 92, 78, 255), new[] { Place.Home, Place.Apartment, Place.Motel }),
            ("Food", new Color32(160, 98, 40, 255), new[] { Place.Market, Place.MarketShelf, Place.Diner }),
            ("Medicine", new Color32(146, 46, 38, 255), new[] { Place.Clinic, Place.Hospital }),
            ("Weapons", new Color32(58, 74, 98, 255), new[] { Place.Police, Place.Military, Place.Checkpoint, Place.Camp }),
            ("Fuel and cars", new Color32(150, 124, 44, 255), new[] { Place.GasStation, Place.Garage }),
            ("Work and storage", new Color32(84, 86, 84, 255), new[] { Place.Factory, Place.Warehouse, Place.Farm }),
            ("School and church", new Color32(92, 70, 98, 255), new[] { Place.School, Place.Church })
        };

        private static readonly (string Name, float X, float Z)[] Areas =
        {
            ("LAKESIDE", -205f, 0f), ("HARBOUR", 215f, 0f), ("NORTH WOODS", 0f, 178f), ("FARMLAND", 0f, -178f), ("OLD TOWN", 0f, 28f), ("INDUSTRY", -20f, 322f), ("SOUTH TOWN", -10f, -322f)
        };

        /// <param name="town">The plan.</param>
        /// <param name="scale">Pixels for one metre.</param>
        /// <param name="names">Gets the names.</param>
        /// <returns>From the south west, row by row.</returns>
        public static Color32[] Paint(TownLayout town, int scale, List<MapName> names)
        {
            int width = (int)(TownLand.HalfWidth * 2f) * scale, height = (int)(TownLand.HalfDepth * 2f) * scale;
            var pixels = new Color32[width * height];
            PaintLand();
            PaintHeights();
            // All edges first, so that crossings are open.
            foreach (Road road in TownLayout.Roads) PaintRoad(road, 1.2f, RoadEdge);
            foreach (Road road in TownLayout.Roads.OrderByDescending(road => road.IsCountry)) PaintRoad(road, 0f, road.IsCountry ? CountryRoad : Road);
            foreach (Block yard in town.Paved) if (yard.Look != Look.RoadLine) Box(yard.X, yard.Z, yard.Width, yard.Depth, CountryRoad);
            foreach (Block block in town.Blocks)
            {
                if (block.Kind == BlockKind.Tree) Dot(block.X, block.Z, 1.5f, Tree);
                else if (block.Kind == BlockKind.CoolingTower || block.Kind == BlockKind.StorageTank || block.Kind == BlockKind.Smokestack) Dot(block.X, block.Z, block.Width / 2f, Steel);
                else if (block.Kind == BlockKind.Container || block.Kind == BlockKind.Transformer) Box(block.X, block.Z, block.Width, block.Depth, Steel);
                else if (block.Kind == BlockKind.Fence) Box(block.X, block.Z, Mathf.Max(0.7f, block.Width), Mathf.Max(0.7f, block.Depth), RoadEdge);
            }

            foreach (Block tree in town.Wild) if (tree.Kind == BlockKind.Tree) Dot(tree.X, tree.Z, 1.9f, new Color32(138, 134, 104, 255));
            foreach (Block roof in town.Roofs.Concat(town.WalkableRoofs)) PaintBuilding(roof);
            foreach ((string name, float x, float z) in Areas) names.Add(new MapName(name, new Vector3(x, 0f, z), 0));
            PaintGrid();
            Age();
            return pixels;

            void PaintLand()
            {
                const float wave = 9f, waveLength = 0.045f;
                int columns = width / scale, rows = height / scale;
                var letters = new char[columns * rows];
                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        // The plan has squares of 20 m, so the borders are bent here.
                        float x = column + 0.5f - TownLand.HalfWidth, z = row + 0.5f - TownLand.HalfDepth;
                        float bentX = x + (Noise(column * waveLength, row * waveLength) - 0.5f) * wave * 2f;
                        float bentZ = z + (Noise(column * waveLength + 71f, row * waveLength + 33f) - 0.5f) * wave * 2f;
                        letters[row * columns + column] = TownLand.At(bentX, bentZ);
                    }
                }

                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        char letter = letters[row * columns + column];
                        Color32 color = letter == '~' ? Water : letter == 's' ? Sand : letter == 'f' ? Forest : letter == 'm' ? Meadow
                            : letter == 't' ? Land : letter == 'w' ? row / 2 % 3 == 0 ? Furrow : Field : Wild;
                        // A light line where water meets land.
                        if (letter == '~' && (IsShore(column + 2, row) || IsShore(column - 2, row) || IsShore(column, row + 2) || IsShore(column, row - 2))) color = Shore;
                        for (int i = 0; i < scale; i++) for (int j = 0; j < scale; j++) pixels[(row * scale + i) * width + column * scale + j] = color;
                    }
                }

                bool IsShore(int column, int row) => column >= 0 && row >= 0 && column < columns && row < rows && TownLand.IsLand(letters[row * columns + column]);
            }

            void PaintRoad(Road road, float edge, Color32 color)
            {
                float across = (ProjectZ.TownPlan.Road.Half + edge) * 2f, along = road.Length + edge * 2f;
                if (road.IsAlongX) Box(road.Along, road.Across, along, across, color);
                else Box(road.Across, road.Along, across, along, color);
            }

            void PaintBuilding(Block roof)
            {
                (Place Place, Spot Spot) box = town.Loot.FirstOrDefault(one => Mathf.Abs(one.Spot.X - roof.X) < roof.Width / 2f && Mathf.Abs(one.Spot.Z - roof.Z) < roof.Depth / 2f);
                // Only posts below it.
                if (!town.Loot.Any(one => Mathf.Abs(one.Spot.X - roof.X) < roof.Width / 2f && Mathf.Abs(one.Spot.Z - roof.Z) < roof.Depth / 2f))
                {
                    Box(roof.X, roof.Z, roof.Width, roof.Depth, Steel);
                    return;
                }

                (string _, Color32 color, Place[] places) = Kinds.First(kind => kind.Places.Contains(box.Place));
                Box(roof.X, roof.Z, roof.Width, roof.Depth, Outline);
                Box(roof.X, roof.Z, roof.Width - 1.1f, roof.Depth - 1.1f, color);
                string own = town.Names.FirstOrDefault(one => Mathf.Abs(one.X - roof.X) < 0.1f && Mathf.Abs(one.Z - roof.Z) < 0.1f).Name;
                names.Add(new MapName(own ?? NameOf(box.Place), new Vector3(roof.X, 0f, roof.Z), places.Contains(Place.Home) ? 2 : 1));
            }

            void Box(float x, float z, float sizeX, float sizeZ, Color32 color)
            {
                int left = Column(x - sizeX / 2f), right = Column(x + sizeX / 2f), bottom = Row(z - sizeZ / 2f), top = Row(z + sizeZ / 2f);
                for (int row = bottom; row < top; row++) for (int column = left; column < right; column++) pixels[row * width + column] = color;
            }

            void Dot(float x, float z, float radius, Color32 color)
            {
                int left = Column(x - radius), right = Column(x + radius), bottom = Row(z - radius), top = Row(z + radius);
                float middleX = (x + TownLand.HalfWidth) * scale, middleY = (z + TownLand.HalfDepth) * scale, reach = radius * scale;
                for (int row = bottom; row < top; row++)
                {
                    for (int column = left; column < right; column++)
                    {
                        float dx = column + 0.5f - middleX, dy = row + 0.5f - middleY;
                        if (dx * dx + dy * dy <= reach * reach) pixels[row * width + column] = color;
                    }
                }
            }

            int Column(float x) => Mathf.Clamp(Mathf.RoundToInt((x + TownLand.HalfWidth) * scale), 0, width);

            int Row(float z) => Mathf.Clamp(Mathf.RoundToInt((z + TownLand.HalfDepth) * scale), 0, height);

            // The land is flat, but a map without hills looks empty. They are only drawn.
            void PaintHeights()
            {
                const float steps = 9f;
                int[] below = new int[width];
                for (int row = 0; row < height; row++)
                {
                    int before = 0;
                    for (int column = 0; column < width; column++)
                    {
                        float x = column / (float)scale, z = row / (float)scale;
                        int level = (int)((Noise(x * 0.012f + 9f, z * 0.012f) * 0.75f + Noise(x * 0.035f, z * 0.035f + 5f) * 0.25f) * steps);
                        bool isEdge = column > 0 && row > 0 && (level != before || level != below[column]);
                        before = below[column] = level;
                        if (!isEdge) continue;
                        Color32 color = pixels[row * width + column];
                        if (color.b < 135 || color.b > 145) pixels[row * width + column] = Blend(color, Height, 0.55f);
                    }
                }
            }

            void PaintGrid()
            {
                const int metres = 50;
                for (int row = 0; row < height; row++)
                {
                    for (int column = 0; column < width; column++)
                    {
                        if (row % (metres * scale) != 0 && column % (metres * scale) != 0) continue;
                        pixels[row * width + column] = Blend(pixels[row * width + column], Grid, 0.5f);
                    }
                }
            }

            // Uneven paper, darker at the edges and in the folds.
            void Age()
            {
                const float folds = 4f;
                for (int row = 0; row < height; row++)
                {
                    for (int column = 0; column < width; column++)
                    {
                        float x = column / (float)scale, z = row / (float)scale;
                        float share = 0.9f + 0.16f * Noise(x * 0.03f + 50f, z * 0.03f) + 0.05f * (MeshShape.Noise(row * 7919 + column) - 0.5f);
                        float toFold = Mathf.Min(Fold(column / (float)width), Fold(row / (float)height));
                        share *= 1f - 0.16f * Mathf.Clamp01(1f - toFold / 0.004f);
                        int near = Mathf.Min(Mathf.Min(row, height - 1 - row), Mathf.Min(column, width - 1 - column));
                        share *= 0.72f + 0.28f * Mathf.Clamp01(near / (26f * scale));
                        Color32 color = pixels[row * width + column];
                        pixels[row * width + column] = new Color32(Shade(color.r, share), Shade(color.g, share), Shade(color.b, share), 255);
                    }
                }

                float Fold(float at) => Mathf.Abs(at * folds - Mathf.Round(at * folds)) / folds + (at < 0.1f || at > 0.9f ? 1f : 0f);
            }
        }

        private static byte Shade(byte value, float share) => (byte)Mathf.Min(255f, value * share);

        private static Color32 Blend(Color32 from, Color32 to, float share) => new Color32(Mix(from.r, to.r, share), Mix(from.g, to.g, share), Mix(from.b, to.b, share), 255);

        private static byte Mix(byte from, byte to, float share) => (byte)(from + (to - from) * share);

        /// <summary>Soft random numbers from 0 to 1.</summary>
        private static float Noise(float x, float y)
        {
            int column = Mathf.FloorToInt(x), row = Mathf.FloorToInt(y);
            float u = x - column, v = y - row;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            float low = At(column, row) * (1f - u) + At(column + 1, row) * u, high = At(column, row + 1) * (1f - u) + At(column + 1, row + 1) * u;
            return low * (1f - v) + high * v;

            float At(int i, int j) => MeshShape.Noise(i * 733 + j * 31);
        }

        /// <summary>"GasStation" becomes "Gas station".</summary>
        private static string NameOf(Place place)
        {
            switch (place)
            {
                case Place.MarketShelf: return "Supermarket";
                case Place.GasStation: return "Gas station";
                case Place.Camp: return "Hunters";
                default: return place.ToString();
            }
        }
    }
}

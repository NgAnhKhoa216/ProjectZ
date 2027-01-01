using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// How high the land is. The plan itself is flat: everything in it counts from the ground below it. Below every building
    /// and yard the ground is level, and in between it goes up and down as gently as the differences allow.
    /// </summary>
    public sealed partial class TownLayout
    {
        /// <summary>Metres between two measured places. Every square of four has two flat halves.</summary>
        public const float GroundCell = 2.5f;

        /// <summary>Metres up for each metre, along the squares. Cars and zombies get up everywhere.</summary>
        public const float SteepestGround = 0.26f;

        /// <summary>The highest hill.</summary>
        public const float HighestGround = 14f;

        private const int GroundColumns = (int)(TownLand.HalfWidth * 2f / GroundCell) + 1, GroundRows = (int)(TownLand.HalfDepth * 2f / GroundCell) + 1;
        private float[] ground;

        private float[] GroundHeights => ground ??= ShapeGround();

        /// <summary>Metres above the water. Beyond the map it stays as it is at the edge.</summary>
        public float GroundAt(float x, float z)
        {
            float[] heights = GroundHeights;
            float column = Math.Max(0f, Math.Min(GroundColumns - 1.001f, (x + TownLand.HalfWidth) / GroundCell)), row = Math.Max(0f, Math.Min(GroundRows - 1.001f, (z + TownLand.HalfDepth) / GroundCell));
            int i = (int)column, j = (int)row, at = j * GroundColumns + i;
            float east = column - i, north = row - j, low = heights[at], high = heights[at + GroundColumns + 1];
            // The same two halves that are drawn and walked on.
            return east >= north
                ? low + east * (heights[at + 1] - low) + north * (high - heights[at + 1])
                : low + north * (heights[at + GroundColumns] - low) + east * (high - heights[at + GroundColumns]);
        }

        /// <summary>Whether a rectangle on the plan is level everywhere.</summary>
        public bool IsLevel(float west, float east, float south, float north)
        {
            float[] heights = GroundHeights;
            int fromColumn = Column(west, false), toColumn = Column(east, true), fromRow = Row(south, false), toRow = Row(north, true);
            float first = heights[fromRow * GroundColumns + fromColumn];
            for (int j = fromRow; j <= toRow; j++) for (int i = fromColumn; i <= toColumn; i++) if (heights[j * GroundColumns + i] != first) return false;
            return true;
        }

        private static int Column(float x, bool isUp) => ToIndex((x + TownLand.HalfWidth) / GroundCell, isUp, GroundColumns);

        private static int Row(float z, bool isUp) => ToIndex((z + TownLand.HalfDepth) / GroundCell, isUp, GroundRows);

        private static int ToIndex(float place, bool isUp, int count)
        {
            // Without Math, because this is asked for every triangle of the town.
            int index = (int)place;
            if (isUp && index < place) index++;
            return index < 0 || place < 0f ? 0 : index >= count ? count - 1 : index;
        }

        private float[] ShapeGround()
        {
            const int count = GroundColumns * GroundRows, rounds = 200;
            var heights = new float[count];
            var wanted = new float[count];
            int[] level = FindLevels(out int levels);
            float[] shore = MeasureShore();
            // A beach is never steep.
            float[] most = shore.Select(away => 0.11f * away).ToArray();
            var sums = new float[levels];
            var members = new int[levels];
            for (int at = 0; at < count; at++)
            {
                float x = at % GroundColumns * GroundCell - TownLand.HalfWidth, z = at / GroundColumns * GroundCell - TownLand.HalfDepth;
                wanted[at] = heights[at] = Math.Min(most[at], HillAt(x, z));
                if (level[at] < 0) continue;
                sums[level[at]] += wanted[at];
                members[level[at]]++;
            }

            var means = sums.Select((sum, i) => sum / Math.Max(1, members[i])).ToArray();
            float[] mostOfLevel = Enumerable.Repeat(HighestGround, levels).ToArray();
            for (int at = 0; at < count; at++) if (level[at] >= 0) mostOfLevel[level[at]] = Math.Min(mostOfLevel[level[at]], most[at]);
            float[] levelHeights = means.Select((mean, i) => Math.Min(mean, mostOfLevel[i])).ToArray();
            for (int at = 0; at < count; at++) if (level[at] >= 0) heights[at] = levelHeights[level[at]];

            // Neighbours pull at each other until nothing is steep. What is level moves as a whole.
            var around = new int[levels];
            var borders = new List<(int Level, int Beyond)>();
            for (int at = 0; at < count; at++) if (level[at] >= 0) AddBorders(at);
            for (int round = 0; round < rounds; round++)
            {
                Smooth(heights, wanted, most, level);
                if (round % 4 != 0) continue;
                Array.Clear(sums, 0, levels);
                Array.Clear(around, 0, levels);
                foreach ((int own, int beyond) in borders)
                {
                    sums[own] += heights[beyond];
                    around[own]++;
                }

                for (int i = 0; i < levels; i++) if (around[i] > 0) levelHeights[i] = Math.Min(mostOfLevel[i], levelHeights[i] + (sums[i] / around[i] * 0.9f + means[i] * 0.1f - levelHeights[i]) * 0.5f);
                for (int at = 0; at < count; at++) if (level[at] >= 0) heights[at] = levelHeights[level[at]];
            }

            LimitSlopes();
            return heights;

            // Only takes away from hills, so that it always ends.
            void LimitSlopes()
            {
                const float step = SteepestGround * GroundCell;
                for (bool hasChanged = true; hasChanged;)
                {
                    hasChanged = false;
                    for (int at = 0; at < count; at++) Lower(at, at % GroundColumns > 0 ? at - 1 : at, at >= GroundColumns ? at - GroundColumns : at);
                    for (int at = count - 1; at >= 0; at--) Lower(at, at % GroundColumns < GroundColumns - 1 ? at + 1 : at, at < count - GroundColumns ? at + GroundColumns : at);
                    for (int at = 0; at < count; at++) if (level[at] >= 0) levelHeights[level[at]] = Math.Min(levelHeights[level[at]], heights[at]);
                    for (int at = 0; at < count; at++)
                    {
                        if (level[at] < 0 || heights[at] == levelHeights[level[at]]) continue;
                        heights[at] = levelHeights[level[at]];
                        hasChanged = true;
                    }
                }

                void Lower(int at, int one, int other) => heights[at] = Math.Min(heights[at], Math.Min(heights[one], heights[other]) + step);
            }

            // What lies some steps away counts, and not the next place, which always follows.
            void AddBorders(int at)
            {
                const int steps = 5;
                int column = at % GroundColumns, row = at / GroundColumns;
                foreach ((int aside, int ahead) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int farColumn = column + aside * steps, farRow = row + ahead * steps;
                    if (farColumn < 0 || farRow < 0 || farColumn >= GroundColumns || farRow >= GroundRows || level[at + aside + ahead * GroundColumns] == level[at]) continue;
                    int beyond = farRow * GroundColumns + farColumn;
                    if (level[beyond] != level[at]) borders.Add((level[at], beyond));
                }
            }
        }

        /// <summary>Every free place goes to the middle of its neighbours, and a little to what it should be.</summary>
        private static void Smooth(float[] heights, float[] wanted, float[] most, int[] level)
        {
            for (int j = 1; j < GroundRows - 1; j++)
            {
                for (int at = j * GroundColumns + 1, end = (j + 1) * GroundColumns - 1; at < end; at++)
                {
                    if (level[at] >= 0 || most[at] <= 0f) continue;
                    float middle = (heights[at - 1] + heights[at + 1] + heights[at - GroundColumns] + heights[at + GroundColumns]) * 0.25f, height = middle + (wanted[at] - middle) * 0.035f;
                    heights[at] = height < most[at] ? height : most[at];
                }
            }
        }

        /// <summary>Long ridges with smaller hills on them, higher in the woods between the districts.</summary>
        private static float HillAt(float x, float z)
        {
            float large = Wave(x / 125f + 3.7f, z / 125f + 11.3f), small = Wave(x / 48f + 31f, z / 48f + 7f);
            // The woods in the north and the farms in the south lie higher than the streets.
            float wild = Bump((z - 205f) / 62f) + 0.55f * Bump((z + 205f) / 62f) + 0.5f * Bump((Math.Abs(x) - 250f) / 60f);
            return Math.Min(HighestGround, large * (7f + 5f * Math.Min(1f, wild)) + small * (2f + 2.5f * Math.Min(1f, wild)));
        }

        private static float Bump(float away) => Math.Abs(away) >= 1f ? 0f : (1f - away * away) * (1f - away * away);

        /// <summary>Always the same smooth ups and downs from 0 to 1.</summary>
        private static float Wave(float x, float z)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(z);
            float east = Ease(x - i), north = Ease(z - j);
            float south = At(i, j) + (At(i + 1, j) - At(i, j)) * east, above = At(i, j + 1) + (At(i + 1, j + 1) - At(i, j + 1)) * east;
            return south + (above - south) * north;

            float At(int column, int row) => MeshShape.Noise(column * 7919 + row * 104729 + 17);

            float Ease(float share) => share * share * share * (share * (share * 6f - 15f) + 10f);
        }

        /// <summary>Metres to the water, along the squares.</summary>
        private static float[] MeasureShore()
        {
            const int far = int.MaxValue;
            var steps = new int[GroundColumns * GroundRows];
            var open = new Queue<int>();
            for (int at = 0; at < steps.Length; at++)
            {
                float x = at % GroundColumns * GroundCell - TownLand.HalfWidth, z = at / GroundColumns * GroundCell - TownLand.HalfDepth;
                steps[at] = far;
                // A little further, because the corners of a square belong to four letters.
                bool isWater = new[] { -1f, 1f }.Any(aside => new[] { -1f, 1f }.Any(ahead => TownLand.At(x + aside, z + ahead) == '~'));
                if (!isWater) continue;
                steps[at] = 0;
                open.Enqueue(at);
            }

            while (open.Count > 0)
            {
                int at = open.Dequeue(), column = at % GroundColumns;
                if (column > 0) Visit(at - 1);
                if (column < GroundColumns - 1) Visit(at + 1);
                if (at >= GroundColumns) Visit(at - GroundColumns);
                if (at < steps.Length - GroundColumns) Visit(at + GroundColumns);

                void Visit(int other)
                {
                    if (steps[other] != far) return;
                    steps[other] = steps[at] + 1;
                    open.Enqueue(other);
                }
            }

            return steps.Select(one => one == far ? float.MaxValue / 2f : one * GroundCell).ToArray();
        }

        /// <summary>Gives everything that has to stand level a number, the same for what touches.</summary>
        /// <returns>The number at every measured place, or -1.</returns>
        private int[] FindLevels(out int count)
        {
            var level = new int[GroundColumns * GroundRows];
            for (int i = 0; i < level.Length; i++) level[i] = -1;
            var same = new List<int>();
            foreach ((float west, float east, float south, float north) in LevelPlaces())
            {
                int own = same.Count;
                same.Add(own);
                for (int j = Row(south, false); j <= Row(north, true); j++)
                {
                    for (int i = Column(west, false); i <= Column(east, true); i++)
                    {
                        int at = j * GroundColumns + i;
                        if (level[at] >= 0) same[Root(level[at])] = Root(own);
                        level[at] = own;
                    }
                }
            }

            // With only one square in between it would be a cliff.
            for (int at = 0; at < level.Length - GroundColumns; at++)
            {
                if (level[at] < 0) continue;
                int column = at % GroundColumns;
                if (column < GroundColumns - 1) Join(at, at + 1);
                if (column < GroundColumns - 1) Join(at, at + GroundColumns + 1);
                if (column > 0) Join(at, at + GroundColumns - 1);
                Join(at, at + GroundColumns);
            }

            var numbers = new Dictionary<int, int>();
            for (int i = 0; i < level.Length; i++)
            {
                if (level[i] < 0) continue;
                int root = Root(level[i]);
                if (!numbers.TryGetValue(root, out int number)) numbers.Add(root, number = numbers.Count);
                level[i] = number;
            }

            count = numbers.Count;
            return level;

            void Join(int one, int other)
            {
                if (level[other] >= 0) same[Root(level[other])] = Root(level[one]);
            }

            int Root(int one)
            {
                while (same[one] != one) one = same[one] = same[same[one]];
                return one;
            }
        }

        private IEnumerable<(float West, float East, float South, float North)> LevelPlaces()
        {
            const float around = 0.6f, large = 3f, run = 10f;
            foreach (Block roof in roofs.Concat(walkableRoofs)) yield return Of(roof.X, roof.Z, roof.Width, roof.Depth, around);
            foreach (Block yard in paved) if (yard.Width * yard.Depth > 60f) yield return Of(yard.X, yard.Z, yard.Width, yard.Depth, 0f);
            foreach (Flight flight in flights)
            {
                yield return Of(flight.X + flight.DirectionX * Flight.Length / 2f, flight.Z + flight.DirectionZ * Flight.Length / 2f,
                    Flight.Width + Math.Abs(flight.DirectionX) * (Flight.Length + 2f), Flight.Width + Math.Abs(flight.DirectionZ) * (Flight.Length + 2f), 0f);
            }

            foreach (Block block in blocks)
            {
                // Walls and furniture are below a roof, and everything small can lean a little.
                bool isLoose = block.Kind == BlockKind.Wall || block.Kind == BlockKind.Tree || block.Kind == BlockKind.Car || block.Kind >= BlockKind.Bed && !ThingModel.IsOutdoors(block.Kind);
                if (!isLoose && block.Bottom < 0.5f && Math.Max(block.Width, block.Depth) > large) yield return Of(block.X, block.Z, block.Width, block.Depth, 0f);
            }

            yield return Of(Landing.X, Landing.Z, 14f, 14f, 0f);
            // Where somebody lies, crawls or runs in the first scene.
            foreach (Arrival arrival in Arrivals)
            {
                foreach (Spot spot in arrival.Spots)
                {
                    float wayX = arrival.Origin.X - spot.X, wayZ = arrival.Origin.Z - spot.Z, length = (float)Math.Sqrt(wayX * wayX + wayZ * wayZ), share = Math.Min(1f, run / Math.Max(0.1f, length));
                    yield return Of(spot.X + wayX * share / 2f, spot.Z + wayZ * share / 2f, Math.Abs(wayX * share), Math.Abs(wayZ * share), 1.5f);
                }
            }

            static (float, float, float, float) Of(float x, float z, float width, float depth, float more) =>
                (x - width / 2f - more, x + width / 2f + more, z - depth / 2f - more, z + depth / 2f + more);
        }
    }
}

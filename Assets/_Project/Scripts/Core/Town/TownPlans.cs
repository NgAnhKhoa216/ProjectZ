using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// A building drawn with letters: one letter is a square of 2 m, equal letters that touch are one room, and a
    /// dot is a hall. The first row is the back, and the last one the front with the entrance.
    /// </summary>
    internal sealed class BuildingPlan
    {
        /// <summary>Metres of one letter.</summary>
        public const float Unit = 2f;

        public BuildingPlan(Place place, Look wall, Look roof, string doors, (char Letter, RoomKind Kind)[] rooms, params string[] rows)
        {
            Place = place;
            Wall = wall;
            Roof = roof;
            Doors = doors;
            Rooms = rooms.ToDictionary(room => room.Letter, room => room.Kind);
            Rooms['.'] = RoomKind.Hall;
            Rows = rows;
            if (rows.Any(row => row.Length != rows[0].Length)) throw new InvalidOperationException($"The rows of a plan for {place} are not equally long");
        }

        public Place Place { get; }
        public Look Wall { get; }
        public Look Roof { get; }

        /// <summary>
        /// Openings in the outer walls, such as "S4 E2g N3c": the side, how many squares it is from the west or from the
        /// back, g for a gate of two doors, and c to go on to the middle of the next square.
        /// </summary>
        public string Doors { get; }
        public IReadOnlyDictionary<char, RoomKind> KindOf => Rooms;
        private Dictionary<char, RoomKind> Rooms { get; }
        public string[] Rows { get; }

        /// <summary>On the map. Null for the usual name of the place.</summary>
        public string Name { get; set; }

        /// <summary>Row of the texture with the signs, or -1 for the usual one of the place.</summary>
        public int Sign { get; set; } = -1;
        public bool IsSloped { get; set; }

        /// <summary>Others stand right next to it, so there are no windows to the sides.</summary>
        public bool IsAttached { get; set; }

        /// <summary>Up to the flat roof, on the outside.</summary>
        public bool HasLadder { get; set; }

        /// <summary>How likely there is one wherever there can be one, from 0 to 1.</summary>
        public float Windows { get; set; } = 0.66f;
    }

    /// <summary>A ladder on a wall, from its foot up to a flat roof.</summary>
    public readonly struct Climb
    {
        /// <summary>From the wall to somebody who stands at its foot, or at its upper end.</summary>
        public const float Away = 0.6f, Onto = 0.95f;

        public Climb(float x, float z, float directionX, float directionZ, float height)
        {
            X = x;
            Z = z;
            DirectionX = directionX;
            DirectionZ = directionZ;
            Height = height;
        }

        /// <summary>At the outer side of the wall.</summary>
        public float X { get; }
        public float Z { get; }

        /// <summary>To the wall. One of the two is 1 or -1, the other 0.</summary>
        public float DirectionX { get; }
        public float DirectionZ { get; }
        public float Height { get; }
    }

    public sealed partial class TownLayout
    {
        private readonly List<Climb> ladders = new List<Climb>();
        private readonly List<(string, float, float)> names = new List<(string, float, float)>();

        /// <summary>Ladders on the outside. Each leads to a walkable roof.</summary>
        public IReadOnlyList<Climb> Ladders => ladders;

        /// <summary>What the large buildings are called on the map, by their middle.</summary>
        public IReadOnlyList<(string Name, float X, float Z)> Names => names;

        /// <param name="plan">What it looks like inside.</param>
        /// <param name="x">Middle.</param>
        /// <param name="z">Middle.</param>
        /// <param name="front">Where the last row of the plan is.</param>
        /// <param name="isMirrored">Left and right change places.</param>
        /// <param name="wall">Instead of the look of the plan.</param>
        /// <param name="cover">Of the roof, instead of the look of the plan.</param>
        /// <param name="isSloped">Null to do as the plan says.</param>
        private void AddPlan(BuildingPlan plan, float x, float z, Side front, bool isMirrored = false, Look wall = Look.None, Look cover = Look.None, bool? isSloped = null)
        {
            const float unit = BuildingPlan.Unit, half = WallThickness / 2f;
            char[][] grid = plan.Rows.Select(row => row.ToCharArray()).ToArray();
            List<(Side Side, float At, bool IsGate)> doorsAt = ReadDoors(plan.Doors);
            if (isMirrored)
            {
                foreach (char[] row in grid) Array.Reverse(row);
                doorsAt = doorsAt.Select(one => one.Side == Side.East ? (Side.West, one.At, one.IsGate) : one.Side == Side.West ? (Side.East, one.At, one.IsGate)
                    : (one.Side, grid[0].Length - one.At, one.IsGate)).ToList();
            }

            for (int turns = front == Side.South ? 0 : front == Side.West ? 1 : front == Side.North ? 2 : 3; turns > 0; turns--) Turn();

            int columns = grid[0].Length, rows = grid.Length, seed = SeedOf(x, z);
            float width = columns * unit, depth = rows * unit, west = x - width / 2f, north = z + depth / 2f;
            int[,] regions = FindRegions(grid, out List<(char Letter, int West, int East, int North, int South)> parts);
            bool IsHall(int region) => parts[region].Letter == '.';
            RoomKind KindAt(int region) => plan.KindOf[parts[region].Letter];

            // ---- Openings in the outer walls ----

            var openings = new List<Opening>();
            var entered = new HashSet<int>();
            foreach ((Side side, float at, bool isGate) in doorsAt)
            {
                openings.Add(Door(side, OffsetOf(side, at), isGate ? 4f : 2f));
                foreach (float aside in new[] { -0.1f, 0.1f }) entered.Add(OuterRegion(side, (int)Math.Floor(at + aside)));
            }

            bool isFrontAlongX = front == Side.South || front == Side.North;
            foreach (Side side in new[] { Side.North, Side.South, Side.East, Side.West })
            {
                if (plan.IsAttached && isFrontAlongX != (side == Side.North || side == Side.South)) continue;
                if (side == blindSide) continue;
                int length = side == Side.North || side == Side.South ? columns : rows;
                for (int from = 0; from < length;)
                {
                    int region = OuterRegion(side, from), to = from;
                    while (to < length && OuterRegion(side, to) == region) to++;
                    RoomKind kind = KindAt(region);
                    bool isClosed = kind == RoomKind.Storage || kind == RoomKind.Cell || kind == RoomKind.Bath || kind == RoomKind.Racks || kind == RoomKind.CarWash
                        || kind == RoomKind.Armory || kind == RoomKind.Machines || kind == RoomKind.Turbines;
                    int count = Math.Max(1, (int)Math.Round((to - from) * unit / 7.5f));
                    for (int i = 0; i < count && !isClosed && to - from > 1; i++)
                    {
                        float offset = OffsetOf(side, from + (to - from) * (i + 0.5f) / count);
                        if (Roll(seed + (int)side * 31 + from * 7 + i * 3) > plan.Windows) continue;
                        if (openings.Any(one => one.Side == side && Math.Abs(one.Offset - offset) < (one.Width + 2f) / 2f + 0.7f)) continue;
                        openings.Add(Window(side, offset, 2f));
                    }

                    from = to;
                }
            }

            Paint(wall == Look.None ? plan.Wall : wall, cover == Look.None ? plan.Roof : cover, isSloped ?? plan.IsSloped);
            Dress(plan.Place, walls, x, z, width, depth, front, isGable);
            openingStyle = OpeningModel.StyleOf(plan.Place);
            AddBuilding(x, z, width, depth, openings.OrderBy(one => one.Side).ThenBy(one => one.Offset).ToArray());

            // ---- Ways between the rooms ----

            List<(int One, int Other, bool AlongX, int Line, int From, int To)> borders = FindBorders();
            var holes = new List<(bool AlongX, int Line, float At, float Width)>();
            var joined = new HashSet<int>(entered);
            while (joined.Count < parts.Count)
            {
                var ways = borders.Where(one => joined.Contains(one.One) != joined.Contains(one.Other)).ToList();
                if (ways.Count == 0) throw new InvalidOperationException($"A room of {plan.Place} at {x}, {z} has no way in");
                (int One, int Other, bool AlongX, int Line, int From, int To) best = ways.OrderByDescending(Worth).ThenBy(one => one.Line * 100 + one.From).First();
                Open(best);
                joined.Add(best.One);
                joined.Add(best.Other);

                int Worth((int One, int Other, bool AlongX, int Line, int From, int To) way)
                {
                    int inside = joined.Contains(way.One) ? way.One : way.Other;
                    RoomKind kind = KindAt(inside);
                    bool isPrivate = kind == RoomKind.Bath || kind == RoomKind.Bedroom || kind == RoomKind.Cell || kind == RoomKind.Storage || kind == RoomKind.Armory;
                    return (way.To - way.From > 1 ? 1000 : 0) + (IsHall(inside) ? 500 : isPrivate ? 0 : 200) + Math.Min(way.To - way.From, 8);
                }
            }

            // Large rooms have a second way out.
            for (int region = 0; region < parts.Count; region++)
            {
                (char _, int w, int e, int n, int s) = parts[region];
                if (IsHall(region) || (e - w) * (s - n) < 40) continue;
                var more = borders.Where(one => (one.One == region || one.Other == region) && IsHall(one.One == region ? one.Other : one.One) && one.To - one.From > 7
                    && !holes.Any(hole => hole.AlongX == one.AlongX && hole.Line == one.Line && Math.Abs(hole.At - (one.From + 2f)) < 3f)).ToList();
                if (more.Count > 0) holes.Add((more[0].AlongX, more[0].Line, more[0].From + 2f, GapWidth));
            }

            foreach ((bool alongX, int line, float at, float wide) in holes) gaps.Add(alongX ? new Spot(west + at * unit, north - line * unit) : new Spot(west + line * unit, north - at * unit));

            BuildInnerWalls();

            // ---- Rooms ----

            int firstRoom = rooms.Count;
            for (int region = 0; region < parts.Count; region++)
            {
                (char letter, int w, int e, int n, int s) = parts[region];
                if (letter != '.')
                {
                    AddRoom(plan.KindOf[letter], w, e, n, s);
                    continue;
                }

                (int West, int East, int North, int South)[] pieces = Split(regions, region, w, e, n, s).ToArray();
                foreach ((int hallWest, int hallEast, int hallNorth, int hallSouth) in pieces) AddRoom(RoomKind.Hall, hallWest, hallEast, hallNorth, hallSouth);
                // Nothing may stand where one piece goes on into the next one.
                for (int i = 0; i < pieces.Length; i++)
                {
                    for (int k = 0; k < i; k++)
                    {
                        (var one, var other) = (pieces[i], pieces[k]);
                        int fromX = Math.Max(one.West, other.West), toX = Math.Min(one.East, other.East), fromZ = Math.Max(one.North, other.North), toZ = Math.Min(one.South, other.South);
                        if (fromX == toX && toZ > fromZ || fromZ == toZ && toX > fromX) gaps.Add(new Spot(west + (fromX + toX) / 2f * unit, north - (fromZ + toZ) / 2f * unit));
                    }
                }
            }

            void AddRoom(RoomKind kind, int w, int e, int n, int s) =>
                rooms.Add(new Room(kind, west + w * unit + half, west + e * unit - half, north - s * unit + half, north - n * unit - half, 0f));

            for (int i = firstRoom; i < rooms.Count; i++)
            {
                Room room = rooms[i];
                int own = seed + i * 31;
                if (room.Kind != RoomKind.Hall && room.Kind != RoomKind.Cell && room.Kind != RoomKind.CarWash && (room.Width * room.Depth > 45f || Roll(own) < 0.55f)) TryAddLoot(LootIn(room.Kind, plan.Place), room, own);
                float most = room.Kind == RoomKind.Cell ? 0.3f : Math.Min(3f, room.Width * room.Depth / 85f);
                for (int j = 0; j < 4 && Roll(own + j * 3 + 1) < most - j; j++)
                {
                    float spotX = room.West + 1f + Roll(own + j * 3 + 2) * (room.Width - 2f), spotZ = room.South + 1f + Roll(own + j * 3 + 4) * (room.Depth - 2f);
                    if (loot.Any(box => Math.Abs(box.Spot.X - spotX) < 1.4f && Math.Abs(box.Spot.Z - spotZ) < 1.4f)) continue;
                    startingZombies.Add(new Spot(spotX, spotZ));
                }
            }

            if (plan.HasLadder) AddLadderTo(openings, x, z, width, depth);
            if (plan.Name != null) names.Add((plan.Name, x, z));
            Opening entrance = openings.First(one => !one.IsWindow);
            if (plan.Sign >= 0) SignAt(plan.Sign);
            else AddSignFor(plan.Place, x, z, width + 0.1f, depth + 0.1f, entrance);

            void SignAt(int name)
            {
                const float ahead = 0.25f;
                if (entrance.Side == Side.South) signBoards.Add((name, x + entrance.Offset, z - depth / 2f - ahead, true));
                if (entrance.Side == Side.West) signBoards.Add((name, x - width / 2f - ahead, z + entrance.Offset, false));
            }

            // ---- Helpers ----

            // Clockwise: what was in the south is in the west afterwards.
            void Turn()
            {
                int height = grid.Length, wide = grid[0].Length;
                var turned = new char[wide][];
                for (int row = 0; row < wide; row++)
                {
                    turned[row] = new char[height];
                    for (int column = 0; column < height; column++) turned[row][column] = grid[height - 1 - column][row];
                }

                grid = turned;
                doorsAt = doorsAt.Select(one => one.Side == Side.South ? (Side.West, one.At, one.IsGate) : one.Side == Side.North ? (Side.East, one.At, one.IsGate)
                    : one.Side == Side.West ? (Side.North, height - one.At, one.IsGate) : (Side.South, height - one.At, one.IsGate)).ToList();
            }

            float OffsetOf(Side side, float at) => side == Side.North || side == Side.South ? at * unit - width / 2f : depth / 2f - at * unit;

            int OuterRegion(Side side, int at)
            {
                at = Math.Max(0, Math.Min(at, (side == Side.North || side == Side.South ? columns : rows) - 1));
                return side == Side.North ? regions[0, at] : side == Side.South ? regions[rows - 1, at] : side == Side.West ? regions[at, 0] : regions[at, columns - 1];
            }

            List<(int, int, bool, int, int, int)> FindBorders()
            {
                var found = new List<(int, int, bool, int, int, int)>();
                for (int line = 1; line < rows; line++) Scan(columns, line, true, at => (regions[line - 1, at], regions[line, at]));
                for (int line = 1; line < columns; line++) Scan(rows, line, false, at => (regions[at, line - 1], regions[at, line]));
                return found;

                void Scan(int length, int line, bool alongX, Func<int, (int, int)> sides)
                {
                    for (int from = 0; from < length;)
                    {
                        (int one, int other) = sides(from);
                        int to = from;
                        while (to < length && sides(to) == (one, other)) to++;
                        if (one != other) found.Add((one, other, alongX, line, from, to));
                        from = to;
                    }
                }
            }

            void Open((int One, int Other, bool AlongX, int Line, int From, int To) border)
            {
                float length = border.To - border.From;
                // Halls are open to each other as wide as they are.
                bool isWide = IsHall(border.One) && IsHall(border.Other);
                holes.Add((border.AlongX, border.Line, (border.From + border.To) / 2f, isWide ? length * unit - 0.6f : length > 1f ? GapWidth : 1.4f));
                if (isWide) return;
                float at = (border.From + border.To) / 2f, line = border.Line * unit;
                // The joined one is where somebody comes from.
                bool isOtherNew = joined.Contains(border.One);
                RoomKind beyond = KindAt(isOtherNew ? border.Other : border.One);
                float side = isOtherNew ? 1f : -1f;
                if (KindAt(border.One) == RoomKind.Cell || KindAt(border.Other) == RoomKind.Cell) return;
                float x0 = border.AlongX ? west + at * unit : west + line, z0 = border.AlongX ? north - line : north - at * unit;
                AddInnerDoor(x0, z0, border.AlongX, length > 1f ? GapWidth : 1.4f, InnerDoorChance(beyond), border.AlongX ? 0f : side, border.AlongX ? -side : 0f, seed + border.Line * 13 + border.From * 7 + (border.AlongX ? 1 : 0));
            }

            void BuildInnerWalls()
            {
                // Where a wall along x touches a corner of the squares, it also fills the corner.
                bool IsWallAlongX(int line, int at) => at >= 0 && at < columns && regions[line - 1, at] != regions[line, at];
                bool IsCorner(int column, int line) => line > 0 && line < rows && (IsWallAlongX(line, column - 1) || IsWallAlongX(line, column));

                foreach ((int one, int other, bool alongX, int line, int from, int to) in borders)
                {
                    bool isBars = KindAt(one) == RoomKind.Cell && IsHall(other) || KindAt(other) == RoomKind.Cell && IsHall(one);
                    if (alongX)
                    {
                        // Another wall goes on here, so this one ends exactly at the line.
                        float start = west + from * unit + (from == 0 ? half : IsWallAlongX(line, from - 1) ? 0f : -half);
                        float end = west + to * unit + (to == columns ? -half : IsWallAlongX(line, to) ? 0f : half);
                        Cut(true, line, north - line * unit, start, end, isBars);
                    }
                    else
                    {
                        // From the north to the south, in pieces between the corners.
                        for (int top = from; top < to;)
                        {
                            int low = top + 1;
                            while (low < to && !IsCorner(line, low)) low++;
                            float start = north - low * unit + (low == rows || IsCorner(line, low) ? half : 0f);
                            float end = north - top * unit - (top == 0 || IsCorner(line, top) ? half : 0f);
                            Cut(false, line, west + line * unit, start, end, isBars);
                            top = low;
                        }
                    }
                }
            }

            void Cut(bool alongX, int line, float across, float start, float end, bool isBars)
            {
                foreach ((float from, float to) in holes.Where(hole => hole.AlongX == alongX && hole.Line == line)
                    .Select(hole => alongX ? (west + hole.At * unit - hole.Width / 2f, west + hole.At * unit + hole.Width / 2f) : (north - hole.At * unit - hole.Width / 2f, north - hole.At * unit + hole.Width / 2f))
                    .OrderBy(hole => hole.Item1))
                {
                    if (to <= start || from >= end) continue;
                    Piece(start, from);
                    start = to;
                }

                Piece(start, end);

                void Piece(float from, float to)
                {
                    if (to - from < 0.05f) return;
                    float middle = (from + to) / 2f, length = to - from;
                    if (isBars && length > 0.3f)
                    {
                        const float thin = 0.12f;
                        blocks.Add(new Block(BlockKind.CellBars, alongX ? middle : across, alongX ? across : middle, alongX ? length : thin, alongX ? thin : length, WallHeight - 0.02f, turn: (byte)(alongX ? 0 : 1)));
                    }
                    else if (alongX) AddWall(middle, across, length, WallThickness);
                    else AddWall(across, middle, WallThickness, length);
                }
            }
        }

        private static float InnerDoorChance(RoomKind beyond)
        {
            switch (beyond)
            {
                case RoomKind.Bath:
                case RoomKind.Armory:
                case RoomKind.Storage: return 0.95f;
                case RoomKind.Bedroom:
                case RoomKind.Office:
                case RoomKind.Ward:
                case RoomKind.Lockers:
                case RoomKind.Control:
                case RoomKind.Classroom: return 0.8f;
                default: return 0.3f;
            }
        }

        /// <summary>A door between two rooms, and sometimes somebody who stands right behind it.</summary>
        /// <param name="x">Middle of the gap.</param>
        /// <param name="z">Middle of the gap.</param>
        /// <param name="alongX">Which way its wall runs.</param>
        /// <param name="width">Of the gap.</param>
        /// <param name="chance">That there is one, from 0 to 1.</param>
        /// <param name="intoX">Into the room behind it.</param>
        /// <param name="intoZ">Into the room behind it.</param>
        /// <param name="seed">Of this gap.</param>
        private void AddInnerDoor(float x, float z, bool alongX, float width, float chance, float intoX, float intoZ, int seed)
        {
            const float ambushChance = 0.28f, behind = 1.05f;
            if (Roll(seed + 501) > chance) return;
            innerDoors.Add(new Doorway(x, z, alongX, OpeningStyle.Room, width));
            // The wall above it. It gets a frame by itself.
            blocks.Add(new Block(BlockKind.Wall, x, z, alongX ? width : WallThickness, alongX ? WallThickness : width, WallHeight - DoorHeight, DoorHeight));
            if (Roll(seed + 502) < ambushChance) startingZombies.Add(new Spot(x + intoX * behind, z + intoZ * behind));
        }

        private static List<(Side, float, bool)> ReadDoors(string text) => text.Split(' ').Select(word =>
        {
            Side side = word[0] == 'N' ? Side.North : word[0] == 'S' ? Side.South : word[0] == 'E' ? Side.East : Side.West;
            return (side, int.Parse(word.Substring(1).TrimEnd('g', 'c')) + (word.Contains("c") ? 0.5f : 0f), word.Contains("g"));
        }).ToList();

        /// <summary>Equal letters that touch are one region. Everything but halls has to be a rectangle.</summary>
        private static int[,] FindRegions(char[][] grid, out List<(char Letter, int West, int East, int North, int South)> parts)
        {
            int rows = grid.Length, columns = grid[0].Length;
            var regions = new int[rows, columns];
            for (int row = 0; row < rows; row++) for (int column = 0; column < columns; column++) regions[row, column] = -1;
            parts = new List<(char, int, int, int, int)>();
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    if (regions[row, column] >= 0) continue;
                    char letter = grid[row][column];
                    int number = parts.Count, west = column, east = column, north = row, south = row, size = 0;
                    var open = new Queue<(int Row, int Column)>();
                    Visit(row, column);
                    while (open.Count > 0)
                    {
                        (int r, int c) = open.Dequeue();
                        size++;
                        (west, east, north, south) = (Math.Min(west, c), Math.Max(east, c), Math.Min(north, r), Math.Max(south, r));
                        Visit(r + 1, c);
                        Visit(r - 1, c);
                        Visit(r, c + 1);
                        Visit(r, c - 1);
                    }

                    if (letter != '.' && size != (east - west + 1) * (south - north + 1)) throw new InvalidOperationException($"The room {letter} is not a rectangle");
                    parts.Add((letter, west, east + 1, north, south + 1));

                    void Visit(int r, int c)
                    {
                        if (r < 0 || c < 0 || r >= rows || c >= columns || regions[r, c] >= 0 || grid[r][c] != letter) return;
                        regions[r, c] = number;
                        open.Enqueue((r, c));
                    }
                }
            }

            return regions;
        }

        /// <summary>A hall of any outline as a few rectangles.</summary>
        private static IEnumerable<(int West, int East, int North, int South)> Split(int[,] regions, int region, int west, int east, int north, int south)
        {
            var done = new HashSet<(int, int)>();
            for (int row = north; row < south; row++)
            {
                for (int column = west; column < east; column++)
                {
                    if (!IsOpen(row, column)) continue;
                    int to = column, low = row;
                    while (to < east && IsOpen(row, to)) to++;
                    while (low < south && Enumerable.Range(column, to - column).All(at => IsOpen(low, at))) low++;
                    for (int r = row; r < low; r++) for (int c = column; c < to; c++) done.Add((r, c));
                    yield return (column, to, row, low);
                }
            }

            bool IsOpen(int row, int column) => regions[row, column] == region && !done.Contains((row, column));
        }

        /// <summary>On a wall without an opening there. The camera sees the south and the west side best.</summary>
        private void AddLadderTo(List<Opening> openings, float x, float z, float width, float depth)
        {
            foreach (Side side in new[] { Side.South, Side.West, Side.East, Side.North })
            {
                bool alongX = side == Side.South || side == Side.North;
                float length = alongX ? width : depth;
                foreach (float share in new[] { 0.42f, -0.42f, 0.3f, -0.3f, 0.15f, -0.15f, 0f })
                {
                    float offset = share * length;
                    if (openings.Any(one => one.Side == side && Math.Abs(one.Offset - offset) < one.Width / 2f + 1.1f)) continue;
                    float outward = side == Side.South || side == Side.West ? -1f : 1f;
                    float wallX = alongX ? x + offset : x + outward * (width + WallThickness) / 2f, wallZ = alongX ? z + outward * (depth + WallThickness) / 2f : z + offset;
                    AddLadder(wallX, wallZ, alongX ? 0f : -outward, alongX ? -outward : 0f);
                    return;
                }
            }

            throw new InvalidOperationException($"No wall of the building at {x}, {z} has room for a ladder");
        }

        /// <summary>Makes the roof of the last building one to stand on, and leads up to it.</summary>
        private void AddLadder(float x, float z, float directionX, float directionZ)
        {
            const float wide = 0.56f, thick = 0.08f, above = 0.9f;
            Block roof = roofs[roofs.Count - 1];
            roofs.RemoveAt(roofs.Count - 1);
            walkableRoofs.Add(roof);
            ladders.Add(new Climb(x, z, directionX, directionZ, RoofTop));
            bool alongX = directionX == 0f;
            byte turn = (byte)(directionZ > 0f ? 0 : directionX > 0f ? 1 : directionZ < 0f ? 2 : 3);
            const float away = 0.16f;
            details.Add(new Block(BlockKind.Ladder, x - directionX * away, z - directionZ * away, alongX ? wide : thick, alongX ? thick : wide, RoofTop + above, turn: turn));
            // Somebody lived up here for a while.
            if (ladders.Count % 2 == 0) AddLoot(Place.Camp, roof.X + (x < roof.X ? 1f : -1f) * (roof.Width / 2f - 1.3f), roof.Z + (z < roof.Z ? 1f : -1f) * (roof.Depth / 2f - 1.1f), RoofTop);
            // Solid, because people walk up here. More on a larger roof.
            int count = 2 + (int)(roof.Width * roof.Depth / 260f), seed = SeedOf(roof.X, roof.Z);
            for (int i = 0; i < count; i++)
            {
                float ventX = roof.X + roof.Width * ((i + 0.5f) / count - 0.5f) * 0.8f, ventZ = roof.Z + roof.Depth * (Roll(seed + i) - 0.5f) * 0.6f;
                // Not where somebody climbs onto it.
                if (Math.Abs(ventX - x) < 3f && Math.Abs(ventZ - z) < 3f) continue;
                blocks.Add(new Block(BlockKind.Vent, ventX, ventZ, 1.3f + 0.9f * Roll(seed + i + 9), 1f + 0.5f * Roll(seed + i + 19), 0.7f + 0.4f * Roll(seed + i + 29), RoofTop));
            }
        }

        /// <summary>The kitchen of a prison has food, and not guns.</summary>
        private static Place LootIn(RoomKind kind, Place place)
        {
            switch (kind)
            {
                case RoomKind.Kitchen:
                case RoomKind.Canteen:
                case RoomKind.Dining: return place == Place.Home ? Place.Home : Place.Diner;
                case RoomKind.Market:
                case RoomKind.Shop: return place == Place.GasStation ? Place.GasStation : Place.Market;
                case RoomKind.Ward:
                case RoomKind.Pharmacy: return place == Place.Hospital ? Place.Hospital : Place.Clinic;
                case RoomKind.CarBay: return Place.Garage;
                case RoomKind.Armory: return place == Place.Military ? Place.Military : Place.Police;
                case RoomKind.Racks: return Place.Warehouse;
                case RoomKind.Turbines:
                case RoomKind.Machines: return Place.Factory;
                default: return place;
            }
        }
    }
}

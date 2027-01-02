using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;

namespace ProjectZ.TownPlan
{
    /// <summary>What a room is for, which decides what stands in it.</summary>
    public enum RoomKind
    {
        Living,
        Kitchen,
        Bedroom,
        Bath,
        Office,
        Shop,
        Storage,
        Workshop,
        Ward,
        Classroom,
        Dining,
        Lockers,
        Barn,
        Chapel,

        /// <summary>A way between rooms, with little in it.</summary>
        Hall,
        Cell,
        OpenOffice,
        Reception,
        Library,
        Gym,
        Canteen,
        Machines,
        Racks,
        Control,
        Turbines,
        Pharmacy,
        Market,
        Clothing,
        CarBay,
        CarWash,
        Barracks,
        Armory
    }

    public sealed partial class TownLayout
    {
        /// <summary>The space between four walls.</summary>
        private readonly struct Room
        {
            public Room(RoomKind kind, float west, float east, float south, float north, float bottom)
            {
                Kind = kind;
                West = west;
                East = east;
                South = south;
                North = north;
                Bottom = bottom;
            }

            public RoomKind Kind { get; }
            public float West { get; }
            public float East { get; }
            public float South { get; }
            public float North { get; }
            public float Bottom { get; }
            public float X => (West + East) / 2f;
            public float Z => (South + North) / 2f;
            public float Width => East - West;
            public float Depth => North - South;
        }

        /// <summary>One piece of furniture: size along the wall, from the wall into the room, and up.</summary>
        private readonly struct Item
        {
            public Item(BlockKind kind, float width, float depth, float height, float chance = 1f)
            {
                Kind = kind;
                Width = width;
                Depth = depth;
                Height = height;
                Chance = chance;
            }

            public BlockKind Kind { get; }
            public float Width { get; }
            public float Depth { get; }
            public float Height { get; }
            public float Chance { get; }
        }

        private const float GapWidth = 1.8f;

        private readonly List<Room> rooms = new List<Room>();
        private readonly List<Block> details = new List<Block>();
        private readonly List<(Place, int)> searches = new List<(Place, int)>();
        private readonly List<(int, Block)> wallThings = new List<(int, Block)>();

        // Gaps in inner walls, which stay free.
        private readonly List<Spot> gaps = new List<Spot>();
        private readonly List<Spot> startingZombies = new List<Spot>();

        /// <summary>Rugs, papers and stains, which nobody bumps into. Their height is only that of a carpet.</summary>
        public IReadOnlyList<Block> Details => details;

        /// <summary>Furniture that can be searched: what it holds, and its number in Blocks.</summary>
        public IReadOnlyList<(Place Holds, int Block)> Searches => searches;

        /// <summary>Pictures, shelves and more, each with the number of its wall in Blocks, so that both hide together.</summary>
        public IReadOnlyList<(int Wall, Block Block)> WallThings => wallThings;

        /// <summary>Rocks and trees beyond the edge, where nobody gets to. They only have to look solid.</summary>
        public IReadOnlyList<Block> Wild { get; } = GrowWild();

        private static Block[] GrowWild()
        {
            var wild = new List<Block>();
            foreach (Shore shore in TownLand.Shores)
            {
                if (shore.IsWater) continue;
                const int rocks = 5;
                for (int i = 0; i < rocks; i++)
                {
                    float share = (i + 0.5f) / rocks, x = shore.FromX + (shore.ToX - shore.FromX) * share, z = shore.FromZ + (shore.ToZ - shore.FromZ) * share;
                    int seed = SeedOf(x, z);
                    float away = 1.2f + 1.4f * Roll(seed);
                    bool isTurned = shore.OutX != 0f;
                    wild.Add(new Block(BlockKind.Rock, x + shore.OutX * away, z + shore.OutZ * away, isTurned ? 2.8f : 4.6f, isTurned ? 4.6f : 2.8f, 1.8f + 1.3f * Roll(seed + 1),
                        turn: (byte)(isTurned ? 1 : 0)));
                }
            }

            for (int row = -2; row < TownLand.RowCount + 2; row++)
            {
                for (int column = -2; column < TownLand.Columns + 2; column++)
                {
                    // The water goes on beyond the map as well.
                    char edge = TownLand.Letter(Math.Max(0, Math.Min(TownLand.Columns - 1, column)), row);
                    if (TownLand.Letter(column, row) != '.' || edge == '~' || !IsNearLand(2)) continue;
                    // Dense at the edge, and thinner where hardly anybody sees it.
                    int count = IsNearLand(1) ? 9 : 5;
                    (float middleX, float middleZ) = TownLand.Middle(column, row);
                    for (int i = 0; i < count; i++)
                    {
                        int seed = column * 311 + row * 77 + i * 13 + 90000;
                        float x = middleX + (Roll(seed) - 0.5f) * TownLand.CellSize, z = middleZ + (Roll(seed + 1) - 0.5f) * TownLand.CellSize;
                        if (!TownLand.IsLand(x, z, 0f)) wild.Add(new Block(BlockKind.Tree, x, z, 0.5f, 0.5f, 3f));
                    }

                    bool IsNearLand(int distance)
                    {
                        for (int i = -distance; i <= distance; i++) for (int j = -distance; j <= distance; j++) if (TownLand.IsLand(TownLand.Letter(column + i, row + j))) return true;
                        return false;
                    }
                }
            }

            return wild.ToArray();
        }

        private static float Roll(int seed) => MeshShape.Noise(seed);

        private static int SeedOf(float x, float z) => (int)Math.Abs(x * 131f + z * 37f) + 7;

        /// <summary>
        /// A building with several rooms, loot, zombies and windows. The same place always gives the same
        /// building. One with more floors has a hall with the stairs along its front or north side.
        /// </summary>
        private void AddHouse(Place place, float x, float z, float width, float depth, Side front, int upperFloors, Look wall, Look roof, bool isSloped)
        {
            int seed = SeedOf(x, z);
            Paint(wall, roof, isSloped);
            Dress(place, wall, x, z, width, depth, front, isSloped);
            float west = x - width / 2f + WallThickness / 2f, east = x + width / 2f - WallThickness / 2f;
            float south = z - depth / 2f + WallThickness / 2f, north = z + depth / 2f - WallThickness / 2f;
            RoomKind[] kinds = KindsOf(place);
            var plan = new List<(float West, float East, float South, float North)>();
            // Places on the outer walls where an inner one meets them.
            var takenX = new List<float>();
            var takenZ = new List<float>();
            var walls = new List<(float X, float Z, float Width, float Depth)>();
            bool isHallNorth = front != Side.South;
            float stairsX = west + 1.9f;
            if (upperFloors > 0)
            {
                const float hall = 4.3f;
                float line = isHallNorth ? north - hall : south + hall;
                int count = width > 17f ? 3 : 2;
                takenZ.Add(line);
                for (int i = 0; i < count; i++)
                {
                    float from = west + (east - west) * i / count, to = west + (east - west) * (i + 1) / count;
                    plan.Add(isHallNorth ? (from, to, south, line) : (from, to, line, north));
                    if (i > 0)
                    {
                        takenX.Add(from);
                        walls.Add((from, isHallNorth ? (south + line) / 2f : (line + north) / 2f, WallThickness, isHallNorth ? line - south : north - line));
                    }
                }

                // One gap for each room.
                AddGapWall(line, west, east, plan.Select(part => (part.West + part.East) / 2f).ToArray(), true);
            }
            else if (width * depth < 45f || place == Place.Farm || place == Place.Church)
            {
                plan.Add((west, east, south, north));
            }
            else
            {
                float middle = west + (east - west) * (0.44f + 0.14f * Roll(seed + 1));
                takenX.Add(middle);
                AddGapWall(middle, south, north, new[] { south + 1.7f }, false);
                foreach ((float from, float to, int side) in new[] { (west, middle, 0), (middle, east, 1) })
                {
                    // At least one half is a large room.
                    if ((to - from) * depth < 38f || side == (seed & 1) && Roll(seed + 2) < 0.45f)
                    {
                        plan.Add((from, to, south, north));
                        continue;
                    }

                    float line = south + (north - south) * (0.5f + 0.1f * Roll(seed + 3 + side));
                    takenZ.Add(line);
                    AddGapWall(line, from, to, new[] { side == 0 ? from + 1.7f : to - 1.7f }, true);
                    plan.Add((from, to, south, line));
                    plan.Add((from, to, line, north));
                }
            }

            Opening door = PickDoor();
            var openings = new List<Opening> { door };
            if (width > 15f && upperFloors == 0) TryAddOpening(door.Side == Side.North ? Side.South : Side.North, 0.3f, 2f, false);
            foreach (Side side in new[] { Side.South, Side.North, Side.East, Side.West })
            {
                foreach (float share in new[] { -0.3f, 0.3f, 0f })
                {
                    if (openings.Count(one => one.IsWindow) < 4 && Roll(seed + (int)side * 7 + (int)(share * 10f) + 60) < 0.55f) TryAddOpening(side, share, 2f, true);
                }
            }

            openingStyle = OpeningModel.StyleOf(place);
            AddBuilding(x, z, width, depth, openings.OrderBy(one => one.Side).ThenBy(one => one.Offset).ToArray());
            foreach ((float wallX, float wallZ, float w, float d) in walls) AddWall(wallX, wallZ, w, d);
            if (upperFloors > 0)
            {
                // The same windows above, but none in the wall that the stairs follow.
                Side stairs = isHallNorth ? Side.North : Side.South;
                Opening[] above = openings.Where(one => one.IsWindow && one.Side != stairs).OrderBy(one => one.Side).ThenBy(one => one.Offset).ToArray();
                AddUpperFloors(upperFloors, stairs, stairsX, 1f, above);
                for (int floor = 1; floor <= upperFloors; floor++)
                {
                    foreach ((float wallX, float wallZ, float w, float d) in walls) AddWall(wallX, wallZ, w, d, floor * StoreyHeight);
                }
            }

            AddSignFor(place, x, z, width, depth, door);
            for (int floor = 0; floor <= upperFloors; floor++)
            {
                int first = rooms.Count;
                for (int i = 0; i < plan.Count; i++)
                {
                    float inside = WallThickness / 2f;
                    (float w, float e, float s, float n) = plan[i];
                    // The outer faces are exact already, and an inner wall takes half of its thickness.
                    rooms.Add(new Room(kinds[(i + floor + (seed & 1)) % kinds.Length], w > west ? w + inside : w, e < east ? e - inside : e,
                        s > south ? s + inside : s, n < north ? n - inside : n, floor * StoreyHeight));
                }

                for (int i = first; i < rooms.Count; i++)
                {
                    Room room = rooms[i];
                    int own = seed + i * 31 + floor * 5;
                    // Not every room is worth it.
                    if (i == first || Roll(own) < 0.42f) TryAddLoot(place, room, own);
                    if (Roll(own + 1) < 0.5f && room.Width > 2.6f && room.Depth > 2.6f)
                    {
                        // Beside the middle, where a table stands, and not in front of the box.
                        const float aside = 0.22f, besideBoxX = 1.4f, besideBoxZ = 1.2f;
                        foreach (float side in new[] { aside, -aside, 0f })
                        {
                            float spotX = room.X + room.Width * side, spotZ = room.Z - room.Depth * side;
                            if (loot.Any(box => Math.Abs(box.Spot.Y - room.Bottom) < 0.1f && Math.Abs(box.Spot.X - spotX) < besideBoxX && Math.Abs(box.Spot.Z - spotZ) < besideBoxZ)) continue;
                            startingZombies.Add(new Spot(spotX, spotZ, room.Bottom));
                            break;
                        }
                    }

                }
            }

            void AddGapWall(float line, float from, float to, float[] places, bool alongX)
            {
                foreach (float gap in places)
                {
                    Piece(from, gap - GapWidth / 2f);
                    from = gap + GapWidth / 2f;
                    gaps.Add(alongX ? new Spot(gap, line) : new Spot(line, gap));
                    int own = seed + (int)Math.Abs(gap * 31f + line * 17f);
                    float into = Roll(own + 7) < 0.5f ? 1f : -1f;
                    if (place != Place.Farm && place != Place.Church) AddInnerDoor(alongX ? gap : line, alongX ? line : gap, alongX, GapWidth, 0.6f, alongX ? 0f : into, alongX ? into : 0f, own);
                    if (upperFloors > 0) for (int i = 1; i <= upperFloors; i++) gaps.Add(new Spot(gap, line, i * StoreyHeight));
                }

                Piece(from, to);

                void Piece(float start, float end)
                {
                    if (end - start < 0.1f) return;
                    walls.Add(alongX ? ((start + end) / 2f, line, end - start, WallThickness) : (line, (start + end) / 2f, WallThickness, end - start));
                }
            }

            Opening PickDoor()
            {
                bool alongX = front == Side.North || front == Side.South;
                float length = alongX ? width : depth;
                if (upperFloors > 0)
                {
                    // Next to the stairs, or into the hall at its end.
                    return alongX ? Door(front, width / 2f - 2.6f, 2f) : Door(front, (north - 1.8f - 1.25f) - z, 2f);
                }

                foreach (float share in new[] { 0.24f, -0.24f, 0.32f, -0.32f, 0.12f, -0.12f, 0f })
                {
                    if (IsClear(front, share * length, 1.35f)) return Door(front, share * length, 2f);
                }

                return Door(front, 0.24f * length, 2f);
            }

            bool IsClear(Side side, float offset, float margin)
            {
                bool alongX = side == Side.North || side == Side.South;
                float at = (alongX ? x : z) + offset, length = alongX ? width : depth;
                if (Math.Abs(offset) + margin > length / 2f - 0.2f) return false;
                return (alongX ? takenX : takenZ).All(line => Math.Abs(line - at) > margin);
            }

            void TryAddOpening(Side side, float share, float size, bool isWindow)
            {
                bool alongX = side == Side.North || side == Side.South;
                float offset = share * (alongX ? width : depth);
                if (!IsClear(side, offset, size / 2f + 0.35f)) return;
                if (openings.Any(one => one.Side == side && Math.Abs(one.Offset - offset) < size + 0.9f)) return;
                openings.Add(new Opening(side, offset, size, isWindow));
            }
        }

        private static RoomKind[] KindsOf(Place place)
        {
            switch (place)
            {
                case Place.Home:
                case Place.Apartment: return new[] { RoomKind.Living, RoomKind.Kitchen, RoomKind.Bedroom, RoomKind.Bath };
                case Place.Motel: return new[] { RoomKind.Bedroom, RoomKind.Bath, RoomKind.Bedroom, RoomKind.Living };
                case Place.Market:
                case Place.MarketShelf:
                case Place.GasStation: return new[] { RoomKind.Shop, RoomKind.Storage, RoomKind.Shop, RoomKind.Office };
                case Place.Clinic:
                case Place.Hospital: return new[] { RoomKind.Ward, RoomKind.Office, RoomKind.Ward, RoomKind.Storage };
                case Place.Police:
                case Place.Checkpoint: return new[] { RoomKind.Office, RoomKind.Lockers, RoomKind.Office, RoomKind.Storage };
                case Place.Military: return new[] { RoomKind.Lockers, RoomKind.Storage };
                case Place.School: return new[] { RoomKind.Classroom, RoomKind.Office };
                case Place.Diner: return new[] { RoomKind.Dining, RoomKind.Kitchen, RoomKind.Storage };
                case Place.Garage: return new[] { RoomKind.Workshop, RoomKind.Storage, RoomKind.Office };
                case Place.Warehouse:
                case Place.Factory: return new[] { RoomKind.Storage, RoomKind.Workshop, RoomKind.Office };
                case Place.Farm: return new[] { RoomKind.Barn };
                case Place.Church: return new[] { RoomKind.Chapel };
                default: return new[] { RoomKind.Living, RoomKind.Bedroom, RoomKind.Storage };
            }
        }

        private void AddSignFor(Place place, float x, float z, float width, float depth, Opening door)
        {
            int name = Array.IndexOf(new[]
            {
                Place.Market, Place.Clinic, Place.Police, Place.School, Place.GasStation, Place.Warehouse, Place.Apartment, Place.Motel,
                Place.Hospital, Place.Factory, Place.Garage, Place.Diner
            }, place);
            // The camera looks from the southwest, so the others would never be seen.
            if (name < 0 || door.Side != Side.South && door.Side != Side.West) return;
            const float ahead = 0.25f;
            signBoards.Add(door.Side == Side.South ? (name, x + door.Offset, z - depth / 2f - ahead, true) : (name, x - width / 2f - ahead, z + door.Offset, false));
        }

        /// <summary>In a corner, with its back to the north or south wall.</summary>
        private void TryAddLoot(Place place, Room room, int seed)
        {
            Block[] near = Near(room);
            Watch(room);
            for (int i = 0; i < 8; i++)
            {
                bool isNorth = (i + seed) % 2 == 0, isEast = (i / 2 + seed / 3) % 2 == 0;
                // A little further on each floor, because boxes are told apart by their place on the map.
                float aside = 0.75f + i / 4 * 1.3f + room.Bottom * 0.05f;
                float x = isEast ? room.East - aside : room.West + aside;
                float z = isNorth ? room.North - 0.5f : room.South + 0.5f;
                (float width, float _, float depth) = FurnitureModel.LootSize(place, new Spot(x, z, room.Bottom));
                if (!Fits(near, x, z, width, depth, 0f, isNorth ? -1f : 1f)) continue;
                loot.Add((place, new Spot(x, z, room.Bottom)));
                return;
            }
        }

        private void FurnishEverything()
        {
            SortBlocks();
            for (int i = 0; i < rooms.Count; i++)
            {
                int first = blocks.Count;
                Furnish(rooms[i], SeedOf(rooms[i].X, rooms[i].Z) + (int)rooms[i].Bottom * 3 + i);
                // Outside everything is only scenery.
                Room room = rooms[i];
                int[] holding = Enumerable.Range(first, blocks.Count - first).Where(j => HeldBy(blocks[j].Kind, room.Kind) != null).ToArray();
                // In a small room one thing can stand in front of another, and then it only looks nice.
                if (holding.Length > 0 && room.Width * room.Depth < CrampedArea) holding = FindReachable(room, holding);
                foreach (int j in holding) searches.Add((HeldBy(blocks[j].Kind, room.Kind).Value, j));
            }
        }

        private const float CrampedArea = 60f;

        private int[] FindReachable(Room room, int[] numbers)
        {
            const float arm = 0.72f;
            List<(float X, float Z)> ways = kept.Select(one => (one.X, one.Z)).ToList();
            var sides = new Dictionary<int, (float X, float Z)[]>();
            foreach (int number in numbers)
            {
                Block block = blocks[number];
                float x = block.Width / 2f + arm, z = block.Depth / 2f + arm;
                // Not through the wall behind it.
                sides.Add(number, new[] { (block.X + x, block.Z), (block.X - x, block.Z), (block.X, block.Z + z), (block.X, block.Z - z) }
                    .Where(side => Math.Abs(side.Item1 - room.X) < room.Width / 2f - 0.5f && Math.Abs(side.Item2 - room.Z) < room.Depth / 2f - 0.5f).ToArray());
                ways.AddRange(sides[number]);
            }

            HashSet<(float X, float Z)> open = FindOpen(room, NumbersAround(room).Select(i => blocks[i]).Concat(numbers.Select(i => blocks[i])).ToList(), ways);
            return numbers.Where(number => sides[number].Any(open.Contains)).ToArray();
        }

        // Everything that stood before the furniture, by squares. Each room only asks for its own.
        private const float SquareSize = 16f;
        private readonly Dictionary<(int, int), List<int>> squares = new Dictionary<(int, int), List<int>>();

        private void SortBlocks()
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                for (int column = ToSquare(block.X - block.Width / 2f); column <= ToSquare(block.X + block.Width / 2f); column++)
                {
                    for (int row = ToSquare(block.Z - block.Depth / 2f); row <= ToSquare(block.Z + block.Depth / 2f); row++)
                    {
                        if (!squares.TryGetValue((column, row), out List<int> list)) squares.Add((column, row), list = new List<int>());
                        list.Add(i);
                    }
                }
            }
        }

        private static int ToSquare(float place) => (int)Math.Floor(place / SquareSize);

        /// <summary>The numbers of the blocks around a room, in order.</summary>
        private List<int> NumbersAround(Room room)
        {
            const float margin = 1f;
            var found = new SortedSet<int>();
            for (int column = ToSquare(room.West - margin); column <= ToSquare(room.East + margin); column++)
            {
                for (int row = ToSquare(room.South - margin); row <= ToSquare(room.North + margin); row++) if (squares.TryGetValue((column, row), out List<int> list)) found.UnionWith(list);
            }

            return found.Where(i => IsNear(blocks[i], room)).ToList();
        }

        private static Place? HeldBy(BlockKind kind, RoomKind room)
        {
            switch (kind)
            {
                case BlockKind.Refrigerator:
                case BlockKind.Freezer:
                case BlockKind.Vending:
                case BlockKind.KitchenSink:
                case BlockKind.CounterRow: return Place.Fridge;
                case BlockKind.Cupboard: return room == RoomKind.Bath || room == RoomKind.Ward ? Place.Medicine : Place.Fridge;
                case BlockKind.Basin: return Place.Medicine;
                case BlockKind.Wardrobe:
                case BlockKind.BlanketChest:
                case BlockKind.CoatRack:
                case BlockKind.Basket:
                case BlockKind.ClothesRack:
                case BlockKind.Washer: return Place.Closet;
                case BlockKind.Dresser:
                case BlockKind.Nightstand:
                case BlockKind.OfficeDesk:
                case BlockKind.FileCabinet:
                case BlockKind.Cubicle:
                case BlockKind.Checkout:
                case BlockKind.Register: return Place.Drawers;
                case BlockKind.ToolChest:
                case BlockKind.Workbench:
                case BlockKind.MetalRack:
                case BlockKind.TallRack:
                case BlockKind.Boxes: return Place.Tools;
                case BlockKind.LockerRow:
                case BlockKind.GunRack: return Place.Lockers;
                case BlockKind.ShopRack: return room == RoomKind.Pharmacy ? Place.Medicine : Place.MarketShelf;
                default: return null;
            }
        }

        private void Furnish(Room room, int seed)
        {
            List<int> numbers = NumbersAround(room);
            List<Block> near = numbers.Select(i => blocks[i]).ToList();
            int[] wallsAround = numbers.Where(i => blocks[i].Kind == BlockKind.Wall).ToArray();
            // What lies on the floor of this room.
            int firstDetail = details.Count;
            bool IsTaken(float x, float z, float size) => details.Skip(firstDetail).Any(other => Overlaps(other.X, other.Z, other.Width, other.Depth, x, z, size, size, 0f));
            // Only those of this room, because every try asks them.
            Watch(room);
            int first = blocks.Count;
            // Ways that were open before the furniture came, and must stay open.
            List<(float X, float Z)> ways = kept.Select(one => (one.X, one.Z)).Concat(boxes.Select(box => (box.X, box.Z + (box.Z > room.Z ? -1.2f : 1.2f)))).ToList();
            HashSet<(float X, float Z)> open = FindOpen(room, near, ways);
            PutInTheMiddle(room, near, seed);
            while (blocks.Count > first && !IsStillOpen())
            {
                near.RemoveAt(near.Count - 1);
                blocks.RemoveAt(blocks.Count - 1);
            }

            float area = room.Width * room.Depth;
            int left = Math.Max(3, (int)(area / (room.Kind == RoomKind.Dining || room.Kind == RoomKind.Shop ? 4.6f : 3.4f)));
            // Large rooms only have so much wall.
            left = Math.Min(left, (int)((room.Width + room.Depth) * 2f / (room.Kind == RoomKind.Hall ? 6f : 2.4f)) + 1);
            Item[] items = ItemsOf(room.Kind);
            for (int i = 0; left > 0 && i < items.Length * 3; i++)
            {
                Item item = items[i % items.Length];
                int own = seed + i * 17;
                // The second and third time only some things come again.
                if (Roll(own) > item.Chance * (i < items.Length ? 1f : 0.35f)) continue;
                int refused = 0;
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    int side = (int)(Roll(own + attempt * 3 + 1) * 3.99f);
                    float along = Roll(own + attempt * 3 + 2);
                    if (!TryPutAtWall(room, near, item, side, along)) continue;
                    if (IsStillOpen())
                    {
                        left--;
                        break;
                    }

                    near.RemoveAt(near.Count - 1);
                    blocks.RemoveAt(blocks.Count - 1);
                    // It hardly fits anywhere.
                    if (++refused > 3) break;
                }
            }

            bool IsStillOpen()
            {
                List<(float X, float Z)> fronts = blocks.Skip(first).Where(block => HeldBy(block.Kind, room.Kind) != null).Select(FrontOf).ToList();
                HashSet<(float X, float Z)> now = FindOpen(room, near, open.Concat(fronts).ToList());
                return open.All(now.Contains) && fronts.All(now.Contains);
            }

            (float X, float Z) FrontOf(Block block)
            {
                const float ahead = 0.6f;
                float x = block.Turn == 1 ? -1f : block.Turn == 3 ? 1f : 0f, z = block.Turn == 0 ? -1f : block.Turn == 2 ? 1f : 0f;
                return (block.X + x * (block.Width / 2f + ahead), block.Z + z * (block.Depth / 2f + ahead));
            }

            if (area > 12f && Roll(seed + 900) < 0.6f && (room.Kind == RoomKind.Living || room.Kind == RoomKind.Bedroom))
            {
                details.Add(new Block(BlockKind.Rug, room.X, room.Z, Math.Min(3.2f, room.Width * 0.55f), Math.Min(2.2f, room.Depth * 0.5f), 0.012f, room.Bottom));
            }

            for (int i = 0; i < area / 16f; i++)
            {
                float x = room.West + 0.7f + Roll(seed + i * 5 + 700) * (room.Width - 1.4f), z = room.South + 0.7f + Roll(seed + i * 5 + 701) * (room.Depth - 1.4f);
                BlockKind kind = Roll(seed + i * 5 + 702) < 0.3f ? BlockKind.Stain : BlockKind.Papers;
                // Two at the same height would flicker.
                const float size = 1.7f;
                if (IsTaken(x, z, size)) continue;
                details.Add(new Block(kind, x, z, size, size, 0.012f, room.Bottom));
            }

            // What people dropped on their way out.
            BlockKind[] dropped = room.Kind == RoomKind.Living || room.Kind == RoomKind.Bedroom || room.Kind == RoomKind.Bath
                ? new[] { BlockKind.Clothes, BlockKind.Bottles, BlockKind.Books } : new[] { BlockKind.Bottles, BlockKind.Books };
            for (int i = 0; i < area / 9f; i++)
            {
                const float size = 0.8f;
                int own = seed + i * 7 + 1300;
                float x = room.West + 0.5f + Roll(own) * (room.Width - 1f), z = room.South + 0.5f + Roll(own + 1) * (room.Depth - 1f);
                if (near.Any(block => Overlaps(block.X, block.Z, block.Width, block.Depth, x, z, size, size, 0f))
                    || boxes.Any(box => Overlaps(box.X, box.Z, LootWidth, LootDepth, x, z, size, size, 0f))
                    || IsTaken(x, z, size)) continue;
                details.Add(new Block(dropped[(int)(Roll(own + 2) * (dropped.Length - 0.01f))], x, z, size, size, 0.3f, room.Bottom, turn: (byte)(Roll(own + 3) * 3.99f)));
            }

            DecorateWalls(room, near, wallsAround, seed + 1700);
        }

        // Used again for every try, because there are thousands.
        private bool[] closed = new bool[0];
        private bool[] visited = new bool[0];
        private int[] queue = new int[0];

        /// <summary>The most of some places in a room between which somebody can walk.</summary>
        private HashSet<(float X, float Z)> FindOpen(Room room, List<Block> near, List<(float X, float Z)> places)
        {
            const float cell = 0.2f, body = 0.6f, edge = 0.3f;
            var found = new HashSet<(float X, float Z)>();
            int columns = (int)(room.Width / cell) + 1, lines = (int)(room.Depth / cell) + 1, size = columns * lines;
            if (closed.Length < size) (closed, visited, queue) = (new bool[size], new bool[size], new int[size]);
            // The edges are always closed, so nothing walks out of the array.
            for (int i = 0; i < size; i++)
            {
                float x = i % columns * cell, z = i / columns * cell;
                closed[i] = x < edge || x > room.Width - edge || z < edge || z > room.Depth - edge;
            }

            foreach (Block block in near) Close(block.X, block.Z, block.Width, block.Depth);
            foreach (Spot box in boxes) Close(box.X, box.Z, LootWidth, LootDepth);

            foreach ((float X, float Z) from in places)
            {
                if (found.Contains(from)) continue;
                Array.Clear(visited, 0, size);
                int first = 0, last = 0;
                foreach (int start in Around(from)) Visit(start);
                while (first < last)
                {
                    int at = queue[first++];
                    Visit(at + 1);
                    Visit(at - 1);
                    Visit(at + columns);
                    Visit(at - columns);
                }

                HashSet<(float X, float Z)> together = places.Where(place => Around(place).Any(at => visited[at])).ToHashSet();
                if (together.Count > found.Count) found = together;
                if (found.Count * 2 > places.Count) break;

                void Visit(int at)
                {
                    if (closed[at] || visited[at]) return;
                    visited[at] = true;
                    queue[last++] = at;
                }
            }

            return found;

            void Close(float middleX, float middleZ, float width, float depth)
            {
                float halfX = width / 2f + body, halfZ = depth / 2f + body, x = middleX - room.West, z = middleZ - room.South;
                for (int j = Math.Max(0, (int)Math.Ceiling((z - halfZ) / cell)); j < lines && j * cell < z + halfZ; j++)
                {
                    for (int i = Math.Max(0, (int)Math.Ceiling((x - halfX) / cell)); i < columns && i * cell < x + halfX; i++) closed[j * columns + i] = true;
                }
            }

            // Doors and gaps lie in the wall, a little outside.
            IEnumerable<int> Around((float X, float Z) place)
            {
                int column = (int)Math.Round((Math.Max(room.West + 0.6f, Math.Min(room.East - 0.6f, place.X)) - room.West) / cell);
                int line = (int)Math.Round((Math.Max(room.South + 0.6f, Math.Min(room.North - 0.6f, place.Z)) - room.South) / cell);
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) yield return (line + j) * columns + column + i;
            }
        }

        /// <summary>Only the north and the east wall, because the camera sees the others from outside.</summary>
        private void DecorateWalls(Room room, List<Block> near, int[] wallsAround, int seed)
        {
            int firstThing = wallThings.Count;
            bool isHome = room.Kind == RoomKind.Living || room.Kind == RoomKind.Bedroom || room.Kind == RoomKind.Dining || room.Kind == RoomKind.Chapel;
            (BlockKind Kind, float Width, float Depth, float Height, float Up)[] things = isHome
                ? new[] { (BlockKind.Picture, 0.8f, 0.05f, 0.6f, 1.45f), (BlockKind.WallShelf, 1f, 0.24f, 0.4f, 1.4f), (BlockKind.Radiator, 1f, 0.12f, 0.6f, 0.12f), (BlockKind.WallClock, 0.36f, 0.06f, 0.36f, 1.75f), (BlockKind.Picture, 0.5f, 0.05f, 0.65f, 1.4f), (BlockKind.Poster, 0.6f, 0.02f, 0.85f, 1.25f) }
                : new[] { (BlockKind.NoticeBoard, 1.2f, 0.05f, 0.75f, 1.3f), (BlockKind.Radiator, 1f, 0.12f, 0.6f, 0.12f), (BlockKind.WallShelf, 1f, 0.24f, 0.4f, 1.4f), (BlockKind.Poster, 0.6f, 0.02f, 0.85f, 1.25f), (BlockKind.WallClock, 0.36f, 0.06f, 0.36f, 1.75f) };
            for (byte side = 0; side < 2; side++)
            {
                float length = side == 0 ? room.Width : room.Depth;
                int count = Math.Max(1, (int)(length / 1.7f));
                for (int i = 0; i < count; i++)
                {
                    int own = seed + side * 71 + i * 5;
                    (BlockKind kind, float width, float depth, float height, float up) = things[(i + (int)(Roll(own) * 2.99f)) % things.Length];
                    float along = (i + 0.3f + 0.4f * Roll(own + 1)) * length / count;
                    float w = side == 0 ? width : depth, d = side == 0 ? depth : width;
                    float x = side == 0 ? room.West + along : room.East - depth / 2f - 0.005f, z = side == 0 ? room.North - depth / 2f - 0.005f : room.South + along;
                    float bottom = room.Bottom + up;
                    // Not behind tall furniture.
                    if (near.Any(block => block.Kind != BlockKind.Wall && block.Bottom < bottom + height && block.Bottom + block.Height + 0.25f > bottom && Overlaps(block.X, block.Z, block.Width, block.Depth, x, z, w, d, 0.08f))
                        || boxes.Any(box => Overlaps(box.X, box.Z, LootWidth, LootDepth, x, z, w, d, 0.1f))
                        || wallThings.Skip(firstThing).Any(other => Math.Abs(other.Item2.Bottom - bottom) < 1.5f && Overlaps(other.Item2.X, other.Item2.Z, other.Item2.Width, other.Item2.Depth, x, z, w, d, 0.1f))) continue;
                    // A whole piece of wall behind all of it, and no window.
                    int wall = Array.FindIndex(wallsAround, number => IsBehind(blocks[number]));
                    bool IsBehind(Block block) => block.Bottom < room.Bottom + 0.1f && block.Bottom + block.Height > bottom + height
                        && block.Bottom > room.Bottom - 0.1f
                        && (side == 0 ? Math.Abs(block.Z - block.Depth / 2f - room.North) < 0.03f && Math.Abs(block.X - x) < (block.Width - width) / 2f - 0.05f
                            : Math.Abs(block.X - block.Width / 2f - room.East) < 0.03f && Math.Abs(block.Z - z) < (block.Depth - width) / 2f - 0.05f);
                    if (wall < 0) continue;
                    wall = wallsAround[wall];
                    // Only outer walls have boarded windows. A radiator goes below one.
                    float whole = side == 0 ? blocks[wall].Width : blocks[wall].Depth, at = side == 0 ? x - blocks[wall].X : z - blocks[wall].Z;
                    if (blocks[wall].Look != Look.None && kind != BlockKind.Radiator
                        && TownModel.BoardedWindows(whole).Any(middle => Math.Abs(middle - at) < (TownModel.BoardedWidth + width) / 2f + 0.15f)) continue;
                    wallThings.Add((wall, new Block(kind, x, z, w, d, height, bottom, turn: side)));
                }
            }
        }

        /// <summary>Tables with chairs, desks of a class, benches of a chapel, or a large machine.</summary>
        private void PutInTheMiddle(Room room, List<Block> near, int seed)
        {
            switch (room.Kind)
            {
                case RoomKind.Cell:
                    // The bed in the corner that is the farthest from the bars.
                    (float wayX, float wayZ, float _) = kept.Count > 0 ? kept[0] : (room.West, room.Z, 0f);
                    bool isFromSide = Math.Min(Math.Abs(wayX - room.West), Math.Abs(wayX - room.East)) < Math.Min(Math.Abs(wayZ - room.South), Math.Abs(wayZ - room.North));
                    float bedX = isFromSide ? wayX < room.X ? room.East - 0.57f : room.West + 0.57f : seed % 2 == 0 ? room.East - 0.57f : room.West + 0.57f;
                    float bedZ = isFromSide ? seed % 2 == 0 ? room.North - 1.07f : room.South + 1.07f : wayZ < room.Z ? room.North - 1.07f : room.South + 1.07f;
                    if (IsFree(near, bedX, bedZ, 1.05f, 2.05f, 0.01f)) Add(new Block(BlockKind.BunkBed, bedX, bedZ, 1.05f, 2.05f, 1.75f, room.Bottom, turn: (byte)(bedZ > room.Z ? 0 : 2)));
                    break;

                case RoomKind.Canteen:
                    Grid(4.1f, 3.4f, 2.2f, (x, z) => TryPut(x, z, BlockKind.CanteenTable, 2.4f, 1.75f, 0.8f, 0));
                    break;

                case RoomKind.OpenOffice:
                    Grid(2.6f, 3f, 1.9f, (x, z) => TryPut(x, z, BlockKind.Cubicle, 1.7f, 1.6f, 1.3f, 0));
                    break;

                case RoomKind.Library:
                    Grid(3.6f, 2f, 1.7f, (x, z) => TryPut(x, z, BlockKind.Bookshelf, 2.3f, 0.45f, 2f, 0));
                    break;

                case RoomKind.Gym:
                    // A court with two baskets, and weights in a row next to it.
                    TryPut(room.X, room.North - 0.75f, BlockKind.Hoop, 1.7f, 1.3f, 2.9f, 0, 0.02f);
                    TryPut(room.X, room.South + 0.75f, BlockKind.Hoop, 1.7f, 1.3f, 2.9f, 2, 0.02f);
                    for (float z = room.South + 3.4f; z < room.North - 3f; z += 2.6f) TryPut(room.East - 0.85f, z, BlockKind.WeightBench, 1.6f, 1.5f, 1.15f, 1, 0.05f);
                    break;

                case RoomKind.Machines:
                    Grid(7.4f, 6f, 3.2f, (x, z) =>
                    {
                        TryPut(x, z - 1.5f, BlockKind.Conveyor, 5.6f, 1.05f, 0.95f, 0);
                        foreach (float side in new[] { -1f, 1f }) if (Roll(seed + (int)(x * 7f + z * 3f + side)) < 0.8f) TryPut(x + side * 1.75f, z + 1.35f, BlockKind.Press, 2.1f, 1.6f, 2.5f, 0);
                    });
                    break;

                case RoomKind.Racks:
                    Grid(4f, 3.3f, 2f, (x, z) => TryPut(x, z, BlockKind.TallRack, 2.9f, 1.1f, 2.7f, 0));
                    break;

                case RoomKind.Turbines:
                    Grid(8.8f, 5f, 3.8f, (x, z) => TryPut(x, z, BlockKind.Turbine, 6.4f, 2.5f, 2.8f, 0));
                    break;

                case RoomKind.Control:
                    Grid(2.5f, 2.6f, 2f, (x, z) => TryPut(x, z, BlockKind.Console, 2f, 0.9f, 1.3f, 0));
                    break;

                case RoomKind.Market:
                    PutCheckouts();
                    Grid(3.6f, 2.8f, 2.2f, (x, z) => TryPut(x, z, BlockKind.ShopRack, 2.6f, 0.85f, 1.6f, 0));
                    break;

                case RoomKind.Clothing:
                    Grid(2.9f, 2.3f, 1.9f, (x, z) => TryPut(x, z, BlockKind.ClothesRack, 1.7f, 0.6f, 1.55f, 0));
                    break;

                case RoomKind.Pharmacy:
                    Grid(3.3f, 2.4f, 1.9f, (x, z) => TryPut(x, z, BlockKind.ShopRack, 2f, 0.6f, 1.7f, 0));
                    break;

                case RoomKind.CarBay:
                    Grid(5.4f, 7f, 3f, (x, z) => TryPut(x, z, BlockKind.CarLift, 2.9f, 4.6f, 1.95f, 0));
                    break;

                case RoomKind.CarWash:
                    bool isAlongX = room.Width > room.Depth;
                    for (float along = -2.6f; along < 3f; along += 2.6f)
                    {
                        foreach (float side in new[] { -1f, 1f })
                        {
                            float across = side * ((isAlongX ? room.Depth : room.Width) / 2f - 0.5f);
                            TryPut(room.X + (isAlongX ? along : across), room.Z + (isAlongX ? across : along), BlockKind.WashBrush, 0.9f, 0.9f, 2.4f, 0, 0.02f);
                        }
                    }

                    break;

                case RoomKind.Barracks:
                    Grid(2.5f, 3.6f, 1.9f, (x, z) => TryPut(x, z, BlockKind.BunkBed, 1.05f, 2.05f, 1.75f, 0));
                    break;

                case RoomKind.Kitchen:
                case RoomKind.Living:
                    if (Math.Min(room.Width, room.Depth) > 4.6f) PutTable(room.X, room.Z, room.Kind == RoomKind.Kitchen);
                    break;

                case RoomKind.Dining:
                    Grid(2.9f, 2.7f, 1.6f, (x, z) => PutTable(x, z, true));
                    break;

                case RoomKind.Classroom:
                    Grid(2.6f, 1.9f, 1.6f, (x, z) => TryPut(x, z, BlockKind.SchoolDesk, 1.2f, 0.95f, 0.8f, 2));
                    break;

                case RoomKind.Shop:
                    if (room.Width > 7f && room.Depth > 6f) Grid(3.4f, 3.6f, 2f, (x, z) => TryPut(x, z, BlockKind.ShopRack, 2f, 0.8f, 1.5f, 0));
                    break;

                case RoomKind.Storage:
                case RoomKind.Workshop:
                    if (room.Width > 7f && room.Depth > 7f)
                    {
                        Grid(4.2f, 4f, 2.4f, (x, z) =>
                        {
                            int own = seed + (int)(x * 7f + z * 3f);
                            if (Roll(own) < 0.35f) return;
                            if (room.Kind == RoomKind.Workshop) TryPut(x, z, BlockKind.Machine, 1.7f, 1.3f, 1.7f, (int)(Roll(own + 1) * 3.99f));
                            else TryPut(x, z, Roll(own + 1) < 0.5f ? BlockKind.Pallet : BlockKind.MetalRack, 1.7f, Roll(own + 1) < 0.5f ? 1.3f : 0.7f, Roll(own + 1) < 0.5f ? 1.2f : 2f, 0);
                        });
                    }

                    break;

                case RoomKind.Chapel:
                    for (float z = room.South + 3.4f; z < room.North - 4f; z += 1.7f)
                    {
                        foreach (float side in new[] { -1f, 1f }) TryPut(room.X + side * (room.Width / 4f + 0.2f), z, BlockKind.Pew, room.Width / 2f - 2f, 0.6f, 0.95f, 2);
                    }

                    TryPut(room.X, room.North - 2f, BlockKind.Altar, 2f, 0.9f, 1f, 0);
                    break;

                case RoomKind.Barn:
                    if (room.Width > 12f) TryPut(room.X, room.Z, BlockKind.Tractor, 1.9f, 3.3f, 2f, seed % 2 * 2);
                    Grid(3.6f, 3.6f, 2.4f, (x, z) =>
                    {
                        int own = seed + (int)(x * 7f + z * 3f);
                        if (Roll(own) < 0.45f) TryPut(x, z, Roll(own + 1) < 0.7f ? BlockKind.HayStack : BlockKind.Pallet, 1.9f, 1.2f, 1.5f, Roll(own + 2) < 0.5f ? 0 : 1);
                    });
                    break;
            }

            // In a row a few steps behind the door.
            void PutCheckouts()
            {
                const float behind = 4f, step = 3f;
                foreach ((float doorX, float doorZ, float _) in kept.ToArray())
                {
                    bool isSouth = Math.Abs(doorZ - room.South) < 0.5f, isNorth = Math.Abs(doorZ - room.North) < 0.5f, isWest = Math.Abs(doorX - room.West) < 0.5f;
                    bool alongX = isSouth || isNorth;
                    if (!alongX && !isWest && Math.Abs(doorX - room.East) > 0.5f) continue;
                    for (int i = -2; i <= 2; i++)
                    {
                        float x = alongX ? doorX + (i + 0.5f) * step : isWest ? room.West + behind : room.East - behind, z = alongX ? isSouth ? room.South + behind : room.North - behind : doorZ + (i + 0.5f) * step;
                        if (Math.Abs(x - room.X) > room.Width / 2f - 1.2f || Math.Abs(z - room.Z) > room.Depth / 2f - 1.2f) continue;
                        // Customers walk along its longer side.
                        TryPut(x, z, BlockKind.Checkout, 2.3f, 0.95f, 1.1f, alongX ? 1 : 0);
                    }

                    return;
                }
            }

            void Grid(float stepX, float stepZ, float edge, Action<float, float> put)
            {
                int columns = Math.Max(1, (int)((room.Width - edge * 2f) / stepX) + 1), lines = Math.Max(1, (int)((room.Depth - edge * 2f) / stepZ) + 1);
                for (int i = 0; i < columns; i++)
                {
                    for (int j = 0; j < lines; j++) put(room.X + (i - (columns - 1) / 2f) * stepX, room.Z + (j - (lines - 1) / 2f) * stepZ);
                }
            }

            void PutTable(float x, float z, bool hasChairs)
            {
                if (!TryPut(x, z, hasChairs ? BlockKind.DinnerTable : BlockKind.LowTable, hasChairs ? 1.3f : 1.1f, hasChairs ? 0.9f : 0.6f, hasChairs ? 0.8f : 0.45f, 0) || !hasChairs) return;
                foreach (float side in new[] { -1f, 1f })
                {
                    // Pushed in, and one was knocked away.
                    if (Roll(seed + (int)(x * 5f + z * 9f + side)) < 0.2f) continue;
                    if (kept.Any(one => Math.Abs(one.X - x) < 0.8f && Math.Abs(one.Z - z - side * 0.68f) < 0.8f)) continue;
                    Add(new Block(BlockKind.Chair, x, z + side * 0.68f, 0.45f, 0.45f, 0.95f, room.Bottom, turn: (byte)(side < 0f ? 2 : 0)));
                }
            }

            bool TryPut(float x, float z, BlockKind kind, float width, float depth, float height, int turn, float margin = 0.62f)
            {
                bool isTurned = turn % 2 == 1;
                float w = isTurned ? depth : width, d = isTurned ? width : depth;
                if (!IsFree(near, x, z, w, d, margin)) return false;
                Add(new Block(kind, x, z, w, d, height, room.Bottom, turn: (byte)turn));
                return true;
            }

            void Add(in Block block)
            {
                blocks.Add(block);
                near.Add(block);
            }
        }

        /// <param name="side">0 is the north wall, then east, south and west. The front looks away from it.</param>
        private bool TryPutAtWall(Room room, List<Block> near, Item item, int side, float along)
        {
            const float gap = 0.04f;
            bool alongX = side % 2 == 0;
            float w = alongX ? item.Width : item.Depth, d = alongX ? item.Depth : item.Width;
            if (w > room.Width - 0.2f || d > room.Depth - 0.2f) return false;
            float x = side == 1 ? room.East - w / 2f - gap : side == 3 ? room.West + w / 2f + gap : room.West + w / 2f + 0.05f + along * (room.Width - w - 0.1f);
            float z = side == 0 ? room.North - d / 2f - gap : side == 2 ? room.South + d / 2f + gap : room.South + d / 2f + 0.05f + along * (room.Depth - d - 0.1f);
            float frontX = side == 1 ? -1f : side == 3 ? 1f : 0f, frontZ = side == 0 ? -1f : side == 2 ? 1f : 0f;
            if (!Fits(near, x, z, w, d, frontX, frontZ)) return false;
            var block = new Block(item.Kind, x, z, w, d, item.Height, room.Bottom, turn: (byte)side);
            blocks.Add(block);
            near.Add(block);
            return true;
        }

        // What a room has to keep free: middle and distance, and what lies on its floor.
        private readonly List<(float X, float Z, float Distance)> kept = new List<(float, float, float)>();
        private readonly List<Spot> boxes = new List<Spot>();
        private readonly List<Flight> stairs = new List<Flight>();

        private void Watch(Room room)
        {
            const float path = 1.25f, person = 0.75f, door = 1.5f, landing = 1.5f, radio = 1.9f;
            kept.Clear();
            boxes.Clear();
            stairs.Clear();
            foreach ((Place _, Spot spot) in loot) if (IsHere(spot)) boxes.Add(spot);
            foreach (Spot gap in gaps) if (IsHere(gap)) kept.Add((gap.X, gap.Z, path));
            foreach (Spot spot in StartingZombies) if (IsHere(spot)) kept.Add((spot.X, spot.Z, person));
            if (room.Bottom < 0.1f && IsHere(Radio)) kept.Add((Radio.X, Radio.Z, radio));
            if (room.Bottom < 0.1f) foreach (Doorway one in doors) if (IsHere(new Spot(one.X, one.Z))) kept.Add((one.X, one.Z, door));
            // Whoever climbs in needs a place to land.
            foreach (Pane pane in panes) if (pane.Y > room.Bottom && pane.Y < room.Bottom + StoreyHeight && IsHere(new Spot(pane.X, pane.Z, room.Bottom))) kept.Add((pane.X, pane.Z, landing));
            foreach (Flight flight in innerFlights)
            {
                bool isLevel = Math.Abs(flight.Y - room.Bottom) < 0.1f || Math.Abs(flight.Y + StoreyHeight - room.Bottom) < 0.1f;
                if (isLevel && IsHere(new Spot(flight.X, flight.Z, room.Bottom), 6f)) stairs.Add(flight);
            }

            bool IsHere(Spot spot, float margin = 2f) => Math.Abs(spot.Y - room.Bottom) < 0.1f
                && Math.Abs(spot.X - room.X) < room.Width / 2f + margin && Math.Abs(spot.Z - room.Z) < room.Depth / 2f + margin;
        }

        private Block[] Near(Room room) => blocks.Where(block => IsNear(block, room)).ToArray();

        private static bool IsNear(Block block, Room room) => block.Bottom < room.Bottom + 2f && block.Bottom + block.Height > room.Bottom + 0.05f
            && Math.Abs(block.X - room.X) < (block.Width + room.Width) / 2f + 0.5f && Math.Abs(block.Z - room.Z) < (block.Depth + room.Depth) / 2f + 0.5f;

        /// <summary>Whether something can stand there, with room to walk along its front.</summary>
        private bool Fits(IReadOnlyList<Block> near, float x, float z, float width, float depth, float frontX, float frontZ)
        {
            const float walk = 1.15f;
            if (!IsFree(near, x, z, width, depth, 0.01f)) return false;
            float wayX = x + frontX * (width + walk) / 2f, wayZ = z + frontZ * (depth + walk) / 2f;
            float wayWidth = frontX != 0f ? walk : width, wayDepth = frontZ != 0f ? walk : depth;
            return !near.Any(block => Overlaps(block.X, block.Z, block.Width, block.Depth, wayX, wayZ, wayWidth, wayDepth, 0f))
                && boxes.All(box => !Overlaps(box.X, box.Z, LootWidth, LootDepth, wayX, wayZ, wayWidth, wayDepth, 0f));
        }

        /// <summary>Whether a place in a room is empty, and nobody has to get through there.</summary>
        private bool IsFree(IReadOnlyList<Block> near, float x, float z, float width, float depth, float margin)
        {
            const float box = 0.95f;
            if (near.Any(block => Overlaps(block.X, block.Z, block.Width, block.Depth, x, z, width, depth, margin))) return false;
            foreach (Spot spot in boxes) if (Overlaps(spot.X, spot.Z, LootWidth, LootDepth, x, z, width, depth, box)) return false;
            foreach ((float keptX, float keptZ, float distance) in kept) if (IsAt(keptX, keptZ, distance)) return false;
            foreach (Flight flight in stairs)
            {
                if (Overlaps(flight.X + flight.DirectionX * Flight.Length / 2f, flight.Z, Flight.Length + 3.4f, Flight.Width, x, z, width, depth, 1.2f)) return false;
            }

            return true;

            bool IsAt(float px, float pz, float distance) => Math.Abs(px - x) < width / 2f + distance && Math.Abs(pz - z) < depth / 2f + distance;
        }

        private static bool Overlaps(float x, float z, float width, float depth, float otherX, float otherZ, float otherWidth, float otherDepth, float margin) =>
            Math.Abs(x - otherX) < (width + otherWidth) / 2f + margin && Math.Abs(z - otherZ) < (depth + otherDepth) / 2f + margin;

        private static Item[] ItemsOf(RoomKind kind)
        {
            var bin = new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f);
            var plant = new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f, 0.8f);
            switch (kind)
            {
                case RoomKind.Hall:
                    return new[] { new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f, 0.8f), new Item(BlockKind.Bench, 1.7f, 0.45f, 0.48f), plant, new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f, 0.5f), new Item(BlockKind.WaterCooler, 0.38f, 0.38f, 1.35f, 0.6f), bin };
                case RoomKind.Cell:
                    return new[] { new Item(BlockKind.Toilet, 0.5f, 0.7f, 0.85f), new Item(BlockKind.Basin, 0.7f, 0.5f, 1.7f, 0.9f) };
                case RoomKind.OpenOffice:
                    return new[] { new Item(BlockKind.FileCabinet, 0.5f, 0.62f, 1.4f), new Item(BlockKind.Copier, 0.8f, 0.7f, 1.15f), new Item(BlockKind.WaterCooler, 0.38f, 0.38f, 1.35f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f), plant, bin };
                case RoomKind.Reception:
                    return new[] { new Item(BlockKind.CounterRow, 1.5f, 0.62f, 0.92f), new Item(BlockKind.Bench, 1.7f, 0.45f, 0.48f), new Item(BlockKind.Couch, 2.1f, 0.95f, 0.85f, 0.8f), plant, new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f, 0.8f), new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f), new Item(BlockKind.FileCabinet, 0.5f, 0.62f, 1.4f, 0.7f), bin };
                case RoomKind.Library:
                    return new[] { new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f), new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f), new Item(BlockKind.Armchair, 0.95f, 0.95f, 0.9f), plant, new Item(BlockKind.FloorLamp, 0.4f, 0.4f, 1.7f, 0.8f) };
                case RoomKind.Gym:
                    return new[] { new Item(BlockKind.Bench, 1.7f, 0.45f, 0.48f), new Item(BlockKind.Bench, 1.7f, 0.45f, 0.48f), new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f), new Item(BlockKind.Basket, 0.5f, 0.42f, 0.6f), new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f, 0.5f), bin };
                case RoomKind.Canteen:
                    return new[] { new Item(BlockKind.CounterRow, 1.5f, 0.62f, 0.92f), new Item(BlockKind.Refrigerator, 0.8f, 0.75f, 1.9f), new Item(BlockKind.CounterRow, 1.5f, 0.62f, 0.92f), new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f), new Item(BlockKind.KitchenSink, 1.4f, 0.65f, 1.15f, 0.8f), bin, plant };
                case RoomKind.Machines:
                    return new[] { new Item(BlockKind.Workbench, 2f, 0.8f, 1.5f), new Item(BlockKind.ToolChest, 0.85f, 0.55f, 1.15f), new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f), new Item(BlockKind.Pallet, 1.3f, 1.15f, 1f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f), new Item(BlockKind.Machine, 1.7f, 1.3f, 1.7f) };
                case RoomKind.Racks:
                    return new[] { new Item(BlockKind.Pallet, 1.3f, 1.15f, 1f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f), new Item(BlockKind.MetalRack, 1.7f, 0.6f, 2.1f), new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f, 0.6f) };
                case RoomKind.Turbines:
                    return new[] { new Item(BlockKind.Console, 2f, 0.9f, 1.3f), new Item(BlockKind.ToolChest, 0.85f, 0.55f, 1.15f), new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f), new Item(BlockKind.Workbench, 2f, 0.8f, 1.5f) };
                case RoomKind.Control:
                    return new[] { new Item(BlockKind.Console, 2f, 0.9f, 1.3f), new Item(BlockKind.FileCabinet, 0.5f, 0.62f, 1.4f), new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f), new Item(BlockKind.WaterCooler, 0.38f, 0.38f, 1.35f, 0.6f), bin };
                case RoomKind.Pharmacy:
                    return new[] { new Item(BlockKind.Register, 1.7f, 0.7f, 1.25f), new Item(BlockKind.Cupboard, 1f, 0.5f, 2f), new Item(BlockKind.ShopRack, 2f, 0.6f, 1.9f), new Item(BlockKind.Cupboard, 1f, 0.5f, 2f), plant, bin };
                case RoomKind.Market:
                    return new[] { new Item(BlockKind.Freezer, 1.9f, 0.85f, 0.95f), new Item(BlockKind.ShopRack, 2f, 0.6f, 1.9f), new Item(BlockKind.Refrigerator, 0.8f, 0.75f, 1.9f), new Item(BlockKind.Freezer, 1.9f, 0.85f, 0.95f), new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f, 0.7f), bin };
                case RoomKind.Clothing:
                    return new[] { new Item(BlockKind.ClothesRack, 1.7f, 0.6f, 1.55f), new Item(BlockKind.Register, 1.7f, 0.7f, 1.25f), new Item(BlockKind.Wardrobe, 1.4f, 0.62f, 2.1f, 0.7f), new Item(BlockKind.Dresser, 1.1f, 0.5f, 0.95f, 0.8f), plant };
                case RoomKind.CarBay:
                    return new[] { new Item(BlockKind.Tires, 0.85f, 0.85f, 0.95f), new Item(BlockKind.ToolChest, 0.85f, 0.55f, 1.15f), new Item(BlockKind.Workbench, 2f, 0.8f, 1.5f), new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f), new Item(BlockKind.Tires, 0.85f, 0.85f, 0.95f), new Item(BlockKind.MetalRack, 1.7f, 0.6f, 2.1f) };
                case RoomKind.CarWash:
                    return new[] { new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f, 0.6f) };
                case RoomKind.Barracks:
                    return new[] { new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f), new Item(BlockKind.BlanketChest, 1.1f, 0.5f, 0.55f), new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f), new Item(BlockKind.Nightstand, 0.5f, 0.42f, 0.95f), bin };
                case RoomKind.Armory:
                    return new[] { new Item(BlockKind.GunRack, 1.5f, 0.4f, 1.9f), new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f), new Item(BlockKind.GunRack, 1.5f, 0.4f, 1.9f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f), new Item(BlockKind.Workbench, 2f, 0.8f, 1.5f, 0.7f) };
                case RoomKind.Living:
                    return new[]
                    {
                        new Item(BlockKind.Couch, 2.1f, 0.95f, 0.85f), new Item(BlockKind.Television, 1.5f, 0.5f, 1.15f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f),
                        new Item(BlockKind.Armchair, 0.95f, 0.95f, 0.9f, 0.8f), new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f, 0.8f), new Item(BlockKind.Piano, 1.5f, 0.7f, 1.25f, 0.2f),
                        new Item(BlockKind.Dresser, 1.1f, 0.5f, 0.95f, 0.6f),
                        new Item(BlockKind.FloorLamp, 0.4f, 0.4f, 1.7f, 0.8f), new Item(BlockKind.CoatRack, 0.5f, 0.45f, 1.8f, 0.6f), new Item(BlockKind.BlanketChest, 1.1f, 0.5f, 0.55f, 0.8f)
                    };
                case RoomKind.Kitchen:
                    return new[]
                    {
                        new Item(BlockKind.Refrigerator, 0.8f, 0.75f, 1.9f), new Item(BlockKind.Stove, 0.7f, 0.68f, 0.95f), new Item(BlockKind.KitchenSink, 1.4f, 0.65f, 1.15f),
                        new Item(BlockKind.Cupboard, 1f, 0.5f, 2f), new Item(BlockKind.Washer, 0.7f, 0.68f, 0.95f, 0.6f), new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f, 0.3f),
                        new Item(BlockKind.CounterRow, 1.5f, 0.62f, 0.92f, 1f), new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f), new Item(BlockKind.CounterRow, 1.5f, 0.62f, 0.92f, 0.7f)
                    };
                case RoomKind.Bedroom:
                    return new[]
                    {
                        new Item(BlockKind.DoubleBed, 1.65f, 2.1f, 0.95f), new Item(BlockKind.Wardrobe, 1.4f, 0.62f, 2.1f), new Item(BlockKind.Dresser, 1.1f, 0.5f, 0.95f),
                        new Item(BlockKind.SingleBed, 1f, 2.05f, 0.85f, 0.4f), new Item(BlockKind.Nightstand, 0.5f, 0.42f, 0.95f, 0.8f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f, 0.4f),
                        new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f, 0.4f),
                        new Item(BlockKind.BlanketChest, 1.1f, 0.5f, 0.55f, 0.8f), new Item(BlockKind.Basket, 0.5f, 0.42f, 0.6f, 0.8f), new Item(BlockKind.FloorLamp, 0.4f, 0.4f, 1.7f, 0.8f), new Item(BlockKind.Nightstand, 0.5f, 0.42f, 0.95f, 0.7f)
                    };
                case RoomKind.Bath:
                    return new[]
                    {
                        new Item(BlockKind.Bathtub, 1.75f, 0.85f, 0.62f), new Item(BlockKind.Toilet, 0.5f, 0.7f, 0.85f), new Item(BlockKind.Basin, 0.7f, 0.5f, 1.7f),
                        new Item(BlockKind.Washer, 0.7f, 0.68f, 0.95f, 0.7f), new Item(BlockKind.Cupboard, 1f, 0.5f, 2f, 0.4f),
                        new Item(BlockKind.Basket, 0.5f, 0.42f, 0.6f, 0.8f), new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f)
                    };
                case RoomKind.Office:
                    return new[]
                    {
                        new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f), new Item(BlockKind.FileCabinet, 0.5f, 0.62f, 1.4f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f),
                        new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f, 0.8f), new Item(BlockKind.Copier, 0.8f, 0.7f, 1.15f, 0.5f), new Item(BlockKind.WaterCooler, 0.38f, 0.38f, 1.35f, 0.6f),
                        new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f, 0.6f), new Item(BlockKind.Couch, 2.1f, 0.95f, 0.85f, 0.3f),
                        new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f), new Item(BlockKind.FloorLamp, 0.4f, 0.4f, 1.7f, 0.8f), new Item(BlockKind.CoatRack, 0.5f, 0.45f, 1.8f, 0.6f)
                    };
                case RoomKind.Shop:
                    return new[]
                    {
                        new Item(BlockKind.ShopRack, 2f, 0.6f, 1.9f), new Item(BlockKind.Freezer, 1.9f, 0.85f, 0.95f), new Item(BlockKind.ShopRack, 2f, 0.6f, 1.9f),
                        new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f, 0.6f), new Item(BlockKind.Register, 1.7f, 0.7f, 1.25f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f, 0.5f),
                        new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f)
                    };
                case RoomKind.Storage:
                    return new[]
                    {
                        new Item(BlockKind.MetalRack, 1.7f, 0.6f, 2.1f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f), new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f, 0.8f),
                        new Item(BlockKind.Pallet, 1.3f, 1.15f, 1f, 0.7f), new Item(BlockKind.MetalRack, 1.7f, 0.6f, 2.1f), new Item(BlockKind.ToolChest, 0.85f, 0.55f, 1.15f, 0.5f)
                    };
                case RoomKind.Workshop:
                    return new[]
                    {
                        new Item(BlockKind.Workbench, 2f, 0.8f, 1.5f), new Item(BlockKind.ToolChest, 0.85f, 0.55f, 1.15f), new Item(BlockKind.Tires, 0.85f, 0.85f, 0.95f),
                        new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f), new Item(BlockKind.MetalRack, 1.7f, 0.6f, 2.1f), new Item(BlockKind.Machine, 1.7f, 1.3f, 1.7f, 0.6f),
                        new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f)
                    };
                case RoomKind.Ward:
                    return new[]
                    {
                        new Item(BlockKind.HospitalBed, 1.05f, 2.1f, 1.05f), new Item(BlockKind.Monitor, 0.5f, 0.5f, 1.5f), new Item(BlockKind.Cupboard, 1f, 0.5f, 2f),
                        new Item(BlockKind.HospitalBed, 1.05f, 2.1f, 1.05f), new Item(BlockKind.Basin, 0.7f, 0.5f, 1.7f, 0.7f), new Item(BlockKind.FileCabinet, 0.5f, 0.62f, 1.4f, 0.5f),
                        new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f), new Item(BlockKind.Basket, 0.5f, 0.42f, 0.6f, 0.8f)
                    };
                case RoomKind.Classroom:
                    return new[]
                    {
                        new Item(BlockKind.Blackboard, 2.8f, 0.14f, 2.2f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f), new Item(BlockKind.OfficeDesk, 1.5f, 0.75f, 1.2f),
                        new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f, 0.6f), new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f, 0.5f),
                        new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f), new Item(BlockKind.CoatRack, 0.5f, 0.45f, 1.8f, 0.6f)
                    };
                case RoomKind.Dining:
                    return new[]
                    {
                        new Item(BlockKind.Register, 1.7f, 0.7f, 1.25f), new Item(BlockKind.Jukebox, 0.95f, 0.65f, 1.6f, 0.7f), new Item(BlockKind.Vending, 0.95f, 0.85f, 1.95f, 0.8f),
                        new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f, 0.7f),
                        new Item(BlockKind.CoatRack, 0.5f, 0.45f, 1.8f, 0.6f), new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f)
                    };
                case RoomKind.Lockers:
                    return new[]
                    {
                        new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f), new Item(BlockKind.GunRack, 1.5f, 0.4f, 1.9f), new Item(BlockKind.Bench, 1.7f, 0.45f, 0.48f),
                        new Item(BlockKind.LockerRow, 1.5f, 0.5f, 1.95f), new Item(BlockKind.SingleBed, 1f, 2.05f, 0.85f, 0.7f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f, 0.6f),
                        new Item(BlockKind.WasteBin, 0.34f, 0.34f, 0.5f, 0.8f)
                    };
                case RoomKind.Barn:
                    return new[]
                    {
                        new Item(BlockKind.HayStack, 1.9f, 1.2f, 1.5f), new Item(BlockKind.Workbench, 2f, 0.8f, 1.5f), new Item(BlockKind.HayStack, 1.9f, 1.2f, 1.5f),
                        new Item(BlockKind.Barrels, 1.3f, 0.75f, 0.95f), new Item(BlockKind.Boxes, 1.1f, 0.85f, 1.25f, 0.6f)
                    };
                case RoomKind.Chapel:
                    return new[] { new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f), new Item(BlockKind.Piano, 1.5f, 0.7f, 1.25f), new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f) };
                default:
                    return new[]
                    {
                        new Item(BlockKind.Refrigerator, 0.8f, 0.75f, 1.9f), new Item(BlockKind.Stove, 0.7f, 0.68f, 0.95f), new Item(BlockKind.Wardrobe, 1.4f, 0.62f, 2.1f),
                        new Item(BlockKind.Television, 1.5f, 0.5f, 1.15f), new Item(BlockKind.Bookshelf, 1.2f, 0.38f, 2f), new Item(BlockKind.KitchenSink, 1.4f, 0.65f, 1.15f),
                        new Item(BlockKind.Plant, 0.5f, 0.5f, 1.2f), new Item(BlockKind.Washer, 0.7f, 0.68f, 0.95f, 0.7f), new Item(BlockKind.Armchair, 0.95f, 0.95f, 0.9f, 0.7f),
                        new Item(BlockKind.Dresser, 1.1f, 0.5f, 0.95f),
                        new Item(BlockKind.CounterRow, 1.5f, 0.62f, 0.92f, 1f), new Item(BlockKind.Nightstand, 0.5f, 0.42f, 0.95f, 0.7f), new Item(BlockKind.BlanketChest, 1.1f, 0.5f, 0.55f, 0.8f), new Item(BlockKind.FloorLamp, 0.4f, 0.4f, 1.7f, 0.8f), new Item(BlockKind.CoatRack, 0.5f, 0.45f, 1.8f, 0.6f), new Item(BlockKind.Basket, 0.5f, 0.42f, 0.6f, 0.8f)
                    };
            }
        }
    }
}

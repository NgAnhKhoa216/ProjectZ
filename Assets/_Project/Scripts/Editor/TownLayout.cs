using System.Collections.Generic;

namespace ProjectZ.Editor
{
    public enum BlockKind
    {
        Wall,
        Fence,
        Barrier,
        Shelf,
        Crate,
        Car,
        Tree,
        Stairs,
        Lamp,
        Bin,
        Hydrant,
        Vent,
        Bed,
        Sofa,
        Table,
        Desk,
        Counter,
        Hay
    }

    public enum Place
    {
        Home,
        Market,
        Clinic,
        Warehouse,
        Checkpoint,
        GasStation,
        Police,
        Farm,
        Camp,
        School,
        Apartment
    }

    public enum Species
    {
        Deer,
        Wolf,
        Bear
    }

    /// <summary>A solid box.</summary>
    public readonly struct Block
    {
        public Block(BlockKind kind, float x, float z, float width, float depth, float height,
            float bottom = 0f, Look look = Look.None, Look wallLook = Look.None, bool isGable = false)
        {
            Look = look;
            WallLook = wallLook;
            IsGable = isGable;
            Kind = kind;
            X = x;
            Z = z;
            Width = width;
            Depth = depth;
            Height = height;
            Bottom = bottom;
        }

        public BlockKind Kind { get; }
        public float X { get; }
        public float Z { get; }
        public float Width { get; }
        public float Depth { get; }
        public float Height { get; }

        /// <summary>Height of its lower side above the ground.</summary>
        public float Bottom { get; }

        /// <summary>None is the usual look of its kind.</summary>
        public Look Look { get; }

        /// <summary>For a roof: the walls below it.</summary>
        public Look WallLook { get; }

        /// <summary>For a roof: whether it is sloped. For a sofa: whether its back is in the north or east.</summary>
        public bool IsGable { get; }
    }

    /// <summary>A place on the ground, or on a floor or roof at the height Y.</summary>
    public readonly struct Spot
    {
        public Spot(float x, float z, float y = 0f)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
    }

    /// <summary>A door 2 m wide, and whether its wall runs along x.</summary>
    public readonly struct Doorway
    {
        public Doorway(float x, float z, bool isAlongX)
        {
            X = x;
            Z = z;
            IsAlongX = isAlongX;
        }

        public float X { get; }
        public float Z { get; }
        public bool IsAlongX { get; }
    }

    /// <summary>The glass of a window: its middle above the sill, and whether its wall runs along x.</summary>
    public readonly struct Pane
    {
        public Pane(float x, float y, float z, float width, bool isAlongX)
        {
            X = x;
            Y = y;
            Z = z;
            Width = width;
            IsAlongX = isAlongX;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float Width { get; }
        public bool IsAlongX { get; }
    }

    /// <summary>A flight of stairs, from the middle of its lower end.</summary>
    public readonly struct Flight
    {
        public const float Length = 4.5f;
        public const float Width = 1.8f;

        public Flight(float x, float z, float directionX, float directionZ, float y = 0f)
        {
            Y = y;
            X = x;
            Z = z;
            DirectionX = directionX;
            DirectionZ = directionZ;
        }

        public float X { get; }
        public float Z { get; }

        /// <summary>Height of the floor it starts on.</summary>
        public float Y { get; }

        /// <summary>Which way it goes up. One of the two is 1 or -1, the other 0.</summary>
        public float DirectionX { get; }

        public float DirectionZ { get; }
    }

    /// <summary>
    /// The town as plain data, in metres, with the player starting at 0, 0. It has no Unity types,
    /// so a test can check that every place can be reached.
    /// </summary>
    public sealed class TownLayout
    {
        /// <summary>Distance from the centre to each edge.</summary>
        public const float HalfSize = 70f;

        public const float LootWidth = 1.1f;
        public const float LootDepth = 0.8f;

        private const float WallThickness = 0.3f;

        /// <summary>High enough for a standing player to climb through a window.</summary>
        public const float WallHeight = 3f;

        public const float RoofThickness = 0.2f;
        public const float RoofTop = WallHeight + RoofThickness;

        /// <summary>From one floor to the next.</summary>
        public const float StoreyHeight = RoofTop;

        public const float DoorWidth = 2f;

        /// <summary>Of the solid part. Zombies step onto anything that is lower than 0.75 m.</summary>
        public const float FurnitureHeight = 0.85f;

        private const float DoorHeight = 2.3f;

        private const int StepCount = 12;
        private const float LandingLength = 1.5f;

        /// <summary>Low enough to shoot over, and too high for zombies to climb.</summary>
        public const float SillHeight = 0.95f;

        /// <summary>Below the upper part of the frame.</summary>
        public const float PaneHeight = WallHeight - SillHeight - 0.1f;

        // How the next building looks.
        private Look walls;
        private Look cover;
        private bool isGable;

        private readonly List<Block> blocks = new List<Block>();
        private readonly List<Block> roofs = new List<Block>();
        private readonly List<Block> walkableRoofs = new List<Block>();
        private readonly List<Flight> flights = new List<Flight>();
        private readonly List<Flight> innerFlights = new List<Flight>();
        private readonly List<Block[]> floors = new List<Block[]>();
        private readonly List<Doorway> doors = new List<Doorway>();
        private readonly List<Pane> panes = new List<Pane>();
        private readonly List<(Place Place, Spot Spot)> loot = new List<(Place, Spot)>();

        public TownLayout()
        {
            AddEdges();
            AddHomes();
            AddMarket();
            AddClinic();
            AddWarehouse();
            AddCheckpoint();
            AddStreets();
            AddGasStation();
            AddPoliceStation();
            AddFarm();
            AddCamp();
            AddSchool();
            AddApartments();
            AddForest();
            AddFurniture();
            // Last, because they keep away from everything else.
            AddStreetThings();
        }

        private enum Side
        {
            North,
            South,
            East,
            West
        }

        /// <summary>A gap in one side of a building. Those of one side are listed from low to high.</summary>
        private readonly struct Opening
        {
            public Opening(Side side, float offset, float width, bool isWindow)
            {
                Side = side;
                Offset = offset;
                Width = width;
                IsWindow = isWindow;
            }

            public Side Side { get; }

            /// <summary>Distance from the middle of the side.</summary>
            public float Offset { get; }

            public float Width { get; }
            public bool IsWindow { get; }
        }

        public IReadOnlyList<Block> Blocks => blocks;

        /// <summary>The flat roofs that nobody gets onto. Their kind has no meaning.</summary>
        public IReadOnlyList<Block> Roofs => roofs;

        /// <summary>The roofs with stairs. No building with one may hold crates to climb on.</summary>
        public IReadOnlyList<Block> WalkableRoofs => walkableRoofs;

        /// <summary>Stairs outside, one for each walkable roof.</summary>
        public IReadOnlyList<Flight> Flights => flights;

        /// <summary>Stairs inside, each to the floor above.</summary>
        public IReadOnlyList<Flight> InnerFlights => innerFlights;

        /// <summary>Upper floors. Each is made of pieces that leave a hole for the stairs.</summary>
        public IReadOnlyList<Block[]> Floors => floors;

        public IReadOnlyList<Doorway> Doors => doors;

        public IReadOnlyList<Pane> Panes => panes;

        /// <summary>Row in the texture, middle of the board, and whether it faces south. Otherwise west.</summary>
        public IReadOnlyList<(int Name, float X, float Z, bool FacesSouth)> SignBoards { get; } = new[]
        {
            (0, 20f, 17.75f, true), (1, 12.75f, -29f, false), (2, -55f, 6.75f, true), (3, 44f, 52.75f, true),
            (4, 11.75f, 60f, false), (5, -28f, -37.25f, true), (6, 46.75f, -33f, false)
        };

        public IReadOnlyList<(Place Place, Spot Spot)> Loot => loot;

        /// <summary>Where zombies appear during play.</summary>
        public IReadOnlyList<Spot> SpawnPoints { get; } = new[]
        {
            new Spot(0f, 46f), new Spot(0f, -46f), new Spot(-46f, 0f), new Spot(35f, 0f),
            new Spot(44f, 43f), new Spot(-47f, -42f), new Spot(44f, -42f), new Spot(-46f, 26f),
            new Spot(-26f, 24f), new Spot(20f, 10f), new Spot(-9f, -12f), new Spot(8f, -26f),
            new Spot(-26f, 3f), new Spot(7f, 28f), new Spot(-26f, 43f), new Spot(-6f, -34f),
            new Spot(0f, 66f), new Spot(-65f, 0f), new Spot(0f, -66f), new Spot(65f, 0f),
            new Spot(-62f, 42f), new Spot(-34f, 60f), new Spot(64f, 40f), new Spot(63f, -36f),
            new Spot(38f, -60f), new Spot(-50f, -60f), new Spot(-62f, -8f), new Spot(65f, 66f)
        };

        /// <summary>Where a zombie already waits when the game starts.</summary>
        public IReadOnlyList<Spot> StartingZombies { get; } = new[]
        {
            new Spot(25.5f, 21f), new Spot(20.5f, 30f), new Spot(35.5f, 26f),
            new Spot(20f, -30f), new Spot(32f, -30f), new Spot(20f, -21f),
            new Spot(-36f, -30f), new Spot(-20f, -22f),
            new Spot(-39f, 35f), new Spot(-13f, 34f), new Spot(-39f, 13f),
            new Spot(18f, 58f), new Spot(-61f, 11f), new Spot(-55f, 17f), new Spot(-20f, -60f),
            new Spot(20f, -60f), new Spot(57f, 11f), new Spot(57f, -11f), new Spot(60f, 3f),
            new Spot(38f, 62f), new Spot(50f, 57f), new Spot(52f, -36f), new Spot(58f, -30f),
            new Spot(-38f, 32f, StoreyHeight), new Spot(18f, -28f, StoreyHeight), new Spot(32f, -30f, StoreyHeight),
            new Spot(-58f, 17f, StoreyHeight), new Spot(37f, 62f, StoreyHeight), new Spot(50f, 62f, StoreyHeight),
            new Spot(57f, -31f, StoreyHeight), new Spot(50f, -36f, StoreyHeight), new Spot(56f, -31f, StoreyHeight * 2f)
        };

        /// <summary>Where animals live. Deer keep to the fields, and wolves and bears to the woods.</summary>
        public IReadOnlyList<(Species Species, Spot Spot, int Count)> AnimalHomes { get; } = new[]
        {
            (Species.Deer, new Spot(40f, -60f), 3),
            (Species.Deer, new Spot(-30f, 56f), 3),
            (Species.Deer, new Spot(30f, -48f), 2),
            (Species.Wolf, new Spot(-55f, -36f), 3),
            (Species.Bear, new Spot(-60f, 54f), 1),
            (Species.Bear, new Spot(62f, 36f), 1)
        };

        private void AddEdges()
        {
            const float length = HalfSize * 2f + 2f;
            blocks.Add(new Block(BlockKind.Fence, 0f, HalfSize + 0.5f, length, 1f, 3f));
            blocks.Add(new Block(BlockKind.Fence, 0f, -HalfSize - 0.5f, length, 1f, 3f));
            blocks.Add(new Block(BlockKind.Fence, HalfSize + 0.5f, 0f, 1f, length, 3f));
            blocks.Add(new Block(BlockKind.Fence, -HalfSize - 0.5f, 0f, 1f, length, 3f));

            // Trees along the fence, uneven but the same every time. The road ends stay open.
            for (int i = -10; i <= 10; i++)
            {
                if (i == 0) continue;
                float along = i * 6.4f + (i % 3) * 0.7f;
                float inset = HalfSize - 1.5f - (i * i % 4) * 0.5f;
                AddTree(along, inset);
                AddTree(along + 1.5f, -inset);
                AddTree(-inset, along + 0.8f);
                AddTree(inset, along - 1f);
            }
        }

        private void AddHomes()
        {
            Paint(Look.SidingWhite, Look.ShinglesBrown, true);
            AddBuilding(-36f, 34f, 12f, 10f, Door(Side.South, 2f, 2f), Window(Side.East, 1f, 2f));
            AddUpperFloors(1, Side.North, -40.65f, 1f, Window(Side.South, -2f, 2f), Window(Side.East, 1f, 2f));
            AddWall(-36f, 36f, WallThickness, 6f);
            AddLoot(Place.Home, -41f, 30.2f);
            AddLoot(Place.Home, -32f, 31f, StoreyHeight);
            AddLoot(Place.Home, -31.5f, 38f);

            Paint(Look.BrickRed, Look.RoofTar, false);
            AddBuilding(-16f, 34f, 12f, 10f, Door(Side.South, -2f, 2f), Door(Side.North, 3f, 2f),
                Window(Side.East, 1f, 2f));
            AddStairs(-23.05f, 32f, 0f, 1f);
            AddLoot(Place.Home, -13f, 36f, RoofTop);
            AddWall(-19f, 34f, 6f, WallThickness);
            AddLoot(Place.Home, -21f, 38f);
            AddLoot(Place.Home, -11f, 30.5f);

            Paint(Look.SidingGreen, Look.ShinglesDark, true);
            AddBuilding(-36f, 14f, 12f, 10f, Door(Side.North, 2f, 2f), Door(Side.East, 0f, 2f),
                Window(Side.West, 2f, 2f));
            AddWall(-36f, 12f, WallThickness, 6f);
            AddLoot(Place.Home, -41f, 10f);
            AddLoot(Place.Home, -31.5f, 10f);

            Paint(Look.SidingBlue, Look.ShinglesBrown, true);
            AddBuilding(-15f, 13f, 10f, 8f, Door(Side.South, 0f, 2f), Window(Side.East, 0f, 2f),
                Window(Side.West, 0f, 2f));
            AddLoot(Place.Home, -19f, 16f);
        }

        private void AddMarket()
        {
            Paint(Look.BrickRed, Look.RoofTar, false);
            AddBuilding(26f, 28f, 28f, 20f, Door(Side.South, -6f, 4f), Door(Side.North, 8f, 2f));
            AddStairs(10.95f, 22f, 0f, 1f);
            AddLoot(Place.Market, 36f, 34f, RoofTop);
            for (int i = 0; i < 4; i++) blocks.Add(new Block(BlockKind.Shelf, 18f + i * 5f, 29f, 1.2f, 9f, 1.7f));

            AddLoot(Place.Market, 13.2f, 37f);
            AddLoot(Place.Market, 20.5f, 37f);
            AddLoot(Place.Market, 25.5f, 37f);
            AddLoot(Place.Market, 39f, 37f);
            AddLoot(Place.Market, 39f, 19.2f);
            AddLoot(Place.Market, 13.2f, 26f);
        }

        private void AddClinic()
        {
            Paint(Look.SidingWhite, Look.RoofTar, false);
            AddBuilding(26f, -26f, 26f, 18f, Door(Side.North, 0f, 4f), Door(Side.East, 4f, 2f));
            AddUpperFloors(1, Side.North, 29.5f, 1f, Window(Side.South, -6f, 3f), Window(Side.South, 6f, 3f),
                Window(Side.East, 0f, 2f), Window(Side.West, 0f, 2f));
            AddWall(26f, -29.5f, WallThickness, 10.5f, StoreyHeight);
            AddLoot(Place.Clinic, 15f, -33f, StoreyHeight);
            AddLoot(Place.Clinic, 37f, -33f, StoreyHeight);
            // Two back rooms, each behind its own door.
            AddWall(15.5f, -26f, 5f, WallThickness);
            AddWall(26f, -26f, 12f, WallThickness);
            AddWall(36.5f, -26f, 5f, WallThickness);
            AddWall(26f, -30.5f, WallThickness, 9f);

            AddLoot(Place.Clinic, 14.2f, -34f);
            AddLoot(Place.Clinic, 24.5f, -34f);
            AddLoot(Place.Clinic, 27.5f, -34f);
            AddLoot(Place.Clinic, 37.8f, -34f);
            AddLoot(Place.Clinic, 14.2f, -18.2f);
        }

        private void AddWarehouse()
        {
            Paint(Look.MetalSheet, Look.MetalSheet, true);
            AddBuilding(-28f, -27f, 28f, 20f, Door(Side.North, 6f, 4f), Door(Side.East, -4f, 4f));
            blocks.Add(new Block(BlockKind.Crate, -35f, -24f, 4f, 2.5f, 2f));
            blocks.Add(new Block(BlockKind.Crate, -33f, -33f, 2.5f, 4f, 2f));
            blocks.Add(new Block(BlockKind.Crate, -25f, -30f, 5f, 2.5f, 2f));
            blocks.Add(new Block(BlockKind.Crate, -26f, -20f, 2f, 2f, 1.3f));

            AddLoot(Place.Warehouse, -41f, -36f);
            AddLoot(Place.Warehouse, -29f, -36f);
            AddLoot(Place.Warehouse, -15.2f, -36f);
            AddLoot(Place.Warehouse, -41f, -18.2f);
            AddLoot(Place.Warehouse, -29f, -26f);
        }

        private void AddCheckpoint()
        {
            blocks.Add(new Block(BlockKind.Barrier, 38f, 5.5f, 0.8f, 6f, 1f));
            blocks.Add(new Block(BlockKind.Barrier, 38f, -5.5f, 0.8f, 6f, 1f));
            blocks.Add(new Block(BlockKind.Barrier, 32f, 2.5f, 0.8f, 3f, 1f));

            Paint(Look.Concrete, Look.RoofTar, false);
            AddBuilding(43f, 9f, 8f, 6f, Door(Side.South, 0f, 2f));
            AddLoot(Place.Checkpoint, 40f, 11f);
            AddLoot(Place.Checkpoint, 46f, 11f);

            AddBuilding(43f, -9f, 8f, 6f, Door(Side.North, 0f, 2f));
            AddLoot(Place.Checkpoint, 40f, -11f);
            AddLoot(Place.Checkpoint, 46f, -11f);
        }

        private void AddGasStation()
        {
            Paint(Look.SidingWhite, Look.RoofTar, false);
            AddBuilding(18f, 60f, 12f, 9f, Door(Side.West, 0f, 2f), Window(Side.South, 0f, 4f));
            blocks.Add(new Block(BlockKind.Shelf, 18f, 62f, 5f, 1.2f, 1.7f));
            blocks.Add(new Block(BlockKind.Barrier, 8f, 57f, 0.8f, 2f, 1.4f));
            blocks.Add(new Block(BlockKind.Barrier, 8f, 63f, 0.8f, 2f, 1.4f));
            AddCar(5.6f, 57f, false);
            AddLoot(Place.GasStation, 23f, 63.5f);
            AddLoot(Place.GasStation, 23f, 56.7f);
            AddLoot(Place.GasStation, 13.2f, 63.5f);
        }

        private void AddPoliceStation()
        {
            Paint(Look.BrickTan, Look.RoofTar, false);
            AddBuilding(-58f, 14f, 16f, 14f, Door(Side.South, 3f, 2f), Window(Side.East, 2f, 2f),
                Window(Side.North, -3f, 2f));
            AddUpperFloors(1, Side.South, -58.5f, -1f, Window(Side.North, 0f, 4f), Window(Side.East, 2f, 2f),
                Window(Side.West, 2f, 2f));
            AddLoot(Place.Police, -64f, 18.5f, StoreyHeight);
            AddWall(-62.5f, 14f, 7f, WallThickness);
            AddWall(-53f, 14f, 6f, WallThickness);
            AddLoot(Place.Police, -65f, 20f);
            AddLoot(Place.Police, -57f, 20f);
            AddLoot(Place.Police, -51f, 20f);
            AddLoot(Place.Police, -65f, 8f);
            AddCar(-54f, 4f, true);
        }

        private void AddFarm()
        {
            // The barn, then the farmhouse, then a fenced field.
            Paint(Look.BarnRed, Look.ShinglesDark, true);
            AddBuilding(-18f, -60f, 18f, 12f, Door(Side.East, 0f, 4f), Door(Side.West, 0f, 2f));
            blocks.Add(new Block(BlockKind.Crate, -19f, -56f, 5f, 2f, 1.8f));
            blocks.Add(new Block(BlockKind.Crate, -15f, -64.5f, 4f, 1.8f, 1.8f));
            AddLoot(Place.Farm, -25.8f, -65f);
            AddLoot(Place.Farm, -25.8f, -55.2f);
            AddLoot(Place.Farm, -10.5f, -65f);

            Paint(Look.SidingWhite, Look.ShinglesDark, true);
            AddBuilding(18f, -60f, 12f, 9f, Door(Side.West, 0f, 2f), Window(Side.North, 0f, 2f),
                Window(Side.East, 0f, 2f));
            AddLoot(Place.Farm, 23f, -63.5f);
            AddLoot(Place.Farm, 23f, -56.7f);

            blocks.Add(new Block(BlockKind.Fence, 44f, -53f, 24f, 0.2f, 1.1f));
            blocks.Add(new Block(BlockKind.Fence, 56f, -59f, 0.2f, 12f, 1.1f));
        }

        private void AddCamp()
        {
            blocks.Add(new Block(BlockKind.Barrier, 52f, 5f, 0.8f, 5f, 1f));
            blocks.Add(new Block(BlockKind.Barrier, 52f, -5f, 0.8f, 5f, 1f));
            blocks.Add(new Block(BlockKind.Crate, 63f, 4.5f, 2f, 2f, 1.3f));

            Paint(Look.BarnRed, Look.ShinglesBrown, true);
            AddBuilding(59f, 11f, 12f, 7f, Door(Side.South, 0f, 2f));
            AddLoot(Place.Camp, 54f, 13.5f);
            AddLoot(Place.Camp, 64f, 13.5f);

            AddBuilding(59f, -11f, 12f, 7f, Door(Side.North, 0f, 2f));
            AddLoot(Place.Camp, 54f, -13.5f);
            AddLoot(Place.Camp, 64f, -13.5f);
        }

        private void AddSchool()
        {
            // A corridor along the south side and two classrooms.
            Paint(Look.BrickRed, Look.RoofTar, false);
            AddBuilding(44f, 60f, 26f, 14f, Door(Side.South, 0f, 4f), Door(Side.East, -5f, 2f),
                Window(Side.North, 0f, 6f), Window(Side.West, 2f, 2f));
            AddUpperFloors(1, Side.South, 33f, 1f, Window(Side.North, -7f, 3f), Window(Side.North, 7f, 3f),
                Window(Side.East, 2f, 2f), Window(Side.West, 2f, 2f));
            AddWall(44f, 62f, WallThickness, 9.7f, StoreyHeight);
            AddLoot(Place.School, 33f, 65.5f, StoreyHeight);
            AddLoot(Place.School, 55f, 65.5f, StoreyHeight);
            AddWall(34f, 57f, 6f, WallThickness);
            AddWall(44f, 57f, 10f, WallThickness);
            AddWall(54f, 57f, 6f, WallThickness);
            AddWall(44f, 62f, WallThickness, 10f);
            AddLoot(Place.School, 32f, 66f);
            AddLoot(Place.School, 42f, 65f);
            AddLoot(Place.School, 46.5f, 65f);
            AddLoot(Place.School, 56f, 66f);
        }

        private void AddApartments()
        {
            Paint(Look.BrickTan, Look.RoofTar, false);
            AddBuilding(54f, -33f, 14f, 12f, Door(Side.West, 0f, 2f), Door(Side.North, 4f, 2f),
                Window(Side.South, -3f, 2f));
            AddUpperFloors(2, Side.North, 49f, 1f, Window(Side.South, -3f, 2f), Window(Side.South, 3f, 2f),
                Window(Side.East, 0f, 2f), Window(Side.West, -2f, 2f));
            AddWall(57.5f, -33f, 6.7f, WallThickness);
            AddWall(54f, -36f, WallThickness, 5.7f, StoreyHeight);
            AddWall(54f, -36f, WallThickness, 5.7f, StoreyHeight * 2f);
            AddLoot(Place.Apartment, 60f, -37.7f);
            AddLoot(Place.Apartment, 48.2f, -37.7f);
            AddLoot(Place.Apartment, 59.5f, -28.3f, StoreyHeight);
            AddLoot(Place.Apartment, 48.2f, -36.5f, StoreyHeight);
            AddLoot(Place.Apartment, 59.8f, -36.8f, StoreyHeight);
            AddLoot(Place.Apartment, 59.4f, -30f, StoreyHeight * 2f);
            AddLoot(Place.Apartment, 48.4f, -35.5f, StoreyHeight * 2f);
            AddLoot(Place.Apartment, 57f, -38.2f, StoreyHeight * 2f);
        }

        private void AddFurniture()
        {
            // Homes.
            Put(BlockKind.Sofa, -41.3f, 33.5f, 0.9f, 2f);
            Put(BlockKind.Table, -31.4f, 31.8f, 1f, 1.5f);
            Put(BlockKind.Counter, -34.6f, 38.4f, 2.2f, 0.7f);
            Put(BlockKind.Bed, -40.8f, 30.2f, 2f, 1.5f, 1);
            Put(BlockKind.Bed, -31f, 37.7f, 1.5f, 2f, 1);
            Put(BlockKind.Table, -34.8f, 35f, 1.4f, 0.9f, 1);

            Put(BlockKind.Bed, -20.8f, 35.2f, 2f, 1.5f);
            Put(BlockKind.Sofa, -21.3f, 31.6f, 0.9f, 2f);
            Put(BlockKind.Table, -14.4f, 31f, 1.4f, 0.9f);

            Put(BlockKind.Bed, -40.8f, 12.6f, 2f, 1.5f);
            Put(BlockKind.Sofa, -31.2f, 18.3f, 2f, 0.9f, 0, true);
            Put(BlockKind.Counter, -35.4f, 11.2f, 0.7f, 2.2f);

            Put(BlockKind.Bed, -11.1f, 15.7f, 1.5f, 2f);
            Put(BlockKind.Table, -11.6f, 10.4f, 1.4f, 0.9f);
            Put(BlockKind.Sofa, -18.6f, 9.7f, 2f, 0.9f);

            Put(BlockKind.Bed, 13.3f, -63.4f, 2f, 1.5f);
            Put(BlockKind.Table, 17f, -57.4f, 1.4f, 0.9f);
            Put(BlockKind.Counter, 18.2f, -64f, 2.2f, 0.7f);

            // The apartments, which are alike.
            Put(BlockKind.Sofa, 53.4f, -38.4f, 2f, 0.9f);
            Put(BlockKind.Counter, 60.4f, -30.6f, 0.7f, 2.2f);
            for (int floor = 1; floor <= 2; floor++)
            {
                Put(BlockKind.Bed, 51.6f, -37.8f, 1.5f, 2f, floor);
                Put(BlockKind.Table, 56.4f, -34.4f, 1.4f, 0.9f, floor);
                Put(BlockKind.Sofa, 60.3f, floor == 1 ? -31.6f : -35.8f, 0.9f, 2f, floor, true);
            }

            // Work.
            Put(BlockKind.Counter, 28f, 20.4f, 4f, 0.8f);
            Put(BlockKind.Counter, 17.6f, -22.6f, 3f, 0.8f);
            Put(BlockKind.Bed, 14f, -29.8f, 1f, 2f);
            Put(BlockKind.Bed, 25.1f, -29f, 1f, 2f);
            Put(BlockKind.Bed, 27f, -29f, 1f, 2f);
            Put(BlockKind.Bed, 38f, -29.8f, 1f, 2f);
            Put(BlockKind.Bed, 14.4f, -20.4f, 2f, 1f, 1);
            Put(BlockKind.Bed, 14.4f, -23.4f, 2f, 1f, 1);
            Put(BlockKind.Bed, 14.4f, -29f, 2f, 1f, 1);
            Put(BlockKind.Bed, 37.6f, -22.6f, 2f, 1f, 1);
            Put(BlockKind.Desk, 31f, -33.4f, 1.6f, 0.8f, 1);

            Put(BlockKind.Desk, -63f, 17f, 1.6f, 0.8f);
            Put(BlockKind.Desk, -53f, 17f, 1.6f, 0.8f);
            Put(BlockKind.Desk, -52f, 10.6f, 1.6f, 0.8f);
            Put(BlockKind.Desk, -53f, 12f, 1.6f, 0.8f, 1);
            Put(BlockKind.Desk, -57f, 12f, 1.6f, 0.8f, 1);
            Put(BlockKind.Table, -53.6f, 18f, 1.8f, 1f, 1);

            foreach (float room in new[] { 0f, 13f })
            {
                foreach (float z in new[] { 59.4f, 62.6f })
                {
                    Put(BlockKind.Desk, 34.2f + room, z, 1.3f, 0.7f);
                    Put(BlockKind.Desk, 40.6f + room, z, 1.3f, 0.7f);
                    Put(BlockKind.Desk, 34.2f + room, z, 1.3f, 0.7f, 1);
                    Put(BlockKind.Desk, 40.6f + room, z, 1.3f, 0.7f, 1);
                }
            }

            Put(BlockKind.Counter, 20.6f, 57.6f, 2.2f, 0.7f);
            Put(BlockKind.Desk, 43f, 11f, 1.6f, 0.8f);
            Put(BlockKind.Desk, 43f, -11f, 1.6f, 0.8f);
            foreach (float side in new[] { -1f, 1f })
            {
                Put(BlockKind.Bed, 57.6f, side * 13.6f, 2f, 1f);
                Put(BlockKind.Bed, 60.8f, side * 13.6f, 2f, 1f);
            }

            Put(BlockKind.Hay, -24.6f, -58f, 1.4f, 0.9f);
            Put(BlockKind.Hay, -12f, -55.2f, 1.4f, 0.9f);
            Put(BlockKind.Hay, -22.4f, -64.8f, 1.4f, 0.9f);

            void Put(BlockKind kind, float x, float z, float width, float depth, int floor = 0, bool isTurned = false) =>
                blocks.Add(new Block(kind, x, z, width, depth, FurnitureHeight, floor * StoreyHeight, isGable: isTurned));
        }

        private void AddStreetThings()
        {
            const float curb = 4.4f;
            const float side = 5.3f;
            for (int i = 0; i < 12; i++)
            {
                float along = -60f + i * 11f;
                float sign = i % 2 == 0 ? 1f : -1f;
                TryAdd(BlockKind.Lamp, sign * curb, along, 0.2f, 4.6f);
                TryAdd(BlockKind.Lamp, along, -sign * curb, 0.2f, 4.6f);
                if (i % 3 == 0) TryAdd(BlockKind.Hydrant, sign * side, along + 2f, 0.3f, 0.7f);
                else TryAdd(BlockKind.Bin, sign * side, along + 2f, 0.55f, 0.92f);
                if (i % 3 != 1) TryAdd(BlockKind.Bin, along + 3f, -sign * side, 0.55f, 0.92f);
            }

            void TryAdd(BlockKind kind, float x, float z, float size, float height)
            {
                const float crossing = 7f;
                const float room = 1.1f;
                if (System.Math.Abs(x) < crossing && System.Math.Abs(z) < crossing) return;
                foreach (Doorway door in doors)
                {
                    if (System.Math.Abs(door.X - x) < 2.5f && System.Math.Abs(door.Z - z) < 2.5f) return;
                }

                // Zombies have to fit in between.
                foreach (Block block in blocks)
                {
                    if (System.Math.Abs(block.X - x) < block.Width / 2f + room
                        && System.Math.Abs(block.Z - z) < block.Depth / 2f + room) return;
                }

                blocks.Add(new Block(kind, x, z, size, size, height));
            }
        }

        private void AddForest()
        {
            // The southwest corner. Uneven, but the same every time.
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    AddTree(-64f + i * 4.6f + j % 2 * 1.7f, -22f - j * 5.3f - i % 2 * 1.9f);
                }
            }

            foreach ((float x, float z) in new[]
            {
                (-52f, 34f), (-56f, 48f), (-44f, 52f), (-20f, 54f), (-10f, 60f), (55f, 30f), (60f, 24f), (52f, -24f),
                (60f, -46f), (32f, -46f), (8f, -52f), (-38f, -46f), (62f, 50f), (28f, 48f), (-48f, 8f)
            })
            {
                AddTree(x, z);
            }
        }

        private void AddStreets()
        {
            AddCar(2f, 14f, false);
            AddCar(-2.2f, 27f, false);
            AddCar(-1.8f, -17f, false);
            AddCar(2.5f, -36f, false);
            AddCar(15f, -1.8f, true);
            AddCar(-20f, 1.8f, true);
            AddCar(-38f, -1.5f, true);

            AddTree(-10f, -20f);
            AddTree(-9f, -27f);
            AddTree(-10.5f, -38f);
            AddTree(8f, -14f);
            AddTree(9f, 9f);
            AddTree(-25f, 30f);
            AddTree(-26f, 14f);
        }

        private static Opening Door(Side side, float offset, float width) => new Opening(side, offset, width, false);

        private static Opening Window(Side side, float offset, float width) => new Opening(side, offset, width, true);

        /// <summary>Sets how the next buildings look.</summary>
        private void Paint(Look wall, Look roof, bool sloped)
        {
            walls = wall;
            cover = roof;
            isGable = sloped;
        }

        private void AddBuilding(float x, float z, float width, float depth, params Opening[] openings)
        {
            AddOuterWalls(x, z, width, depth, 0f, openings);
            roofs.Add(new Block(BlockKind.Wall, x, z, width + WallThickness, depth + WallThickness, WallHeight, 0f,
                cover, walls, isGable));
        }

        private void AddOuterWalls(float x, float z, float width, float depth, float bottom, Opening[] openings)
        {
            AddSide(Side.North, x, z + depth / 2f, width, true, bottom, openings);
            AddSide(Side.South, x, z - depth / 2f, width, true, bottom, openings);
            AddSide(Side.East, x + width / 2f, z, depth, false, bottom, openings);
            AddSide(Side.West, x - width / 2f, z, depth, false, bottom, openings);
        }

        /// <summary>
        /// Puts more floors on the building that was added last. Their stairs lie above each other along
        /// one of the inner walls, with room to walk around the hole at both ends.
        /// </summary>
        /// <param name="count">Floors on top of the ground floor.</param>
        /// <param name="stairSide">North or south wall.</param>
        /// <param name="startX">Where the stairs start.</param>
        /// <param name="direction">1 when they go up to the east, -1 to the west.</param>
        /// <param name="openings">Windows of every upper floor.</param>
        private void AddUpperFloors(int count, Side stairSide, float startX, float direction,
            params Opening[] openings)
        {
            Block ground = roofs[roofs.Count - 1];
            roofs.RemoveAt(roofs.Count - 1);
            float toNorth = stairSide == Side.North ? 1f : -1f;
            float outerZ = ground.Z + toNorth * ground.Depth / 2f;
            float innerZ = outerZ - toNorth * WallThickness;
            float edgeZ = innerZ - toNorth * Flight.Width;
            float west = ground.X - ground.Width / 2f;
            float east = ground.X + ground.Width / 2f;
            float endX = startX + direction * Flight.Length;
            float holeWest = startX < endX ? startX : endX;
            float holeEast = startX < endX ? endX : startX;
            for (int i = 1; i <= count; i++)
            {
                float level = i * StoreyHeight;
                floors.Add(new[]
                {
                    Piece(west, east, ground.Z - toNorth * ground.Depth / 2f, edgeZ, level),
                    Piece(west, holeWest, edgeZ, outerZ, level),
                    Piece(holeEast, east, edgeZ, outerZ, level),
                    Piece(holeWest, holeEast, innerZ, outerZ, level)
                });
                AddOuterWalls(ground.X, ground.Z, ground.Width - WallThickness, ground.Depth - WallThickness, level,
                    openings);
                AddInnerFlight(startX, (edgeZ + innerZ) / 2f, direction, level - StoreyHeight);
            }

            roofs.Add(new Block(BlockKind.Wall, ground.X, ground.Z, ground.Width, ground.Depth,
                WallHeight + count * StoreyHeight, 0f, cover, walls, isGable));

            Block Piece(float fromX, float toX, float fromZ, float toZ, float top) => new Block(BlockKind.Wall,
                (fromX + toX) / 2f, (fromZ + toZ) / 2f, toX - fromX, System.Math.Abs(toZ - fromZ), RoofThickness,
                top - RoofThickness);
        }

        /// <summary>Thin steps, so that there is headroom below them for the stairs underneath.</summary>
        private void AddInnerFlight(float x, float z, float direction, float y)
        {
            const float thickness = 0.2f;
            const float stepLength = Flight.Length / StepCount;
            innerFlights.Add(new Flight(x, z, direction, 0f, y));
            for (int i = 1; i < StepCount; i++)
            {
                blocks.Add(new Block(BlockKind.Stairs, x + direction * (i + 0.5f) * stepLength, z, stepLength,
                    Flight.Width, thickness, y + StoreyHeight * i / StepCount - thickness));
            }
        }

        private void AddSide(Side side, float x, float z, float length, bool alongX, float bottom,
            Opening[] openings)
        {
            float start = -length / 2f;
            foreach (Opening opening in openings)
            {
                if (opening.Side != side) continue;
                float from = opening.Offset - opening.Width / 2f;
                float to = opening.Offset + opening.Width / 2f;
                AddPart(start, from, WallHeight);
                if (opening.IsWindow)
                {
                    AddPart(from, to, SillHeight);
                    float paneY = bottom + SillHeight + PaneHeight / 2f;
                    panes.Add(alongX
                        ? new Pane(x + opening.Offset, paneY, z, opening.Width, true)
                        : new Pane(x, paneY, z + opening.Offset, opening.Width, false));
                }
                else
                {
                    AddPart(from, to, WallHeight - DoorHeight, DoorHeight);
                    for (float at = from + DoorWidth / 2f; at < to; at += DoorWidth)
                    {
                        doors.Add(alongX ? new Doorway(x + at, z, true) : new Doorway(x, z + at, false));
                    }
                }

                start = to;
            }

            AddPart(start, length / 2f, WallHeight);

            void AddPart(float from, float to, float height, float above = 0f)
            {
                float middle = (from + to) / 2f;
                blocks.Add(alongX
                    ? new Block(BlockKind.Wall, x + middle, z, to - from, WallThickness, height, bottom + above, walls)
                    : new Block(BlockKind.Wall, x, z + middle, WallThickness, to - from, height, bottom + above, walls));
            }
        }

        /// <summary>
        /// Stairs outside the building that was added last, along one of its walls, with a landing level
        /// with its roof. The steps are lower than the slope that the player and zombies walk on.
        /// </summary>
        private void AddStairs(float x, float z, float directionX, float directionZ)
        {
            Block roof = roofs[roofs.Count - 1];
            walkableRoofs.Add(roof);
            roofs.RemoveAt(roofs.Count - 1);
            // Solid, because people walk up here.
            blocks.Add(new Block(BlockKind.Vent, roof.X - roof.Width * 0.22f, roof.Z + roof.Depth * 0.18f, 1.3f, 1f, 0.7f,
                RoofTop));
            blocks.Add(new Block(BlockKind.Vent, roof.X + roof.Width * 0.12f, roof.Z - roof.Depth * 0.2f, 0.4f, 0.4f, 0.6f,
                RoofTop));
            flights.Add(new Flight(x, z, directionX, directionZ));
            const float stepLength = Flight.Length / StepCount;
            for (int i = 1; i < StepCount; i++) AddStep(i * stepLength, stepLength, RoofTop * i / StepCount);
            AddStep(Flight.Length, LandingLength, RoofTop);

            void AddStep(float from, float length, float height)
            {
                float middle = from + length / 2f;
                blocks.Add(new Block(BlockKind.Stairs, x + directionX * middle, z + directionZ * middle,
                    directionX == 0f ? Flight.Width : length, directionX == 0f ? length : Flight.Width, height));
            }
        }

        private void AddWall(float x, float z, float width, float depth, float bottom = 0f) =>
            blocks.Add(new Block(BlockKind.Wall, x, z, width, depth, WallHeight, bottom));

        private void AddCar(float x, float z, bool alongX) => blocks.Add(
            new Block(BlockKind.Car, x, z, alongX ? 4.4f : 1.9f, alongX ? 1.9f : 4.4f, 1.5f));

        private void AddTree(float x, float z) => blocks.Add(new Block(BlockKind.Tree, x, z, 0.5f, 0.5f, 3f));

        private void AddLoot(Place place, float x, float z, float y = 0f) => loot.Add((place, new Spot(x, z, y)));
    }
}

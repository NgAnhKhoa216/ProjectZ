using ProjectZ.Core;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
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
        Grave,
        Bed,
        Sofa,
        Table,
        Desk,
        Counter,
        Hay,

        /// <summary>Flat on the floor. Nobody bumps into these three.</summary>
        Rug,
        Papers,
        Stain,

        // From here on they are drawn by ThingModel, and can be turned.
        Couch,
        Armchair,
        Television,
        Bookshelf,
        Plant,
        Piano,
        Dresser,
        Nightstand,
        Refrigerator,
        Stove,
        KitchenSink,
        Cupboard,
        Wardrobe,
        Washer,
        DoubleBed,
        SingleBed,
        HospitalBed,
        Bathtub,
        Toilet,
        Basin,
        OfficeDesk,
        FileCabinet,
        Copier,
        WaterCooler,
        ShopRack,
        Freezer,
        Vending,
        Register,
        Boxes,
        Barrels,
        Pallet,
        MetalRack,
        ToolChest,
        Workbench,
        Tires,
        Machine,
        Monitor,
        Blackboard,
        SchoolDesk,
        Jukebox,
        LockerRow,
        GunRack,
        Bench,
        Pew,
        Altar,
        HayStack,
        Tractor,
        DinnerTable,
        LowTable,
        Chair,
        Container,
        Boat,
        Tent,
        PicnicTable,
        HayRoll,
        Rock,

        // Only add at the end of the things.
        PlaneBody,
        PlaneWing,
        PlaneTail,
        PlaneSeats,
        Shipwreck,
        Mound,
        RadarTower,
        Palisade,
        Sandbags,
        Grill,
        CookPot,

        PlaneNose,
        PlaneEngine,

        /// <summary>On the ground, where nobody bumps into it.</summary>
        PlaneDebris,

        /// <summary>A plain piece of timber of any size.</summary>
        Post,

        // More for the rooms.
        FloorLamp,
        CoatRack,
        Basket,
        CounterRow,
        BlanketChest,
        WasteBin,

        // On the walls, see WallThings.
        Picture,
        Poster,
        WallClock,
        WallShelf,
        NoticeBoard,
        Radiator,

        // On the floor, where nobody bumps into them.
        Clothes,
        Bottles,
        Books,

        // Large things of factories, prisons and shops, drawn by PlantModel.
        BunkBed,
        CellBars,
        TallRack,
        Conveyor,
        Press,
        Turbine,
        Console,
        CarLift,
        CanteenTable,
        Cubicle,
        ClothesRack,
        Checkout,
        WeightBench,
        WashBrush,

        // The same outside. Only add at the end.
        FuelPump,
        Transformer,
        CoolingTower,
        Smokestack,
        StorageTank,
        Generator,
        Dumpster,
        Floodlight,
        Hoop,
        Ladder,

        /// <summary>Flat on the ground, where nobody bumps into them.</summary>
        BlastDoor,
        Rubble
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
        Apartment,
        Hospital,
        Church,
        Factory,
        Garage,
        Motel,
        Diner,
        Military,
        MarketShelf,

        // From here on not places, but what furniture holds.
        Fridge,
        Closet,
        Medicine,
        Drawers,
        Tools,
        Lockers
    }

    public enum Species
    {
        Deer,
        Wolf,
        Bear,
        Boar,
        Leopard,
        Snake,
        Rabbit
    }

    /// <summary>A solid box.</summary>
    public readonly struct Block
    {
        public Block(BlockKind kind, float x, float z, float width, float depth, float height,
            float bottom = 0f, Look look = Look.None, Look wallLook = Look.None, bool isGable = false, byte turn = 0)
        {
            Turn = turn;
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

        /// <summary>Of furniture: 0 looks south, then west, north and east. Width and depth are those after the turn. Of a wall its WallStyle, and of a roof its RoofStyle.</summary>
        public byte Turn { get; }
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
        public Doorway(float x, float z, bool isAlongX, OpeningStyle style = OpeningStyle.Home, float width = TownLayout.DoorWidth)
        {
            Width = width;
            Style = style;
            X = x;
            Z = z;
            IsAlongX = isAlongX;
        }

        public float X { get; }
        public float Z { get; }
        public bool IsAlongX { get; }
        public float Width { get; }
        public OpeningStyle Style { get; }
    }

    /// <summary>The glass of a window: its middle above the sill, and whether its wall runs along x.</summary>
    public readonly struct Pane
    {
        public Pane(float x, float y, float z, float width, bool isAlongX, OpeningStyle style = OpeningStyle.Home)
        {
            Style = style;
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
        public OpeningStyle Style { get; }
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

    /// <summary>A straight road, by its middle.</summary>
    public readonly struct Road
    {
        /// <summary>From the middle to the curb.</summary>
        public const float Half = 4f;
        public const float SidewalkWidth = 1.8f;

        public Road(float x, float z, float length, bool isAlongX, bool isCountry = false)
        {
            IsCountry = isCountry;
            X = x;
            Z = z;
            Length = length;
            IsAlongX = isAlongX;
        }

        public float X { get; }
        public float Z { get; }
        public float Length { get; }
        public bool IsAlongX { get; }

        /// <summary>Old asphalt without sidewalks and lamps.</summary>
        public bool IsCountry { get; }

        /// <summary>Its place on the axis that it does not follow.</summary>
        public float Across => IsAlongX ? Z : X;
        public float Along => IsAlongX ? X : Z;

        /// <summary>Whether a place is on the road with its sidewalks, or closer than this.</summary>
        public bool Covers(float x, float z, float margin) =>
            System.Math.Abs((IsAlongX ? z : x) - Across) < Half + SidewalkWidth + margin
            && System.Math.Abs((IsAlongX ? x : z) - Along) < Length / 2f + SidewalkWidth + margin;
    }

    /// <summary>A car that can be driven: where it stands, and what is left in its tank and of its engine.</summary>
    public readonly struct ParkedCar
    {
        public ParkedCar(VehicleKind kind, Look paint, float x, float z, float yaw, float fuel, float health)
        {
            Kind = kind;
            Paint = paint;
            X = x;
            Z = z;
            Yaw = yaw;
            Fuel = fuel;
            Health = health;
        }

        public VehicleKind Kind { get; }
        public Look Paint { get; }
        public float X { get; }
        public float Z { get; }

        /// <summary>In degrees. 0 looks north.</summary>
        public float Yaw { get; }

        /// <summary>From 0 to 1. The game changes the fuel a little, and some tanks are empty.</summary>
        public float Fuel { get; }
        public float Health { get; }
    }

    /// <summary>
    /// The town as plain data, in metres, with the player starting at 0, 0. It has no Unity types,
    /// so a test can check that every place can be reached.
    /// </summary>
    public sealed partial class TownLayout
    {

        /// <summary>The middle of the road around the old town. The new districts are outside of it.</summary>
        private const float Ring = 77f;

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
        private OpeningStyle openingStyle;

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
            startingZombies.AddRange(OldZombies);
            AddOldTown();
            AddStreets();
            AddForest();
            AddOutskirts();
            AddLandmarks();
            AddIndustry();
            AddSouthTown();
            AddInfill();
            // Those who were in the street before there was a house.
            startingZombies.RemoveAll(spot => System.Array.IndexOf(OldZombies, spot) >= 0 && (spot.Y > 0f || IsBelowRoof(spot.X, spot.Z)));
            FurnishEverything();
            // Last, because they keep away from everything else.
            AddStreetThings();
            AddPorches();
            AddWoods();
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

        /// <summary>Between rooms, with one leaf, and only on the ground floor.</summary>
        public IReadOnlyList<Doorway> InnerDoors => innerDoors;
        private readonly List<Doorway> innerDoors = new List<Doorway>();

        /// <summary>All of them, in the order in which a new game numbers them.</summary>
        public IEnumerable<Doorway> AllDoors => doors.Concat(innerDoors);

        public IReadOnlyList<Pane> Panes => panes;

        /// <summary>Row in the texture, middle of the board, and whether it faces south. Otherwise west.</summary>
        public IReadOnlyList<(int Name, float X, float Z, bool FacesSouth)> SignBoards => signBoards;

        private readonly List<(int Name, float X, float Z, bool FacesSouth)> signBoards = new List<(int, float, float, bool)>();

        public IReadOnlyList<(Place Place, Spot Spot)> Loot => loot;

        /// <summary>The two main roads, the ring around the old town, and those of the outskirts.</summary>
        public static IReadOnlyList<Road> Roads { get; } = new[]
        {
            new Road(0f, 0f, 760f, false), new Road(17f, 0f, 498f, true),
            new Road(0f, Ring, (Ring + Road.Half) * 2f, true), new Road(0f, -Ring, (Ring + Road.Half) * 2f, true),
            new Road(Ring, 0f, (Ring + Road.Half) * 2f, false), new Road(-Ring, 0f, (Ring + Road.Half) * 2f, false),
            new Road(West, -10f, 240f, false), new Road(East, 0f, 250f, false),
            new Road(169f, 70f, 186f, true), new Road(169f, -64f, 186f, true),
            new Road(-2.5f, North, 251f, true, true), new Road(0f, South, 306f, true, true),
            new Road(-200f, 95f, 100f, true, true), new Road(-203f, -95f, 106f, true, true),
            new Road(-5f, Industry, 390f, true), new Road(-5f, SouthTown, 390f, true),
            new Road(-128f, 242.5f, 135f, false, true), new Road(130f, -245f, 130f, false, true)
        }.Concat(SideStreets).ToArray();

        /// <summary>At the back wall of the police station, where it is seen from the south.</summary>
        public Spot Radio { get; } = new Spot(-57f, 20.4f);

        /// <summary>Where the helicopter lands. Nothing stands within the reach of its rotor.</summary>
        public Spot Landing { get; } = new Spot(-113.5f, -42.5f);

        /// <summary>The nearest one to the start has only a little fuel. Only add at the end, because saved games count them.</summary>
        public IReadOnlyList<ParkedCar> Cars { get; } = OldCars.Concat(FarCars).Concat(NewCars).ToArray();

        private static ParkedCar[] OldCars => new[]
        {
            new ParkedCar(VehicleKind.Sedan, Look.CarBlue, 2.3f, -9f, 0f, 0.3f, 0.7f),
            new ParkedCar(VehicleKind.Van, Look.CarWhite, 30f, 88f, 90f, 0.5f, 0.5f),
            new ParkedCar(VehicleKind.Pickup, Look.CarRed, 86f, -34f, 180f, 0.15f, 1f),
            new ParkedCar(VehicleKind.Truck, Look.ArmyGreen, -92f, -40f, 90f, 0.7f, 0.8f),
            new ParkedCar(VehicleKind.Motorbike, Look.CarRed, -2.4f, 46f, 180f, 0.6f, 0.9f),
            new ParkedCar(VehicleKind.Pickup, Look.SidingBlue, 60f, -2.3f, 90f, 0.4f, 0.6f),
            new ParkedCar(VehicleKind.Motorbike, Look.DarkMetal, -60f, -2.4f, 90f, 0.5f, 0.8f),
            new ParkedCar(VehicleKind.Van, Look.CarBlue, -2.3f, -64f, 180f, 0.35f, 0.7f),
            new ParkedCar(VehicleKind.Sedan, Look.CarRust, Ring - 2.3f, -20f, 0f, 0.5f, 0.45f),
            new ParkedCar(VehicleKind.Truck, Look.CarWhite, -Ring + 2.3f, 12f, 180f, 0.4f, 0.7f),
            new ParkedCar(VehicleKind.Motorbike, Look.CarBlue, 20f, Ring - 2.3f, 270f, 0.7f, 1f),
            new ParkedCar(VehicleKind.Sedan, Look.SidingGreen, -28f, -Ring + 2.3f, 90f, 0.6f, 0.8f)
        };

        /// <summary>Where zombies appear during play.</summary>
        public IReadOnlyList<Spot> SpawnPoints { get; } = OldSpawnPoints.Concat(FarSpawnPoints).Concat(NewSpawnPoints).Concat(StreetSpawnPoints).ToArray();

        private static Spot[] OldSpawnPoints => new[]
        {
            new Spot(0f, 46f), new Spot(0f, -46f), new Spot(-46f, 0f), new Spot(35f, 0f),
            new Spot(44f, 43f), new Spot(-47f, -42f), new Spot(44f, -42f), new Spot(-46f, 26f),
            new Spot(-26f, 24f), new Spot(20f, 10f), new Spot(-9f, -12f), new Spot(8f, -26f),
            new Spot(-26f, 3f), new Spot(7f, 28f), new Spot(-26f, 43f), new Spot(-6f, -34f),
            new Spot(0f, 66f), new Spot(-65f, 0f), new Spot(0f, -66f), new Spot(65f, 0f),
            new Spot(-62f, 42f), new Spot(-34f, 60f), new Spot(64f, 40f), new Spot(63f, -36f),
            new Spot(38f, -60f), new Spot(-50f, -60f), new Spot(-62f, -8f), new Spot(65f, 66f),
            new Spot(0f, 90f), new Spot(0f, 122f), new Spot(-36f, 84f), new Spot(-90f, 84f), new Spot(70f, 88f),
            new Spot(86f, 72f), new Spot(118f, 88f), new Spot(84f, 6f), new Spot(122f, 0f), new Spot(84f, -46f),
            new Spot(118f, -60f), new Spot(76f, -92f), new Spot(12f, -90f), new Spot(0f, -124f), new Spot(-46f, -88f),
            new Spot(-46f, -118f), new Spot(-84f, -84f), new Spot(-84f, -8f), new Spot(-122f, 0f), new Spot(-84f, 60f),
            new Spot(77f, 40f), new Spot(-77f, 20f), new Spot(40f, 77f), new Spot(-40f, -77f)
        };

        /// <summary>Where a zombie already waits when the game starts.</summary>
        public IReadOnlyList<Spot> StartingZombies => startingZombies;

        private static Spot[] OldZombies => new[]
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
            new Spot(27f, 98f), new Spot(48f, 98f), new Spot(27f, 108f), new Spot(38f, 108f), new Spot(49f, 108f),
            new Spot(30f, 98f, StoreyHeight), new Spot(38f, 110f, StoreyHeight), new Spot(49f, 110f, StoreyHeight),
            new Spot(-22f, 93f), new Spot(-46f, 93f), new Spot(-70f, 93f), new Spot(-34f, 113f), new Spot(-60f, 113f),
            new Spot(102f, 98f), new Spot(102f, 108f), new Spot(96f, 38f), new Spot(104f, 46f), new Spot(110f, 28f),
            new Spot(98f, -20f), new Spot(26f, -98f), new Spot(42f, -98f), new Spot(58f, -98f), new Spot(-28f, -96f),
            new Spot(16f, -119f), new Spot(-116f, -27f), new Spot(-116f, -53f), new Spot(-94f, -54f), new Spot(-95f, -26f),
            new Spot(-108f, -40f), new Spot(-112f, -40f), new Spot(-104f, 34f),
            new Spot(57f, -31f, StoreyHeight), new Spot(50f, -36f, StoreyHeight), new Spot(56f, -31f, StoreyHeight * 2f)
        };

        /// <summary>Where animals live. Deer keep to the fields, and wolves and bears to the woods.</summary>
        public IReadOnlyList<(Species Species, Spot Spot, int Count)> AnimalHomes { get; } = OldAnimals.Concat(FarAnimals).Concat(NewAnimals).ToArray();

        private static (Species, Spot, int)[] OldAnimals => new[]
        {
            (Species.Deer, new Spot(40f, -60f), 3),
            (Species.Deer, new Spot(-30f, 56f), 3),
            (Species.Deer, new Spot(30f, -48f), 2),
            (Species.Wolf, new Spot(-55f, -36f), 3),
            (Species.Bear, new Spot(-60f, 54f), 1),
            (Species.Bear, new Spot(62f, 36f), 1),
            (Species.Deer, new Spot(-104f, 12f), 3),
            (Species.Wolf, new Spot(104f, -104f), 3),
            (Species.Bear, new Spot(-106f, 100f), 1),
            (Species.Deer, new Spot(110f, 74f), 2)
        };

        private void AddOldTown()
        {
            AddHomeAt(-36f, 34f, Side.South);
            // One with a flat roof and stairs up to it.
            AddPlan(HallHome, -16f, 34f, Side.South, false, Look.BrickRed, Look.RoofTar, false);
            AddStairs(-16f - 8f - 0.15f - Flight.Width / 2f, 32f, 0f, 1f);
            AddLoot(Place.Home, -11f, 38f, RoofTop);
            AddHomeAt(-36f, 14f, Side.South);
            AddHomeAt(-15f, 13f, Side.South);

            AddPlan(Supermarket, 26f, 28f, Side.South);
            AddStairs(10.95f, 22f, 0f, 1f);
            AddLoot(Place.Market, 36f, 34f, RoofTop);
            AddPlan(TownClinic, 26f, -26f, Side.North);
            AddPlan(Depot, -28f, -27f, Side.North);

            // The checkpoint and the camp behind it.
            foreach ((float x, float z, float depth) in new[] { (38f, 5.5f, 6f), (38f, -5.5f, 6f), (32f, 2.5f, 3f), (52f, 5f, 5f), (52f, -5f, 5f) }) blocks.Add(new Block(BlockKind.Barrier, x, z, 0.8f, depth, 1f));
            blocks.Add(new Block(BlockKind.Crate, 63f, 4f, 2f, 2f, 1.3f));
            foreach (float side in new[] { 1f, -1f })
            {
                Side front = side > 0f ? Side.South : Side.North;
                AddHouse(Place.Checkpoint, 43f, side * 9.5f, 7f, 6f, front, 0, Look.Concrete, Look.RoofTar, false);
                AddHouse(Place.Camp, 59f, side * 11.5f, 12f, 8f, front, 0, Look.BarnRed, Look.ShinglesBrown, true);
            }

            AddPlan(Station, 18f, 60f, Side.West);
            AddPumps(8.3f, 60f, false);
            AddPlan(PolicePost, -58f, 14f, Side.South);
            AddCar(-54f, 3.6f, true);

            // The farm with its fenced field.
            AddHouse(Place.Farm, -18f, -60f, 18f, 12f, Side.East, 0, Look.BarnRed, Look.ShinglesDark, true);
            AddHomeAt(20f, -60f, Side.West);
            blocks.Add(new Block(BlockKind.Fence, 44f, -53f, 24f, 0.2f, 1.1f));
            blocks.Add(new Block(BlockKind.Fence, 56f, -59f, 0.2f, 12f, 1.1f));

            AddPlan(SmallSchool, 44f, 60f, Side.South);
            AddHouse(Place.Apartment, 53.5f, -33f, 16f, 13f, Side.West, 2, Look.BrickTan, Look.RoofTar, false);

            AddPlan(TownHospital, 38f, 105f, Side.South);
            AddCar(46f, 88f, true);
            AddCar(22f, 88f, true);
            AddCar(-2f, 101f, false);

            foreach ((float x, float z) in new[] { (-22f, 94f), (-46f, 94f), (-70f, 94f), (-34f, 114f), (-60f, 114f) }) AddHomeAt(x, z, Side.South);
            foreach (float x in new[] { -34f, -58f }) blocks.Add(new Block(BlockKind.Fence, x, 94f, 0.2f, 12f, 1.1f));
            AddCar(-12f, 92f, false);
            AddCar(-40f, 79f, true);

            AddHouse(Place.Church, 102f, 104f, 12f, 20f, Side.South, 0, Look.SidingWhite, Look.ShinglesDark, true);
            for (int i = 0; i < 12; i++) blocks.Add(new Block(BlockKind.Grave, 113f + i % 3 * 3.4f, 97f + i / 3 * 4.2f, 0.8f, 0.25f, 0.95f));

            AddPlan(Works, 104f, 37f, Side.West);
            blocks.Add(new Block(BlockKind.Crate, 124f, 30f, 2.5f, 2.5f, 1.8f));
            AddCar(79f, 30f, false);
            AddPlan(SmallGarage, 98f, -22f, Side.West);
            foreach ((float x, float z) in new[] { (87f, -44f), (90.5f, -44f), (94f, -44.5f) }) AddCar(x, z, false);

            AddPlan(Motel, 42f, -98f, Side.South);
            AddCar(30f, -108f, false);
            AddCar(50f, -107.5f, false);
            AddPlan(Diner, -26f, -96f, Side.South);
            AddCar(-13f, -100f, false);
            AddPlan(Station, 18f, -118f, Side.West);
            AddPumps(8.3f, -118f, false);

            AddOldBase();
            AddHouse(Place.Camp, -104f, 36f, 13f, 10f, Side.South, 0, Look.BarnRed, Look.ShinglesBrown, true);
        }

        private void AddOldBase()
        {
            const float west = -126f, east = -86f, north = -17f, south = -63f;
            AddYard(west, east, south, north, 2.6f, (Side.East, 0f));
            AddPlan(OldBarracks, -116f, -26f, Side.South);
            AddPlan(OldBarracks, -116f, -54f, Side.North);
            AddPlan(OldCommand, -95f, -25f, Side.South);
            AddPlan(OldArmory, -95f, -55f, Side.North);
            blocks.Add(new Block(BlockKind.Barrier, -83.4f, -36f, 0.8f, 2.4f, 1f));
            blocks.Add(new Block(BlockKind.Barrier, -83.4f, -44f, 0.8f, 2.4f, 1f));
            blocks.Add(new Block(BlockKind.Crate, -104f, -58f, 3f, 2f, 1.3f));
            blocks.Add(new Block(BlockKind.Crate, -122f, -40f, 2f, 3f, 1.3f));
            blocks.Add(new Block(BlockKind.Crate, -104.6f, -22f, 2.4f, 2.4f, 1.8f));
        }

        private void AddStreetThings()
        {
            const float curb = 4.4f;
            const float side = 5.3f;
            // Only what stands at a street can be in the way, and there are thousands of others.
            List<Block> atStreets = blocks.Where(block => block.Bottom < 5f && Roads.Any(road => road.Covers(block.X, block.Z, 2f + System.Math.Max(block.Width, block.Depth) / 2f))).ToList();
            for (int i = 0; i < 23; i++)
            {
                float along = -121f + i * 11f;
                float sign = i % 2 == 0 ? 1f : -1f;
                TryAdd(BlockKind.Lamp, sign * curb, along, 0.2f, 4.6f);
                TryAdd(BlockKind.Lamp, along, -sign * curb, 0.2f, 4.6f);
                if (i % 3 == 0) TryAdd(BlockKind.Hydrant, sign * side, along + 2f, 0.3f, 0.7f);
                else TryAdd(BlockKind.Bin, sign * side, along + 2f, 0.55f, 0.92f);
                if (i % 3 != 1) TryAdd(BlockKind.Bin, along + 3f, -sign * side, 0.55f, 0.92f);
            }

            for (int i = 0; i < 12; i++)
            {
                float along = -71.5f + i * 13f;
                foreach (float edge in new[] { -Ring, Ring })
                {
                    float toward = i % 2 == 0 ? curb : -curb;
                    TryAdd(BlockKind.Lamp, along, edge + toward, 0.2f, 4.6f);
                    TryAdd(BlockKind.Lamp, edge - toward, along, 0.2f, 4.6f);
                    if (i % 3 == 0) TryAdd(BlockKind.Bin, along + 3f, edge + (i % 2 == 0 ? side : -side), 0.55f, 0.92f);
                    if (i % 3 == 1) TryAdd(BlockKind.Hydrant, edge + (i % 2 == 0 ? side : -side), along + 3f, 0.3f, 0.7f);
                }
            }

            // The roads of the outskirts, where there is less of everything.
            foreach (Road road in Roads.Skip(6).Where(road => !road.IsCountry).Concat(new[] { Roads[0], Roads[1] }))
            {
                bool isOld = road.Length > 400f;
                for (float along = -road.Length / 2f + 8f; along < road.Length / 2f - 4f; along += 19f)
                {
                    // The old town has its own.
                    if (isOld && System.Math.Abs(road.Along + along) < 134f) continue;
                    int number = (int)System.Math.Abs(along / 19f);
                    float sign = number % 2 == 0 ? 1f : -1f;
                    Along(BlockKind.Lamp, along, sign * curb, 0.2f, 4.6f);
                    if (number % 3 == 0) Along(BlockKind.Hydrant, along + 3f, sign * side, 0.3f, 0.7f);
                    else Along(BlockKind.Bin, along + 3f, sign * side, 0.55f, 0.92f);
                }

                void Along(BlockKind kind, float along, float aside, float size, float height)
                {
                    if (road.IsAlongX) TryAdd(kind, road.Along + along, road.Across + aside, size, height);
                    else TryAdd(kind, road.Across + aside, road.Along + along, size, height);
                }
            }

            void TryAdd(BlockKind kind, float x, float z, float size, float height)
            {
                const float room = 1.1f;
                foreach (Road road in Roads)
                {
                    // On its sidewalk, but not in the lane of another road.
                    float across = System.Math.Abs((road.IsAlongX ? z : x) - road.Across);
                    if (across < Road.Half + 0.2f && road.Covers(x, z, 0f)) return;
                }

                foreach (Doorway door in doors)
                {
                    if (System.Math.Abs(door.X - x) < 2.5f && System.Math.Abs(door.Z - z) < 2.5f) return;
                }

                // Zombies have to fit in between.
                foreach (Block block in atStreets)
                {
                    if (System.Math.Abs(block.X - x) < block.Width / 2f + room
                        && System.Math.Abs(block.Z - z) < block.Depth / 2f + room) return;
                }

                var added = new Block(kind, x, z, size, size, height);
                blocks.Add(added);
                atStreets.Add(added);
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

        /// <summary>
        /// Trees wherever nothing else is. The corners are real woods, and between the houses there are only a few.
        /// </summary>
        private void AddWoods()
        {
            const float inner = Ring + Road.Half + Road.SidewalkWidth + 1.5f;
            var trees = new List<(float X, float Z)>();
            // By squares, because asking every block about every place takes seconds.
            const float square = 20f, reach = 9f;
            var blocksAt = new Dictionary<(int, int), List<Block>>();
            var treesAt = new Dictionary<(int, int), List<(float X, float Z)>>();
            foreach (Block block in blocks)
            {
                // Furniture stands below a roof, where nothing grows anyway.
                bool isIndoors = block.Kind >= BlockKind.Bed && !ThingModel.IsOutdoors(block.Kind) && block.Kind != BlockKind.Barrels && block.Kind != BlockKind.Pallet;
                if (block.Bottom > 1f || isIndoors) continue;
                for (int column = SquareOf(block.X - block.Width / 2f - reach); column <= SquareOf(block.X + block.Width / 2f + reach); column++)
                {
                    for (int row = SquareOf(block.Z - block.Depth / 2f - reach); row <= SquareOf(block.Z + block.Depth / 2f + reach); row++) ListAt(blocksAt, column, row).Add(block);
                }
            }

            for (int i = 0; i < 18000; i++)
            {
                float x = (MeshShape.Noise(i * 2 + 40000) * 2f - 1f) * TownLand.HalfWidth;
                float z = (MeshShape.Noise(i * 2 + 40001) * 2f - 1f) * TownLand.HalfDepth;
                if (!TownLand.IsLand(x, z, 1.5f)) continue;
                char land = TownLand.At(x, z);
                float far = System.Math.Max(System.Math.Abs(x), System.Math.Abs(z)), near = System.Math.Min(System.Math.Abs(x), System.Math.Abs(z));
                // The corners of the old town are woods as well.
                bool isWood = land == 'f' || near > 66f && far < 131f, isTown = far < inner;
                if (land == 'w' || land == 's' || !isWood && i % 4 != 0) continue;
                if (!IsFree(x, z, isWood ? 3f : isTown ? 6.5f : land == 'm' ? 7.5f : 6f)) continue;
                trees.Add((x, z));
                for (int column = SquareOf(x - reach); column <= SquareOf(x + reach); column++)
                {
                    for (int row = SquareOf(z - reach); row <= SquareOf(z + reach); row++) ListAt(treesAt, column, row).Add((x, z));
                }
            }

            foreach ((float x, float z) in trees) AddTree(x, z);
            AddRocks();

            // Solid, and high enough to hide behind. In a few sizes, because each needs a shape of its own.
            void AddRocks()
            {
                const float fromRoad = 1.5f;
                var sizes = new[] { (1f, 0.65f, 0.9f), (1.35f, 0.85f, 1.1f), (1.7f, 1.05f, 1.4f), (2.2f, 1.3f, 1.7f) };
                for (int i = 0; i < 2600; i++)
                {
                    float x = (MeshShape.Noise(i * 2 + 90000) * 2f - 1f) * TownLand.HalfWidth, z = (MeshShape.Noise(i * 2 + 90001) * 2f - 1f) * TownLand.HalfDepth;
                    if (!TownLand.IsLand(x, z, 2f)) continue;
                    char land = TownLand.At(x, z);
                    // Most are in the woods, and hardly any between the houses.
                    if (land == 'w' || land == 's' || land != 'f' && i % (land == 'm' ? 2 : 4) != 0) continue;
                    (float width, float height, float depth) = sizes[(int)(MeshShape.Noise(i + 95000) * 3.99f)];
                    if (Roads.Any(road => road.Covers(x, z, fromRoad)) || !IsFree(x, z, 2.6f)) continue;
                    bool isTurned = i % 2 == 1;
                    blocks.Add(new Block(BlockKind.Rock, x, z, isTurned ? depth : width, isTurned ? width : depth, height, turn: (byte)(i % 4)));
                    // The next one keeps away from it, as from a tree.
                    for (int column = SquareOf(x - reach); column <= SquareOf(x + reach); column++) for (int row = SquareOf(z - reach); row <= SquareOf(z + reach); row++) ListAt(treesAt, column, row).Add((x, z));
                }
            }

            int SquareOf(float place) => (int)System.Math.Floor(place / square);

            List<T> ListAt<T>(Dictionary<(int, int), List<T>> all, int column, int row)
            {
                if (!all.TryGetValue((column, row), out List<T> list)) all.Add((column, row), list = new List<T>());
                return list;
            }

            bool IsFree(float x, float z, float spacing)
            {
                const float room = 1.6f;
                foreach (Road road in Roads) if (road.Covers(x, z, 1f)) return false;
                foreach (Arrival arrival in Arrivals) foreach (Spot start in arrival.Spots) if (IsNear(start.X, start.Z, 5f)) return false;
                foreach (Spot trap in BearTraps) if (IsNear(trap.X, trap.Z, 2f)) return false;
                foreach (Spot box in StartingZombies) if (IsNear(box.X, box.Z, 2f)) return false;
                if (IsNear(Landing.X, Landing.Z, 9f)) return false;
                foreach ((float otherX, float otherZ) in ListAt(treesAt, SquareOf(x), SquareOf(z))) if (IsNear(otherX, otherZ, spacing)) return false;
                foreach (Doorway door in doors) if (IsNear(door.X, door.Z, 5f)) return false;
                foreach (ParkedCar car in Cars) if (IsNear(car.X, car.Z, 7f)) return false;
                foreach (Spot spot in SpawnPoints) if (IsNear(spot.X, spot.Z, 2f)) return false;
                foreach ((Species _, Spot home, int _) in AnimalHomes) if (IsNear(home.X, home.Z, 4f)) return false;
                foreach (Block roof in roofs) if (IsInside(roof, 2f)) return false;
                foreach (Block roof in walkableRoofs) if (IsInside(roof, 2f)) return false;
                foreach (Block yard in paved) if (IsInside(yard, 0.6f)) return false;
                foreach ((Place _, Spot box) in loot) if (IsNear(box.X, box.Z, 2.5f)) return false;
                // Zombies climb through them.
                foreach (Pane pane in panes) if (IsNear(pane.X, pane.Z, 3f)) return false;
                foreach (Flight flight in flights) if (IsNear(flight.X, flight.Z, Flight.Length + 1f)) return false;
                foreach (Block block in ListAt(blocksAt, SquareOf(x), SquareOf(z))) if (IsInside(block, room)) return false;
                return true;

                bool IsNear(float otherX, float otherZ, float distance) =>
                    (x - otherX) * (x - otherX) + (z - otherZ) * (z - otherZ) < distance * distance;

                bool IsInside(in Block block, float margin) =>
                    System.Math.Abs(x - block.X) < block.Width / 2f + margin && System.Math.Abs(z - block.Z) < block.Depth / 2f + margin;
            }
        }

        /// <summary>One bit for each square metre on which grass can grow, from the south west, row by row.</summary>
        public byte[] FindGrass()
        {
            const int size = (int)(TownLand.HalfWidth * 2f), rows = (int)(TownLand.HalfDepth * 2f);
            var isTaken = new bool[size * rows];
            foreach (Block block in blocks) if (block.Bottom < 1f && block.Kind != BlockKind.Tree) Take(block.X, block.Z, block.Width, block.Depth);
            foreach (Block roof in roofs) Take(roof.X, roof.Z, roof.Width, roof.Depth);
            foreach (Block roof in WalkableRoofs) Take(roof.X, roof.Z, roof.Width, roof.Depth);
            foreach (Block yard in paved) Take(yard.X, yard.Z, yard.Width, yard.Depth);
            Take(Landing.X, Landing.Z, 11f, 11f);
            var free = new byte[(size * rows + 7) / 8];
            for (int i = 0; i < isTaken.Length; i++)
            {
                float x = i % size + 0.5f - TownLand.HalfWidth, z = i / size + 0.5f - TownLand.HalfDepth;
                char land = TownLand.At(x, z);
                // Beyond the edge grass goes on, because it is seen from here.
                if (land == 's' || land == '~' || land == 'w') continue;
                bool isRoad = false;
                foreach (Road road in Roads) isRoad |= road.Covers(x, z, 0.6f);
                if (!isRoad && !isTaken[i]) free[i / 8] |= (byte)(1 << (i % 8));
            }

            return free;

            void Take(float x, float z, float width, float depth)
            {
                // Half a cell further, so that nothing grows through a wall.
                const float margin = 0.55f;
                int west = Cell(x - width / 2f - margin, TownLand.HalfWidth, size), east = Cell(x + width / 2f + margin, TownLand.HalfWidth, size);
                int south = Cell(z - depth / 2f - margin, TownLand.HalfDepth, rows), north = Cell(z + depth / 2f + margin, TownLand.HalfDepth, rows);
                for (int row = south; row <= north; row++) for (int column = west; column <= east; column++) isTaken[row * size + column] = true;
            }

            int Cell(float place, float half, int count) => System.Math.Max(0, System.Math.Min(count - 1, (int)System.Math.Floor(place + half)));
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
            AddTree(-25f, 24f);
        }

        private static Opening Door(Side side, float offset, float width) => new Opening(side, offset, width, false);

        private static Opening Window(Side side, float offset, float width) => new Opening(side, offset, width, true);

        /// <summary>Sets how the next buildings look.</summary>
        private void Paint(Look wall, Look roof, bool sloped)
        {
            walls = wall;
            cover = roof;
            isGable = sloped;
            wallStyle = default;
            roofStyle = default;
        }

        private void AddBuilding(float x, float z, float width, float depth, params Opening[] openings)
        {
            AddOuterWalls(x, z, width, depth, 0f, openings);
            roofs.Add(new Block(BlockKind.Wall, x, z, width + WallThickness, depth + WallThickness, WallHeight, 0f,
                cover, walls, isGable, roofStyle.Packed));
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
                WallHeight + count * StoreyHeight, 0f, cover, walls, isGable, roofStyle.Packed));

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
            byte look = wallStyle.Facing(side == Side.South || side == Side.West).Packed;
            float start = -length / 2f;
            foreach (Opening opening in openings)
            {
                if (opening.Side != side) continue;
                float from = opening.Offset - opening.Width / 2f;
                float to = opening.Offset + opening.Width / 2f;
                if (from < start) throw new System.InvalidOperationException($"The openings of {x}, {z} are not in order");
                AddPart(start, from, WallHeight);
                if (opening.IsWindow)
                {
                    AddPart(from, to, SillHeight);
                    float paneY = bottom + SillHeight + PaneHeight / 2f;
                    panes.Add(alongX
                        ? new Pane(x + opening.Offset, paneY, z, opening.Width, true, openingStyle)
                        : new Pane(x, paneY, z + opening.Offset, opening.Width, false, openingStyle));
                }
                else
                {
                    AddPart(from, to, WallHeight - DoorHeight, DoorHeight);
                    OpeningStyle style = opening.Width > DoorWidth ? OpeningStyle.Gate : openingStyle;
                    for (float at = from + DoorWidth / 2f; at < to; at += DoorWidth)
                    {
                        doors.Add(alongX ? new Doorway(x + at, z, true, style) : new Doorway(x, z + at, false, style));
                    }
                }

                start = to;
            }

            AddPart(start, length / 2f, WallHeight);

            void AddPart(float from, float to, float height, float above = 0f)
            {
                float middle = (from + to) / 2f;
                blocks.Add(alongX
                    ? new Block(BlockKind.Wall, x + middle, z, to - from, WallThickness, height, bottom + above, walls, turn: look)
                    : new Block(BlockKind.Wall, x, z + middle, WallThickness, to - from, height, bottom + above, walls, turn: look));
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
            AddSteps(x, z, directionX, directionZ);
        }

        /// <summary>Up to a walkable roof, with a landing at the end.</summary>
        private void AddSteps(float x, float z, float directionX, float directionZ)
        {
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

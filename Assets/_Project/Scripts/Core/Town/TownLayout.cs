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
        Books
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

        /// <summary>Of furniture: 0 looks south, then west, north and east. Width and depth are those after the turn.</summary>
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
            AddHospital();
            AddSuburb();
            AddChurch();
            AddFactory();
            AddGarage();
            AddMotel();
            AddDiner();
            AddFuelStop();
            AddMilitaryBase();
            AddCabin();
            AddForest();
            AddFurniture();
            firstNewRoof = roofs.Count;
            AddOutskirts();
            AddLandmarks();
            FurnishEverything();
            // Last, because they keep away from everything else.
            AddStreetThings();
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

        public IReadOnlyList<Pane> Panes => panes;

        /// <summary>Row in the texture, middle of the board, and whether it faces south. Otherwise west.</summary>
        public IReadOnlyList<(int Name, float X, float Z, bool FacesSouth)> SignBoards => signBoards;

        private readonly List<(int Name, float X, float Z, bool FacesSouth)> signBoards = new List<(int, float, float, bool)>
        {
            (0, 20f, 17.75f, true), (1, 12.75f, -29f, false), (2, -55f, 6.75f, true), (3, 44f, 52.75f, true),
            (4, 11.75f, 60f, false), (5, -28f, -37.25f, true), (6, 46.75f, -33f, false),
            (8, 38f, 93.75f, true), (9, 87.75f, 38f, false), (10, 88.75f, -22f, false), (7, 42f, -102.75f, true),
            (11, -31.5f, -101.75f, true), (4, 11.75f, -118f, false)
        };

        public IReadOnlyList<(Place Place, Spot Spot)> Loot => loot;

        /// <summary>The two main roads, the ring around the old town, and those of the outskirts.</summary>
        public static IReadOnlyList<Road> Roads { get; } = new[]
        {
            new Road(0f, 0f, 430f, false), new Road(17f, 0f, 498f, true),
            new Road(0f, Ring, (Ring + Road.Half) * 2f, true), new Road(0f, -Ring, (Ring + Road.Half) * 2f, true),
            new Road(Ring, 0f, (Ring + Road.Half) * 2f, false), new Road(-Ring, 0f, (Ring + Road.Half) * 2f, false),
            new Road(West, -10f, 240f, false), new Road(East, 0f, 250f, false),
            new Road(169f, 70f, 186f, true), new Road(169f, -64f, 186f, true),
            new Road(0f, North, 246f, true, true), new Road(0f, South, 306f, true, true),
            new Road(-200f, 95f, 100f, true, true), new Road(-203f, -95f, 106f, true, true)
        };

        /// <summary>At the back wall of the police station, where it is seen from the south.</summary>
        public Spot Radio { get; } = new Spot(-54.1f, 20.4f);

        /// <summary>Where the helicopter lands. Nothing stands within the reach of its rotor.</summary>
        public Spot Landing { get; } = new Spot(-113.5f, -42.5f);

        /// <summary>The nearest one to the start has only a little fuel. Only add at the end, because saved games count them.</summary>
        public IReadOnlyList<ParkedCar> Cars { get; } = OldCars.Concat(FarCars).ToArray();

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
        public IReadOnlyList<Spot> SpawnPoints { get; } = OldSpawnPoints.Concat(FarSpawnPoints).ToArray();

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
        public IReadOnlyList<(Species Species, Spot Spot, int Count)> AnimalHomes { get; } = OldAnimals.Concat(FarAnimals).ToArray();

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
            AddLoot(Place.Market, 13.2f, 37f);
            AddLoot(Place.Market, 20.5f, 37f);
            AddLoot(Place.Market, 25.5f, 37f);
            AddLoot(Place.Market, 39f, 37f);
            AddLoot(Place.Market, 39f, 19.2f);
            AddLoot(Place.Market, 13.2f, 26f);
            // Every shelf is searched in three parts.
            for (int i = 0; i < 12; i++) AddLoot(Place.MarketShelf, 18f + i / 3 * 5f, 26f + i % 3 * 3f);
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
        }

        private void AddStreetThings()
        {
            const float curb = 4.4f;
            const float side = 5.3f;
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

        private void AddHospital()
        {
            Paint(Look.SidingWhite, Look.RoofTar, false);
            AddBuilding(38f, 105f, 34f, 22f, Window(Side.South, -10f, 4f), Door(Side.South, 0f, 4f),
                Door(Side.West, -7f, 2f), Window(Side.North, 0f, 3f));
            AddUpperFloors(1, Side.South, 45f, 1f, Window(Side.North, -11f, 3f), Window(Side.North, 0f, 3f),
                Window(Side.North, 11f, 3f), Window(Side.West, 3f, 2f));
            for (int floor = 0; floor < 2; floor++)
            {
                float level = floor * StoreyHeight;
                // A corridor in the south, and three wards.
                AddWall(23.6f, 101f, 4.8f, WallThickness, level);
                AddWall(32.5f, 101f, 9f, WallThickness, level);
                AddWall(43.5f, 101f, 9f, WallThickness, level);
                AddWall(52.4f, 101f, 4.8f, WallThickness, level);
                foreach (float x in new[] { 32.5f, 43.5f }) AddWall(x, 108.4f, WallThickness, 14.5f, level);
                float aside = floor * 0.2f;
                AddLoot(Place.Hospital, 22.3f + aside, 115f, level);
                AddLoot(Place.Hospital, 31.3f - aside, 115f, level);
                AddLoot(Place.Hospital, 44.7f + aside, 115f, level);
                AddLoot(Place.Hospital, 53.6f - aside, 115f, level);
                foreach (float z in new[] { 104.6f, 108f, 111.4f })
                {
                    Put(BlockKind.Bed, 22.5f, z, 2f, 1f, floor);
                    Put(BlockKind.Bed, 34f, z, 2f, 1f, floor);
                    Put(BlockKind.Bed, 53.4f, z, 2f, 1f, floor);
                }
            }

            Put(BlockKind.Counter, 31f, 98.6f, 3f, 0.8f);
            Put(BlockKind.Desk, 41.6f, 113f, 1.6f, 0.8f, 1);
            AddCar(46f, 88f, true);
            AddCar(22f, 88f, true);
            AddCar(-2f, 101f, false);
        }

        private void AddSuburb()
        {
            AddHome(-22f, 94f, 12f, 10f, Look.SidingBlue, Look.ShinglesDark, 1f);
            AddHome(-46f, 94f, 12f, 10f, Look.SidingWhite, Look.ShinglesBrown, -1f);
            AddHome(-70f, 94f, 10f, 10f, Look.BrickRed, Look.ShinglesDark, 1f);
            AddHome(-34f, 114f, 12f, 10f, Look.SidingGreen, Look.ShinglesBrown, -1f);
            AddHome(-60f, 114f, 12f, 10f, Look.BrickTan, Look.ShinglesDark, 1f);
            foreach (float x in new[] { -34f, -58f }) blocks.Add(new Block(BlockKind.Fence, x, 94f, 0.2f, 12f, 1.1f));
            AddCar(-12f, 92f, false);
            AddCar(-40f, 79f, true);
        }

        /// <summary>One room with a door in the south. A side of -1 is its mirror image.</summary>
        private void AddHome(float x, float z, float width, float depth, Look wall, Look roof, float side)
        {
            Paint(wall, roof, true);
            AddBuilding(x, z, width, depth, Door(Side.South, 0f, 2f), Window(Side.East, 0f, 2f), Window(Side.West, 0f, 2f));
            float edge = width / 2f - 0.15f;
            float back = depth / 2f - 0.15f;
            AddLoot(Place.Home, x - side * (edge - 0.7f), z + back - 0.5f);
            AddLoot(Place.Home, x + side * (edge - 0.7f), z - back + 0.6f);
            Put(BlockKind.Bed, x + side * (edge - 1f), z + back - 1.2f, 1.5f, 2f);
            Put(BlockKind.Counter, x, z + back - 0.5f, 2.2f, 0.7f);
            Put(BlockKind.Sofa, x - side * (edge - 1.3f), z - back + 0.7f, 2f, 0.9f);
        }

        private void AddChurch()
        {
            Paint(Look.SidingWhite, Look.ShinglesDark, true);
            AddBuilding(102f, 104f, 12f, 20f, Door(Side.South, 0f, 2f), Window(Side.East, 0f, 2f), Window(Side.West, 0f, 2f));
            for (int i = 0; i < 4; i++)
            {
                foreach (float side in new[] { -1f, 1f }) Put(BlockKind.Counter, 102f + side * 3.2f, 99.5f + i * 2.4f, 3.2f, 0.7f);
            }

            Put(BlockKind.Table, 102f, 110.6f, 2.4f, 1f);
            AddLoot(Place.Church, 97.4f, 112.8f);
            AddLoot(Place.Church, 106.6f, 112.8f);
            for (int i = 0; i < 12; i++)
            {
                blocks.Add(new Block(BlockKind.Grave, 113f + i % 3 * 3.4f, 97f + i / 3 * 4.2f, 0.8f, 0.25f, 0.95f));
            }
        }

        private void AddFactory()
        {
            Paint(Look.MetalSheet, Look.MetalSheet, true);
            AddBuilding(104f, 38f, 32f, 34f, Door(Side.South, 10f, 2f), Door(Side.West, 0f, 4f));
            // An office in the northeast.
            AddWall(110f, 46.5f, WallThickness, 5f);
            AddWall(110f, 53f, WallThickness, 3.6f);
            AddWall(114.9f, 44f, 10f, WallThickness);
            Put(BlockKind.Desk, 116f, 50f, 1.6f, 0.8f);
            for (int i = 0; i < 3; i++)
            {
                blocks.Add(new Block(BlockKind.Shelf, 95f + i * 6f, 27f, 1.2f, 7f, 1.7f));
                blocks.Add(new Block(BlockKind.Crate, 93f + i * 5.5f, 50f - i % 2 * 2f, 2.6f, 2.2f, 1.3f + i % 2 * 0.6f));
            }

            blocks.Add(new Block(BlockKind.Barrier, 104f, 38f, 8f, 1.4f, 1.1f));
            AddLoot(Place.Factory, 89f, 54.2f);
            AddLoot(Place.Factory, 100f, 54.2f);
            AddLoot(Place.Factory, 118.8f, 54.2f);
            AddLoot(Place.Factory, 111.6f, 54.2f);
            AddLoot(Place.Factory, 118.8f, 34f);
            AddLoot(Place.Factory, 89f, 21.8f);
            AddLoot(Place.Factory, 104f, 21.8f);
            blocks.Add(new Block(BlockKind.Crate, 124f, 30f, 2.5f, 2.5f, 1.8f));
            AddCar(79f, 30f, false);
        }

        private void AddGarage()
        {
            Paint(Look.BrickRed, Look.RoofTar, false);
            AddBuilding(98f, -22f, 18f, 14f, Door(Side.West, 0f, 4f), Door(Side.North, 6f, 2f), Window(Side.South, 0f, 4f));
            // One that nobody will finish.
            AddCar(99f, -25f, true);
            Put(BlockKind.Counter, 97f, -15.7f, 5f, 0.8f);
            AddLoot(Place.Garage, 90.2f, -15.8f);
            AddLoot(Place.Garage, 106f, -28.2f);
            AddLoot(Place.Garage, 106f, -20f);
            AddLoot(Place.Garage, 90.2f, -28.2f);
            AddCar(87f, -44f, false);
            AddCar(90.5f, -44f, false);
            AddCar(94f, -44.5f, false);
        }

        private void AddMotel()
        {
            const float roomWidth = 8f;
            Paint(Look.SidingGreen, Look.RoofTar, false);
            AddBuilding(42f, -98f, 40f, 9f, Door(Side.South, -16f, 2f), Door(Side.South, -8f, 2f), Door(Side.South, 0f, 2f),
                Door(Side.South, 8f, 2f), Door(Side.South, 16f, 2f), Window(Side.East, 0f, 2f), Window(Side.West, 0f, 2f));
            for (int i = 0; i < 5; i++)
            {
                float x = 26f + i * roomWidth;
                if (i > 0) AddWall(x - roomWidth / 2f, -98f, WallThickness, 8.7f);
                AddLoot(Place.Motel, x + 3f, -94.2f);
                Put(BlockKind.Bed, x - 2.2f, -95f, 1.5f, 2f);
                Put(BlockKind.Table, x + 2.8f, -101.3f, 1.4f, 0.9f);
            }

            AddCar(30f, -108f, false);
            AddCar(50f, -107.5f, false);
        }

        private void AddDiner()
        {
            Paint(Look.BrickTan, Look.RoofTar, false);
            AddBuilding(-26f, -96f, 18f, 11f, Door(Side.East, 0f, 2f), Window(Side.South, 2f, 5f), Window(Side.North, 0f, 4f));
            Put(BlockKind.Counter, -28f, -93.4f, 7f, 0.8f);
            foreach (float x in new[] { -32f, -27f, -22f }) Put(BlockKind.Table, x, -99.4f, 1.4f, 0.9f);
            AddLoot(Place.Diner, -34f, -91.4f);
            AddLoot(Place.Diner, -20f, -91.4f);
            AddLoot(Place.Diner, -34f, -96f);
            AddCar(-13f, -100f, false);
        }

        private void AddFuelStop()
        {
            Paint(Look.SidingWhite, Look.RoofTar, false);
            AddBuilding(18f, -118f, 12f, 9f, Door(Side.West, 0f, 2f), Window(Side.South, 0f, 4f));
            blocks.Add(new Block(BlockKind.Shelf, 18f, -116f, 5f, 1.2f, 1.7f));
            blocks.Add(new Block(BlockKind.Barrier, 8.4f, -122f, 0.8f, 2f, 1.4f));
            blocks.Add(new Block(BlockKind.Barrier, 8.4f, -114f, 0.8f, 2f, 1.4f));
            Put(BlockKind.Counter, 20.6f, -120.4f, 2.2f, 0.7f);
            AddLoot(Place.GasStation, 23f, -114.5f);
            AddLoot(Place.GasStation, 23f, -121.4f);
            AddLoot(Place.GasStation, 13.2f, -114.5f);
        }

        private void AddMilitaryBase()
        {
            const float west = -126f, east = -86f, north = -17f, south = -63f, gate = 7f;
            const float height = 2.6f;
            float length = (north - south - gate) / 2f;
            blocks.Add(new Block(BlockKind.Fence, (west + east) / 2f, north, east - west, 0.3f, height));
            blocks.Add(new Block(BlockKind.Fence, (west + east) / 2f, south, east - west, 0.3f, height));
            blocks.Add(new Block(BlockKind.Fence, west, (north + south) / 2f, 0.3f, north - south, height));
            blocks.Add(new Block(BlockKind.Fence, east, north - length / 2f, 0.3f, length, height));
            blocks.Add(new Block(BlockKind.Fence, east, south + length / 2f, 0.3f, length, height));

            Paint(Look.Concrete, Look.RoofTar, false);
            AddBuilding(-116f, -26f, 14f, 8f, Door(Side.South, 0f, 2f));
            AddBuilding(-116f, -54f, 14f, 8f, Door(Side.North, 0f, 2f));
            AddBuilding(-95f, -25f, 10f, 8f, Door(Side.South, 0f, 2f), Window(Side.East, 0f, 2f));
            AddBuilding(-95f, -55f, 10f, 8f, Door(Side.North, 0f, 2f));
            AddLoot(Place.Military, -122f, -22.8f);
            AddLoot(Place.Military, -110f, -22.8f);
            AddLoot(Place.Military, -122f, -57.2f);
            AddLoot(Place.Military, -110f, -57.2f);
            AddLoot(Place.Military, -99f, -21.8f);
            AddLoot(Place.Military, -91f, -21.8f);
            AddLoot(Place.Military, -99f, -58.2f);
            AddLoot(Place.Military, -91f, -58.2f);
            foreach (float x in new[] { -120.2f, -117.4f, -114.6f })
            {
                Put(BlockKind.Bed, x + 0.4f, -23.2f, 1f, 2f);
                Put(BlockKind.Bed, x + 0.4f, -56.8f, 1f, 2f);
            }

            Put(BlockKind.Desk, -95f, -23f, 1.6f, 0.8f);
            blocks.Add(new Block(BlockKind.Barrier, -83.4f, -36f, 0.8f, 2.4f, 1f));
            blocks.Add(new Block(BlockKind.Barrier, -83.4f, -44f, 0.8f, 2.4f, 1f));
            blocks.Add(new Block(BlockKind.Crate, -104f, -58f, 3f, 2f, 1.3f));
            blocks.Add(new Block(BlockKind.Crate, -122f, -40f, 2f, 3f, 1.3f));
            blocks.Add(new Block(BlockKind.Crate, -104f, -22f, 2.4f, 2.4f, 1.8f));
        }

        private void AddCabin()
        {
            Paint(Look.BarnRed, Look.ShinglesBrown, true);
            AddBuilding(-104f, 36f, 12f, 9f, Door(Side.South, 0f, 2f), Window(Side.East, 0f, 2f));
            AddLoot(Place.Camp, -109f, 39.8f);
            AddLoot(Place.Camp, -99f, 39.8f);
            AddLoot(Place.Camp, -109f, 32.4f);
            Put(BlockKind.Bed, -102.4f, 39.2f, 2f, 1.5f);
            Put(BlockKind.Table, -106f, 36f, 1.4f, 0.9f);
        }

        private void Put(BlockKind kind, float x, float z, float width, float depth, int floor = 0, bool isTurned = false) =>
            blocks.Add(new Block(kind, x, z, width, depth, FurnitureHeight, floor * StoreyHeight, isGable: isTurned));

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
                bool isIndoors = block.Kind >= BlockKind.Bed && (block.Kind < BlockKind.Container || block.Kind > BlockKind.Post) && block.Kind != BlockKind.Barrels && block.Kind != BlockKind.Pallet;
                if (block.Bottom > 1f || isIndoors) continue;
                for (int column = SquareOf(block.X - block.Width / 2f - reach); column <= SquareOf(block.X + block.Width / 2f + reach); column++)
                {
                    for (int row = SquareOf(block.Z - block.Depth / 2f - reach); row <= SquareOf(block.Z + block.Depth / 2f + reach); row++) ListAt(blocksAt, column, row).Add(block);
                }
            }

            for (int i = 0; i < 11000; i++)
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
                if (from < start) throw new System.InvalidOperationException($"The openings of {x}, {z} are not in order");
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

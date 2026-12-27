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
        Tree
    }

    public enum Place
    {
        Home,
        Market,
        Clinic,
        Warehouse,
        Checkpoint
    }

    /// <summary>A solid box standing on the ground.</summary>
    public readonly struct Block
    {
        public Block(BlockKind kind, float x, float z, float width, float depth, float height)
        {
            Kind = kind;
            X = x;
            Z = z;
            Width = width;
            Depth = depth;
            Height = height;
        }

        public BlockKind Kind { get; }
        public float X { get; }
        public float Z { get; }
        public float Width { get; }
        public float Depth { get; }
        public float Height { get; }
    }

    /// <summary>A place on the ground.</summary>
    public readonly struct Spot
    {
        public Spot(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float X { get; }
        public float Z { get; }
    }

    /// <summary>
    /// The town as plain data, in metres, with the player starting at 0, 0. It has no Unity types,
    /// so a test can check that every place can be reached.
    /// </summary>
    public sealed class TownLayout
    {
        /// <summary>Distance from the centre to each edge.</summary>
        public const float HalfSize = 50f;

        public const float LootWidth = 1.1f;
        public const float LootDepth = 0.8f;

        private const float WallThickness = 0.3f;
        private const float WallHeight = 2.6f;

        private readonly List<Block> blocks = new List<Block>();
        private readonly List<Block> roofs = new List<Block>();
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
        }

        private enum Side
        {
            North,
            South,
            East,
            West
        }

        public IReadOnlyList<Block> Blocks => blocks;

        /// <summary>One flat roof per building. Its kind has no meaning.</summary>
        public IReadOnlyList<Block> Roofs => roofs;

        public IReadOnlyList<(Place Place, Spot Spot)> Loot => loot;

        /// <summary>Where zombies appear during play.</summary>
        public IReadOnlyList<Spot> SpawnPoints { get; } = new[]
        {
            new Spot(0f, 46f), new Spot(0f, -46f), new Spot(-46f, 0f), new Spot(35f, 0f),
            new Spot(44f, 41f), new Spot(-45f, -42f), new Spot(44f, -42f), new Spot(-46f, 24f),
            new Spot(-26f, 24f), new Spot(20f, 10f), new Spot(-9f, -12f), new Spot(8f, -26f),
            new Spot(-26f, 3f), new Spot(7f, 28f), new Spot(-26f, 43f), new Spot(-6f, -34f)
        };

        /// <summary>Where a zombie already waits when the game starts.</summary>
        public IReadOnlyList<Spot> StartingZombies { get; } = new[]
        {
            new Spot(25.5f, 21f), new Spot(20.5f, 30f), new Spot(35.5f, 26f),
            new Spot(20f, -30f), new Spot(32f, -30f), new Spot(20f, -21f),
            new Spot(-36f, -30f), new Spot(-20f, -22f),
            new Spot(-39f, 35f), new Spot(-13f, 34f), new Spot(-39f, 13f)
        };

        private void AddEdges()
        {
            const float length = HalfSize * 2f + 2f;
            blocks.Add(new Block(BlockKind.Fence, 0f, HalfSize + 0.5f, length, 1f, 3f));
            blocks.Add(new Block(BlockKind.Fence, 0f, -HalfSize - 0.5f, length, 1f, 3f));
            blocks.Add(new Block(BlockKind.Fence, HalfSize + 0.5f, 0f, 1f, length, 3f));
            blocks.Add(new Block(BlockKind.Fence, -HalfSize - 0.5f, 0f, 1f, length, 3f));

            // Trees along the fence, uneven but the same every time. The road ends stay open.
            for (int i = -7; i <= 7; i++)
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
            AddBuilding(-36f, 34f, 12f, 10f, (Side.South, 2f, 2f));
            AddWall(-36f, 36f, WallThickness, 6f);
            AddLoot(Place.Home, -41f, 38f);
            AddLoot(Place.Home, -31.5f, 38f);

            AddBuilding(-16f, 34f, 12f, 10f, (Side.South, -2f, 2f), (Side.North, 3f, 2f));
            AddWall(-19f, 34f, 6f, WallThickness);
            AddLoot(Place.Home, -21f, 38f);
            AddLoot(Place.Home, -11f, 30.5f);

            AddBuilding(-36f, 14f, 12f, 10f, (Side.North, 2f, 2f), (Side.East, 0f, 2f));
            AddWall(-36f, 12f, WallThickness, 6f);
            AddLoot(Place.Home, -41f, 10f);
            AddLoot(Place.Home, -31.5f, 10f);

            AddBuilding(-15f, 13f, 10f, 8f, (Side.South, 0f, 2f));
            AddLoot(Place.Home, -19f, 16f);
        }

        private void AddMarket()
        {
            AddBuilding(26f, 28f, 28f, 20f, (Side.South, -6f, 4f), (Side.North, 8f, 2f));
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
            AddBuilding(26f, -26f, 26f, 18f, (Side.North, 0f, 3f), (Side.East, 4f, 2f));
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
            AddBuilding(-28f, -27f, 28f, 20f, (Side.North, 6f, 4f), (Side.East, -4f, 4f));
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

            AddBuilding(43f, 9f, 8f, 6f, (Side.South, 0f, 2f));
            AddLoot(Place.Checkpoint, 40f, 11f);
            AddLoot(Place.Checkpoint, 46f, 11f);

            AddBuilding(43f, -9f, 8f, 6f, (Side.North, 0f, 2f));
            AddLoot(Place.Checkpoint, 40f, -11f);
            AddLoot(Place.Checkpoint, 46f, -11f);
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

        private void AddBuilding(float x, float z, float width, float depth,
            params (Side Side, float Offset, float Width)[] doors)
        {
            AddWallWithDoors(Side.North, x, z + depth / 2f, width, true, doors);
            AddWallWithDoors(Side.South, x, z - depth / 2f, width, true, doors);
            AddWallWithDoors(Side.East, x + width / 2f, z, depth, false, doors);
            AddWallWithDoors(Side.West, x - width / 2f, z, depth, false, doors);
            roofs.Add(new Block(BlockKind.Wall, x, z, width + WallThickness, depth + WallThickness, WallHeight));
        }

        private void AddWallWithDoors(Side side, float x, float z, float length, bool alongX,
            (Side Side, float Offset, float Width)[] doors)
        {
            // At most one door per side.
            float start = -length / 2f;
            foreach ((Side doorSide, float offset, float width) in doors)
            {
                if (doorSide != side) continue;
                AddPart(start, offset - width / 2f);
                start = offset + width / 2f;
            }

            AddPart(start, length / 2f);

            void AddPart(float from, float to)
            {
                float middle = (from + to) / 2f;
                if (alongX) AddWall(x + middle, z, to - from, WallThickness);
                else AddWall(x, z + middle, WallThickness, to - from);
            }
        }

        private void AddWall(float x, float z, float width, float depth) =>
            blocks.Add(new Block(BlockKind.Wall, x, z, width, depth, WallHeight));

        private void AddCar(float x, float z, bool alongX) => blocks.Add(
            new Block(BlockKind.Car, x, z, alongX ? 4.4f : 1.9f, alongX ? 1.9f : 4.4f, 1.5f));

        private void AddTree(float x, float z) => blocks.Add(new Block(BlockKind.Tree, x, z, 0.5f, 0.5f, 3f));

        private void AddLoot(Place place, float x, float z) => loot.Add((place, new Spot(x, z)));
    }
}

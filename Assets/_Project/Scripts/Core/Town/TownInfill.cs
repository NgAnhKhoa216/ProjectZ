using System;
using System.Collections.Generic;
using System.Linq;
using Kind = ProjectZ.TownPlan.RoomKind;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// Fills what is left along the streets: rows of small shops where two main streets meet, and homes with a drive and a
    /// garden everywhere else. It only ever adds something where nothing else is, so the places above come first.
    /// </summary>
    public sealed partial class TownLayout
    {
        // ---- Narrow shops that stand wall to wall ----

        private static readonly BuildingPlan[] RowShops =
        {
            new BuildingPlan(Place.Market, Look.BrickRed, Look.RoofTar, "S2c N1", new[] { ('a', Kind.Shop), ('b', Kind.Storage) }, "bbbbb", "bbbbb", "aaaaa", "aaaaa", "aaaaa", "aaaaa") { IsAttached = true },
            new BuildingPlan(Place.Market, Look.SidingBlue, Look.RoofTar, "S3 N5", new[] { ('a', Kind.Clothing), ('b', Kind.Storage), ('c', Kind.Office) }, "bbbccc", "bbbccc", "aaaaaa", "aaaaaa", "aaaaaa", "aaaaaa") { Name = "Clothes", IsAttached = true },
            new BuildingPlan(Place.Diner, Look.BrickTan, Look.RoofTar, "S2 N1", new[] { ('a', Kind.Dining), ('b', Kind.Kitchen), ('c', Kind.Bath) }, "bbbcc", "bbbcc", "aaaaa", "aaaaa", "aaaaa", "aaaaa") { Name = "Bar", IsAttached = true },
            new BuildingPlan(Place.Market, Look.Concrete, Look.RoofTar, "S3 N2", new[] { ('a', Kind.Library), ('b', Kind.Office) }, "bbbbbb", "bbbbbb", "aaaaaa", "aaaaaa", "aaaaaa", "aaaaaa") { Name = "Books", IsAttached = true },
            new BuildingPlan(Place.Garage, Look.BrickRed, Look.RoofTar, "S2c N3c", new[] { ('a', Kind.Workshop), ('b', Kind.Storage) }, "bbbbb", "bbbbb", "aaaaa", "aaaaa", "aaaaa", "aaaaa") { Name = "Hardware", IsAttached = true },
            new BuildingPlan(Place.Clinic, Look.SidingWhite, Look.RoofTar, "S2 N1", new[] { ('a', Kind.Pharmacy), ('b', Kind.Ward) }, "bbbbb", "bbbbb", "aaaaa", "aaaaa", "aaaaa", "aaaaa") { Name = "Doctor", IsAttached = true },
            new BuildingPlan(Place.Market, Look.SidingGreen, Look.RoofTar, "S3 N5", new[] { ('a', Kind.Market), ('b', Kind.Storage), ('c', Kind.Office) }, "bbbbcc", "bbbbcc", "aaaaaa", "aaaaaa", "aaaaaa", "aaaaaa", "aaaaaa") { Name = "Groceries", IsAttached = true },
            new BuildingPlan(Place.Apartment, Look.BrickTan, Look.RoofTar, "S2 N1", new[] { ('a', Kind.OpenOffice), ('b', Kind.Office), ('c', Kind.Bath) }, "bbbcc", "bbbcc", "aaaaa", "aaaaa", "aaaaa", "aaaaa") { Name = "Office", IsAttached = true }
        };

        // ---- More homes ----

        private static readonly BuildingPlan Bungalow = new BuildingPlan(Place.Home, Look.SidingGreen, Look.ShinglesBrown, "S2",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Bath), ('c', Kind.Living), ('d', Kind.Kitchen) },
            "aaabbb",
            "aaabbb",
            "aaabbb",
            "ccccdd",
            "ccccdd",
            "ccccdd") { IsSloped = true };

        private static readonly BuildingPlan LongHome = new BuildingPlan(Place.Home, Look.BrickTan, Look.ShinglesDark, "S5c",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Bedroom), ('c', Kind.Living), ('d', Kind.Kitchen), ('e', Kind.Bath), ('f', Kind.Workshop) },
            "aaabbeefff",
            "aaabbeefff",
            "aaabb..fff",
            "ccccccdddd",
            "ccccccdddd",
            "ccccccdddd") { IsSloped = true };

        private static readonly BuildingPlan Trailer = new BuildingPlan(Place.Home, Look.SidingWhite, Look.MetalSheet, "S3",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Kitchen) },
            "aabbbb",
            "aabbbb");

        private static readonly Look[] TrailerWalls = { Look.SidingWhite, Look.SidingGreen, Look.SidingBlue, Look.CarRust };

        /// <summary>Metres from the middle of a crossing up to which shops stand.</summary>
        private const float Downtown = 62f;

        /// <summary>The roads that were added together with this. The loop in the south east is a trailer park.</summary>
        private static Road[] SideStreets => new[]
        {
            // Two blocks of homes between the lake and the old town. North of it lies the plane.
            new Road(-108.5f, 50f, 63f, true), new Road(-140f, 72.5f, 111f, false), new Road(-118f, 95f, 52f, true), new Road(-98f, 89f, 78f, false), new Road(-119f, 128f, 42f, true), new Road(102.5f, 128f, 205f, true),
            // And two below.
            new Road(-108.5f, -77f, 63f, true), new Road(-140f, -60f, 154f, false), new Road(-20f, -130f, 240f, true),
            // The trailer park.
            new Road(139f, -98f, 62f, true), new Road(108f, -81f, 34f, false), new Road(168f, -81f, 34f, false),
            // Behind the auto shop, and around the corner.
            new Road(95f, 250f, 190f, true), new Road(190f, 280f, 60f, false), new Road(-158f, 262f, 60f, true),
            // The quiet end of the south.
            new Road(-25f, -250f, 310f, true), new Road(-180f, -280f, 60f, false), new Road(88f, -339f, 58f, false), new Road(137.5f, -368f, 99f, true), new Road(187f, -339f, 58f, false)
        };

        private static Spot[] StreetSpawnPoints => new[]
        {
            new Spot(-120f, 50f), new Spot(-140f, 110f), new Spot(-98f, 72f), new Spot(-120f, 128f), new Spot(60f, 128f), new Spot(150f, 128f), new Spot(-140f, -60f), new Spot(-110f, -77f), new Spot(-90f, -130f),
            new Spot(70f, -130f), new Spot(139f, -98f), new Spot(60f, 250f), new Spot(160f, 250f), new Spot(-165f, 262f), new Spot(-110f, -250f), new Spot(40f, -250f), new Spot(140f, -368f), new Spot(88f, -350f)
        };

        /// <summary>Cars of people who never got away. None of them burns.</summary>
        private readonly HashSet<(float X, float Z)> onDrives = new HashSet<(float X, float Z)>();

        /// <summary>Fills both sides of every street.</summary>
        private void AddInfill()
        {
            // Trees that stood where a street goes now.
            Road[] added = SideStreets;
            blocks.RemoveAll(block => block.Kind == BlockKind.Tree && added.Any(road => road.Covers(block.X, block.Z, 1.2f)));
            foreach (Road road in Roads)
            {
                bool isPark = IsTrailerPark(road);
                foreach (float side in new[] { 1f, -1f })
                {
                    for (float at = -road.Length / 2f + 7f; at < road.Length / 2f - 6f;)
                    {
                        float used = road.IsCountry ? TryHome(road, side, at, 9f) : isPark ? TryTrailer(road, side, at) : IsDowntown(road, at) ? TryShop(road, side, at) : TryHome(road, side, at, 4.6f);
                        at += used > 0f ? used : 2f;
                    }
                }
            }
        }

        private static bool IsTrailerPark(Road road) => !road.IsCountry && road.X > 105f && road.X < 170f && road.Z < -75f && road.Z > -100f && road.Length < 70f;

        private static bool IsDowntown(Road road, float at)
        {
            if (road.Length < 150f) return false;
            float x = road.IsAlongX ? road.Along + at : road.Across, z = road.IsAlongX ? road.Across : road.Along + at;
            return Math.Abs(x) < Downtown + 16f && Math.Abs(z) < Downtown + 16f || Math.Abs(x) < Downtown && (Math.Abs(z - Industry) < Downtown || Math.Abs(z - SouthTown) < Downtown)
                || Math.Abs(x - East) < 30f && Math.Abs(z) < 120f;
        }

        /// <summary>Returns the metres that were used along the street, or 0.</summary>
        private float TryShop(Road road, float side, float at)
        {
            const float setback = 0.5f, gap = 0.3f, behind = 2.2f;
            int seed = SeedOf(road.X + at, road.Z + side * 7f + at);
            for (int i = 0; i < 3; i++)
            {
                BuildingPlan plan = RowShops[(seed + i * 3) % RowShops.Length];
                float width = plan.Rows[0].Length * BuildingPlan.Unit + WallThickness, depth = plan.Rows.Length * BuildingPlan.Unit + WallThickness;
                (float x, float z, float sizeX, float sizeZ) = Lot(road, side, at, width, setback, depth);
                (float yardX, float yardZ, float yardSizeX, float yardSizeZ) = Lot(road, side, at, width, setback, depth + behind);
                if (!Fits(yardX, yardZ, yardSizeX, yardSizeZ, 0.1f) || !Fits(x, z, sizeX, sizeZ, 0.1f)) continue;
                Fell(x, z, sizeX, sizeZ);
                AddPlan(plan, x, z, FrontOf(road, side), seed % 2 == 0);
                return width + gap;
            }

            return 0f;
        }

        private float TryTrailer(Road road, float side, float at)
        {
            const float along = 12.3f, deep = 4.3f, space = 3.6f;
            int seed = SeedOf(road.X + at, road.Z + side * 5f);
            (float x, float z, float sizeX, float sizeZ) = Lot(road, side, at, along, 2.4f, deep);
            if (!Fits(x, z, sizeX, sizeZ, 2f)) return 0f;
            Fell(x, z, sizeX, sizeZ);
            AddPlan(Trailer, x, z, FrontOf(road, side), seed % 2 == 0, TrailerWalls[seed % TrailerWalls.Length], Look.MetalSheet);
            return along + space;
        }

        /// <summary>A home with a drive next to it, and a garden behind it when there is room.</summary>
        private float TryHome(Road road, float side, float at, float space)
        {
            float used = TryHome(road, side, at, space, false);
            return used > 0f || road.IsCountry ? used : TryHome(road, side, at, space, true);
        }

        private float TryHome(Road road, float side, float at, float space, bool isSmall)
        {
            const float drive = 3f, garden = 7f;
            int seed = SeedOf(road.X + at, road.Z + side * 11f);
            float setback = isSmall ? 1.9f : 3f + 2.6f * Roll(seed + 5);
            Side front = FrontOf(road, side);
            bool isTall = !isSmall && seed % 4 == 0;
            BuildingPlan plan = isSmall ? seed / 3 % 2 == 0 ? Bungalow : Cottage : new[] { SmallHome, DeepHome, HallHome, Bungalow, StudyHome, LongHome, WideHome, TwinHome, Cottage }[seed / 3 % 9];
            float width = (isTall ? road.IsAlongX ? 15f : 12f : plan.Rows[0].Length * BuildingPlan.Unit) + WallThickness;
            float depth = (isTall ? road.IsAlongX ? 12f : 15f : plan.Rows.Length * BuildingPlan.Unit) + WallThickness;
            (float x, float z, float sizeX, float sizeZ) = Lot(road, side, at, width, setback, depth);
            if (!Fits(x, z, sizeX, sizeZ, 2.4f)) return 0f;
            // Before the home stands, because that takes the room next to it.
            BuildingPlan wing = isSmall || isTall || plan == DeepHome || Roll(seed + 17) > 0.55f ? null : new[] { HomeGarage, GuestRoom, HomeShed, HomeGarage }[seed / 11 % 4];
            float wingWidth = 0f, wingDepth = 0f, back = 0.8f + 1.6f * Roll(seed + 19);
            if (wing != null)
            {
                wingWidth = wing.Rows[0].Length * BuildingPlan.Unit + WallThickness;
                wingDepth = wing.Rows.Length * BuildingPlan.Unit + WallThickness;
                (float wholeX, float wholeZ, float wholeSizeX, float wholeSizeZ) = Lot(road, side, at, width + wingWidth, setback, depth);
                if (!Fits(wholeX, wholeZ, wholeSizeX, wholeSizeZ, 2.4f)) wing = null;
            }

            Fell(x, z, sizeX, sizeZ);
            Look wall = HomeWalls[seed / 5 % HomeWalls.Length], roof = HomeRoofs[seed / 7 % HomeRoofs.Length];
            if (isTall) AddHouse(Place.Home, x, z, 15f, 12f, front, 1, wall, roof, true);
            else
            {
                blindSide = wing == null ? (Side?)null : road.IsAlongX ? Side.East : Side.North;
                AddPlan(plan, x, z, front, seed % 2 == 0, wall, roof);
                blindSide = null;
            }

            if (wing != null)
            {
                (float wingX, float wingZ, float wingSizeX, float wingSizeZ) = Lot(road, side, at + width, wingWidth, setback + back, wingDepth);
                Fell(wingX, wingZ, wingSizeX, wingSizeZ);
                AddPlan(wing, wingX, wingZ, front, false, wall, roof);
                if (wing == HomeGarage)
                {
                    (float wayX, float wayZ, float waySizeX, float waySizeZ) = Lot(road, side, at + width + (wingWidth - 4f) / 2f, 4f, 0f, setback + back - 0.1f);
                    Pave(wayX, wayZ, waySizeX, waySizeZ, seed % 3 == 0 ? Look.Concrete : Look.AsphaltWorn);
                }

                width += wingWidth;
            }

            (float driveX, float driveZ, float driveSizeX, float driveSizeZ) = Lot(road, side, at + width + 0.7f, drive, 0f, setback + depth * 0.6f);
            if (Fits(driveX, driveZ, driveSizeX, driveSizeZ, 0.2f))
            {
                Fell(driveX, driveZ, driveSizeX, driveSizeZ);
                Pave(driveX, driveZ, driveSizeX, driveSizeZ, seed % 3 == 0 ? Look.Concrete : Look.AsphaltWorn);
                if (Roll(seed + 9) < 0.3f)
                {
                    AddCar(driveX, driveZ, !road.IsAlongX);
                    onDrives.Add((driveX, driveZ));
                }
            }

            (float gardenX, float gardenZ, float gardenSizeX, float gardenSizeZ) = Lot(road, side, at, width, setback + depth + 0.2f, garden);
            if (!road.IsCountry && Roll(seed + 13) < 0.7f && Fits(gardenX, gardenZ, gardenSizeX, gardenSizeZ, 0.4f)) AddGarden(road, side, at, width, setback + depth, garden, seed);
            return width + space;
        }

        /// <summary>Trees of the old town give way to a building.</summary>
        private void Fell(float x, float z, float width, float depth)
        {
            const float room = 2.2f;
            blocks.RemoveAll(one => one.Kind == BlockKind.Tree && Math.Abs(one.X - x) < width / 2f + room && Math.Abs(one.Z - z) < depth / 2f + room);
        }

        /// <summary>A low fence on three sides with a gap in the back, and something to sit on.</summary>
        private void AddGarden(Road road, float side, float at, float width, float from, float deep, int seed)
        {
            const float thick = 0.2f, height = 1.1f, gap = 3f;
            float part = (width - gap) / 2f;
            (float middleX, float middleZ, float wide, float long_) = Lot(road, side, at, width, from, deep);
            Fell(middleX, middleZ, wide, long_);
            Fence(at, from + deep, part, thick);
            Fence(at + width - part, from + deep, part, thick);
            Fence(at, from + 1.4f, thick, deep - 1.4f);
            Fence(at + width - thick, from + 1.4f, thick, deep - 1.4f);
            (float x, float z, float _, float _) = Lot(road, side, at + 1.4f, 3f, from + 2f, 3f);
            Thing(Roll(seed + 21) < 0.5f ? BlockKind.PicnicTable : BlockKind.Bench, x, z, Roll(seed + 21) < 0.5f ? 1.8f : 1.7f, Roll(seed + 21) < 0.5f ? 1.7f : 0.45f, Roll(seed + 21) < 0.5f ? 0.78f : 0.48f, road.IsAlongX ? 0 : 1);

            void Fence(float along, float away, float size, float length)
            {
                (float fenceX, float fenceZ, float sizeX, float sizeZ) = Lot(road, side, along, size, away, length);
                blocks.Add(new Block(BlockKind.Fence, fenceX, fenceZ, sizeX, sizeZ, height));
            }
        }

        /// <summary>A rectangle next to a street, by its middle and its size.</summary>
        /// <param name="road">The street.</param>
        /// <param name="side">1 for the north or east of it, otherwise -1.</param>
        /// <param name="at">Where it begins along the street, from the middle of that.</param>
        /// <param name="width">Along the street.</param>
        /// <param name="away">Metres from the sidewalk.</param>
        /// <param name="depth">Away from the street.</param>
        private static (float X, float Z, float SizeX, float SizeZ) Lot(Road road, float side, float at, float width, float away, float depth)
        {
            float along = road.Along + at + width / 2f, across = road.Across + side * (Road.Half + Road.SidewalkWidth + away + depth / 2f);
            return road.IsAlongX ? (along, across, width, depth) : (across, along, depth, width);
        }

        private static Side FrontOf(Road road, float side) => road.IsAlongX ? side > 0f ? Side.South : Side.North : side > 0f ? Side.West : Side.East;

        /// <summary>Whether nothing that was planned is there.</summary>
        private bool Fits(float x, float z, float width, float depth, float margin)
        {
            float halfX = width / 2f + margin, halfZ = depth / 2f + margin;
            foreach (float cornerX in new[] { -1f, 0f, 1f })
            {
                foreach (float cornerZ in new[] { -1f, 0f, 1f })
                {
                    char land = TownLand.At(x + cornerX * halfX, z + cornerZ * halfZ);
                    if (land != 't' && land != 'm') return false;
                }
            }

            foreach (Road road in Roads)
            {
                float across = Road.Half + Road.SidewalkWidth, along = road.Length / 2f + Road.SidewalkWidth;
                if (Near(road.IsAlongX ? road.Along : road.Across, road.IsAlongX ? road.Across : road.Along, road.IsAlongX ? along : across, road.IsAlongX ? across : along, -margin - 0.01f)) return false;
            }

            // Plain loops, because this is asked thousands of times before a game begins.
            foreach (Block one in roofs) if (Meets(one)) return false;
            foreach (Block one in walkableRoofs) if (Meets(one)) return false;
            foreach (Block one in paved) if (Meets(one)) return false;
            // The way out of a door stays free.
            foreach (Doorway one in doors) if (Near(one.X, one.Z, 0f, 0f, 2.5f)) return false;
            foreach (Flight one in flights) if (Near(one.X, one.Z, 0f, 0f, Flight.Length + 1.5f)) return false;
            foreach (Climb one in ladders) if (Near(one.X, one.Z, 0f, 0f, 2f)) return false;
            foreach (Arrival arrival in Arrivals) foreach (Spot one in arrival.Spots) if (Near(one.X, one.Z, 0f, 0f, 6f)) return false;
            foreach (Spot one in BearTraps) if (Near(one.X, one.Z, 0f, 0f, 3f)) return false;
            foreach (ParkedCar one in Cars) if (Near(one.X, one.Z, 0f, 0f, 3.5f)) return false;
            foreach (Spot one in SpawnPoints) if (Near(one.X, one.Z, 0f, 0f, 2f)) return false;
            foreach ((Species _, Spot one, int _) in AnimalHomes) if (Near(one.X, one.Z, 0f, 0f, 4f)) return false;
            if (Near(Landing.X, Landing.Z, 0f, 0f, 11f)) return false;
            // Last, because there are so many. Walls are below a roof, which was asked already.
            for (int i = 0; i < blocks.Count; i++) if (blocks[i].Kind != BlockKind.Wall && blocks[i].Kind != BlockKind.Tree && blocks[i].Bottom < 1f && Meets(blocks[i])) return false;
            return true;

            bool Meets(in Block one) => Near(one.X, one.Z, one.Width / 2f, one.Depth / 2f, 0f);

            bool Near(float otherX, float otherZ, float otherHalfX, float otherHalfZ, float more) =>
                Math.Abs(otherX - x) < halfX + otherHalfX + more && Math.Abs(otherZ - z) < halfZ + otherHalfZ + more;
        }
    }
}

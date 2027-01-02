using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>What makes one building look different from the next one: colours, roofs, trims, porches, wings and more plans.</summary>
    public sealed partial class TownLayout
    {
        private static readonly Look[] HomeWalls =
        {
            Look.SidingWhite, Look.Cream, Look.SidingBlue, Look.BrickRed, Look.SidingYellow, Look.SidingGreen, Look.BrickTan, Look.SidingRose, Look.Logs, Look.SidingGrey, Look.BrickPainted,
            Look.Terracotta, Look.SidingNavy, Look.BrickDark, Look.BarnRed
        };

        private static readonly Look[] HomeRoofs = { Look.ShinglesBrown, Look.ShinglesDark, Look.ShinglesRed, Look.ShinglesGreen, Look.ShinglesBlue, Look.Tiles };
        private static readonly Look[] AwningLooks = { Look.Hydrant, Look.CarBlue, Look.ShinglesGreen, Look.SidingYellow, Look.Terracotta };

        private static readonly BuildingPlan Cottage = new BuildingPlan(Place.Home, Look.Cream, Look.Tiles, "S3",
            new[] { ('a', RoomKind.Bedroom), ('b', RoomKind.Bath), ('c', RoomKind.Living) },
            "aaabb",
            "aaabb",
            "ccccc",
            "ccccc",
            "ccccc") { IsSloped = true };

        private static readonly BuildingPlan DeepHome = new BuildingPlan(Place.Home, Look.SidingRose, Look.ShinglesBlue, "S4 E7c",
            new[] { ('a', RoomKind.Bedroom), ('b', RoomKind.Bedroom), ('c', RoomKind.Bath), ('d', RoomKind.Kitchen), ('e', RoomKind.Living) },
            "aaabbb",
            "aaabbb",
            "aaabbb",
            "cc..dd",
            "cc..dd",
            "cc..dd",
            "eeeeee",
            "eeeeee",
            "eeeeee") { IsSloped = true };

        private static readonly BuildingPlan StudyHome = new BuildingPlan(Place.Home, Look.BrickDark, Look.ShinglesDark, "S4c",
            new[] { ('a', RoomKind.Library), ('b', RoomKind.Kitchen), ('c', RoomKind.Bedroom), ('d', RoomKind.Living), ('e', RoomKind.Bath), ('f', RoomKind.Office) },
            "aaabbbccc",
            "aaabbbccc",
            "aaabbbccc",
            "fff...eee",
            "fff...eee",
            "ddddddddd",
            "ddddddddd",
            "ddddddddd") { IsSloped = true };

        private static readonly BuildingPlan WideHome = new BuildingPlan(Place.Home, Look.SidingYellow, Look.ShinglesGreen, "S2c S7",
            new[] { ('a', RoomKind.Kitchen), ('b', RoomKind.Bath), ('c', RoomKind.Bedroom), ('d', RoomKind.Living), ('e', RoomKind.Bedroom) },
            "aaabbccc",
            "aaabbccc",
            "dddddeee",
            "dddddeee",
            "dddddeee") { IsSloped = true };

        private static readonly BuildingPlan TwinHome = new BuildingPlan(Place.Home, Look.BrickPainted, Look.ShinglesRed, "S2 S7",
            new[] { ('a', RoomKind.Bedroom), ('b', RoomKind.Bath), ('c', RoomKind.Kitchen), ('d', RoomKind.Living), ('e', RoomKind.Bedroom), ('f', RoomKind.Living) },
            "aabbcceee",
            "aabbcceee",
            "aabbcceee",
            "dddddffff",
            "dddddffff",
            "dddddffff") { IsSloped = true };

        // ---- Parts next to a home, a little further back ----

        private static readonly BuildingPlan HomeGarage = new BuildingPlan(Place.Garage, Look.SidingWhite, Look.ShinglesDark, "S1cg", new[] { ('a', RoomKind.Workshop) }, "aaa", "aaa", "aaa") { IsSloped = true, IsAttached = true };
        private static readonly BuildingPlan HomeShed = new BuildingPlan(Place.Home, Look.SidingWhite, Look.ShinglesDark, "S1", new[] { ('a', RoomKind.Storage) }, "aa", "aa", "aa") { IsSloped = true, IsAttached = true };
        private static readonly BuildingPlan GuestRoom = new BuildingPlan(Place.Home, Look.SidingWhite, Look.ShinglesDark, "S1c", new[] { ('a', RoomKind.Bedroom) }, "aaa", "aaa", "aaa") { IsSloped = true, IsAttached = true };

        private readonly List<Block> porches = new List<Block>();

        /// <summary>Of the buildings that are added next.</summary>
        private WallStyle wallStyle;
        private RoofStyle roofStyle;

        /// <summary>Where something stands against the next building, so that it has no windows there.</summary>
        private Side? blindSide;

        /// <summary>Small roofs over doors. The look of the walls is that of the floor below it, or none for an awning.</summary>
        public IReadOnlyList<Block> Porches => porches;

        private static int NumberOf(Side front) => front == Side.South ? 0 : front == Side.West ? 1 : front == Side.North ? 2 : 3;

        /// <summary>Chooses what the next building has on its walls and its roof. The same place always gets the same.</summary>
        private void Dress(Place place, Look wall, float x, float z, float width, float depth, Side front, bool sloped)
        {
            int seed = SeedOf(x * 1.7f, z * 2.3f) + 11;
            int face = NumberOf(front);
            bool isHome = place == Place.Home, isRural = place == Place.Farm || place == Place.Camp;
            WallTrim trim = wall == Look.Cream && Roll(seed) < 0.65f ? WallTrim.Timber
                : wall == Look.Logs || wall == Look.Terracotta || wall == Look.Cream || wall == Look.BrickPainted ? WallTrim.Stone
                : wall == Look.SidingWhite || wall == Look.SidingBlue || wall == Look.SidingYellow || wall == Look.SidingGreen || wall == Look.SidingRose || wall == Look.SidingGrey || wall == Look.SidingNavy
                    || wall == Look.BarnRed ? Roll(seed + 1) < 0.7f ? WallTrim.Boards : WallTrim.Stone : Roll(seed + 6) < 0.5f ? WallTrim.Stone : WallTrim.None;
            bool isPlain = place == Place.Military || place == Place.Warehouse || place == Place.Factory;
            int shutters = isHome && Roll(seed + 2) < 0.62f ? 1 + seed % 7 : 0;
            if (shutters == 1 && wall == Look.SidingWhite || shutters == 7 && wall == Look.SidingYellow || shutters == 6 && wall == Look.Logs) shutters = 4;
            wallStyle = new WallStyle(isPlain ? WallTrim.None : trim, shutters, isHome && Roll(seed + 3) < 0.35f);

            float ratio = Math.Max(width, depth) / Math.Min(width, depth);
            bool canTurn = ratio < 1.45f && Roll(seed + 4) < 0.45f;
            RoofShape shape = RoofShape.Gable;
            if (isRural) shape = Roll(seed + 5) < 0.6f ? RoofShape.Barn : RoofShape.Gable;
            else if (isHome) shape = new[] { RoofShape.Gable, RoofShape.Hip, RoofShape.Cross, RoofShape.Saltbox, RoofShape.Cross, RoofShape.Hip, RoofShape.Barn, RoofShape.Gable, RoofShape.Lean }[(seed / 3) % 9];
            // The second gable looks to the street, so the ridge has to go along it.
            if (shape == RoofShape.Cross) canTurn = width >= depth != (face % 2 == 0);
            bool isShop = place == Place.Market || place == Place.Diner || place == Place.Clinic || place == Place.Garage || place == Place.Apartment;
            roofStyle = new RoofStyle(shape, face, canTurn && ratio < 1.6f, !sloped && isShop && width * depth < 260f);
        }

        /// <summary>Over the front doors, wherever nothing else stands. Call when everything else is there.</summary>
        private void AddPorches()
        {
            const float gap = 0.06f, porchHeight = 2.5f, awningHeight = 2.45f;
            foreach (Doorway door in doors.ToArray())
            {
                if (door.Style != OpeningStyle.Home && door.Style != OpeningStyle.Shop) continue;
                Block building = default;
                foreach (Block roof in roofs.Concat(walkableRoofs)) if (Math.Abs(roof.X - door.X) < roof.Width / 2f + 0.1f && Math.Abs(roof.Z - door.Z) < roof.Depth / 2f + 0.1f) building = roof;
                if (building.Width == 0f) continue;
                int face = RoofStyle.Of(building.Turn).Front;
                float outward = door.IsAlongX ? Math.Sign(door.Z - building.Z) : Math.Sign(door.X - building.X);
                bool isFront = door.IsAlongX ? face == (outward < 0f ? 0 : 2) : face == (outward < 0f ? 1 : 3);
                if (!isFront) continue;
                int seed = SeedOf(door.X, door.Z);
                float wall = WallThickness / 2f + gap;
                if (building.IsGable)
                {
                    if (door.Style != OpeningStyle.Home || Roll(seed) > 0.72f) continue;
                    float along = door.IsAlongX ? building.Width : building.Depth, offset = door.IsAlongX ? building.X - door.X : building.Z - door.Z;
                    bool isWide = Roll(seed + 1) < 0.35f;
                    foreach ((float length, float shift, float deep) in isWide ? new[] { (along - 0.3f, offset, 1.7f), (3.4f, 0f, 1.5f) } : new[] { (3.4f, 0f, 1.5f), (2.8f, 0f, 1.1f) })
                    {
                        // Not beyond the corner of the building.
                        float room = along / 2f - Math.Abs(shift == 0f ? offset : 0f);
                        if (length / 2f > room) continue;
                        if (TryPorch(door, outward, shift, length, deep, wall, porchHeight, building.Look, Roll(seed + 2) < 0.5f ? Look.Planks : Look.Stone)) break;
                    }
                }
                else if (Roll(seed) < 0.8f) TryPorch(door, outward, 0f, 3f, 1.15f, wall, awningHeight, AwningLooks[seed % AwningLooks.Length], Look.None);
            }

            bool TryPorch(Doorway door, float outward, float shift, float length, float deep, float wall, float height, Look cover, Look floor)
            {
                float away = outward * (wall + deep / 2f);
                float x = door.X + (door.IsAlongX ? shift : away), z = door.Z + (door.IsAlongX ? away : shift), width = door.IsAlongX ? length : deep, depth = door.IsAlongX ? deep : length;
                bool Meets(in Block one) => Math.Abs(one.X - x) < (one.Width + width) / 2f - 0.01f && Math.Abs(one.Z - z) < (one.Depth + depth) / 2f - 0.01f;
                foreach (Block one in blocks) if (one.Bottom < height + 0.5f && Meets(one)) return false;
                foreach (Block one in roofs) if (Meets(one)) return false;
                foreach (Block one in porches) if (Meets(one)) return false;
                foreach (Flight one in flights) if (Math.Abs(one.X - x) < Flight.Length && Math.Abs(one.Z - z) < Flight.Length) return false;
                foreach (Climb one in ladders) if (Math.Abs(one.X - x) < 2.5f && Math.Abs(one.Z - z) < 2.5f) return false;
                if (floor != Look.None) foreach (Road road in Roads) if (road.Covers(x, z, Road.SidewalkWidth + 0.8f)) return false;
                int front = door.IsAlongX ? outward < 0f ? 0 : 2 : outward < 0f ? 1 : 3;
                porches.Add(new Block(BlockKind.Wall, x, z, width, depth, height, 0f, cover, floor, false, new RoofStyle(RoofShape.Lean, front).Packed));
                return true;
            }
        }
    }
}

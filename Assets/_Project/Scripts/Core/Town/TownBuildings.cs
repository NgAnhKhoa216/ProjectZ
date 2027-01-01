using System;
using System.Collections.Generic;
using ProjectZ.Core;
using Kind = ProjectZ.TownPlan.RoomKind;

namespace ProjectZ.TownPlan
{
    /// <summary>The floor plans, and the two districts that only have large buildings.</summary>
    public sealed partial class TownLayout
    {
        // ---- Homes ----

        private static readonly BuildingPlan SmallHome = new BuildingPlan(Place.Home, Look.SidingWhite, Look.ShinglesBrown, "S2c",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Bath), ('c', Kind.Bedroom), ('d', Kind.Living), ('e', Kind.Kitchen) },
            "aaabbcc",
            "aaabbcc",
            "aaabbcc",
            "ddddeee",
            "ddddeee",
            "ddddeee") { IsSloped = true };

        private static readonly BuildingPlan HallHome = new BuildingPlan(Place.Home, Look.SidingBlue, Look.ShinglesDark, "S4",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Bedroom), ('c', Kind.Living), ('d', Kind.Kitchen), ('e', Kind.Bath) },
            "aaaeebbb",
            "aaaeebbb",
            "aaa..bbb",
            "ccc..ddd",
            "ccc..ddd",
            "ccc..ddd") { IsSloped = true };

        // ---- Small ones, which stand in several places ----

        private static readonly BuildingPlan Shop = new BuildingPlan(Place.Market, Look.BrickRed, Look.RoofTar, "S4c N2",
            new[] { ('a', Kind.Market), ('b', Kind.Storage), ('c', Kind.Office) },
            "bbbbbbccc",
            "bbbbbbccc",
            "aaaaaaaaa",
            "aaaaaaaaa",
            "aaaaaaaaa",
            "aaaaaaaaa",
            "aaaaaaaaa",
            "aaaaaaaaa") { HasLadder = true };

        private static readonly BuildingPlan DrugStore = new BuildingPlan(Place.Clinic, Look.SidingWhite, Look.RoofTar, "S3",
            new[] { ('a', Kind.Pharmacy), ('b', Kind.Storage), ('c', Kind.Ward) },
            "bbbbcccc",
            "bbbbcccc",
            "aaaaaaaa",
            "aaaaaaaa",
            "aaaaaaaa",
            "aaaaaaaa",
            "aaaaaaaa") { Name = "Pharmacy", Sign = 12 };

        private static readonly BuildingPlan PolicePost = new BuildingPlan(Place.Police, Look.BrickTan, Look.RoofTar, "S2",
            new[] { ('a', Kind.Lockers), ('b', Kind.Office), ('c', Kind.Cell), ('d', Kind.Cell), ('e', Kind.Reception), ('f', Kind.Bath) },
            "aaabbbcc",
            "aaabbbcc",
            "aaabbbcc",
            "......dd",
            "......dd",
            "eeeeeeff",
            "eeeeeeff") { HasLadder = true };

        private static readonly BuildingPlan Station = new BuildingPlan(Place.GasStation, Look.SidingWhite, Look.RoofTar, "S2c",
            new[] { ('a', Kind.Shop), ('b', Kind.Storage), ('c', Kind.Bath) },
            "bbbcc",
            "bbbcc",
            "aaaaa",
            "aaaaa",
            "aaaaa",
            "aaaaa") { HasLadder = true };

        private static readonly BuildingPlan Diner = new BuildingPlan(Place.Diner, Look.BrickTan, Look.RoofTar, "S3",
            new[] { ('a', Kind.Dining), ('b', Kind.Kitchen), ('c', Kind.Bath) },
            "bbbbbbbcc",
            "bbbbbbbcc",
            "aaaaaaaaa",
            "aaaaaaaaa",
            "aaaaaaaaa",
            "aaaaaaaaa");

        private static readonly BuildingPlan SmallGarage = new BuildingPlan(Place.Garage, Look.MetalSheet, Look.MetalSheet, "S2g S5g",
            new[] { ('a', Kind.CarBay), ('b', Kind.Workshop), ('c', Kind.Office) },
            "bbbbccc",
            "bbbbccc",
            "aaaaaaa",
            "aaaaaaa",
            "aaaaaaa",
            "aaaaaaa",
            "aaaaaaa",
            "aaaaaaa",
            "aaaaaaa");

        private static readonly BuildingPlan Depot = new BuildingPlan(Place.Warehouse, Look.MetalSheet, Look.MetalSheet, "S3g S7g E5",
            new[] { ('a', Kind.Racks), ('b', Kind.Office), ('c', Kind.Storage) },
            "aaaaaaaaaabbbb",
            "aaaaaaaaaabbbb",
            "aaaaaaaaaabbbb",
            "aaaaaaaaaacccc",
            "aaaaaaaaaacccc",
            "aaaaaaaaaacccc",
            "aaaaaaaaaacccc",
            "aaaaaaaaaacccc",
            "aaaaaaaaaacccc",
            "aaaaaaaaaacccc") { IsSloped = true };

        private static readonly BuildingPlan Works = new BuildingPlan(Place.Factory, Look.BrickRed, Look.MetalSheet, "S7 N4g W8",
            new[] { ('a', Kind.Machines), ('b', Kind.Canteen), ('c', Kind.Lockers), ('d', Kind.Office), ('e', Kind.Bath) },
            "aaaaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaaaa",
            "................",
            "................",
            "bbbbbb..ccccdddd",
            "bbbbbb..ccccdddd",
            "bbbbbb..ccccdddd",
            "bbbbbb..eeeedddd",
            "bbbbbb..eeeedddd") { HasLadder = true };

        private static readonly BuildingPlan SmallSchool = new BuildingPlan(Place.School, Look.BrickRed, Look.RoofTar, "S5 E4",
            new[] { ('a', Kind.Classroom), ('b', Kind.Classroom), ('c', Kind.Classroom), ('d', Kind.Office), ('e', Kind.Library), ('f', Kind.Bath) },
            "aaaabbbbbcccc",
            "aaaabbbbbcccc",
            "aaaabbbbbcccc",
            ".............",
            ".............",
            "dddd..eeeeeff",
            "dddd..eeeeeff") { HasLadder = true };

        private static readonly BuildingPlan Motel = new BuildingPlan(Place.Motel, Look.SidingGreen, Look.RoofTar, "S1 S5 S9 S13 S17",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Bedroom), ('e', Kind.Bath), ('f', Kind.Bath) },
            "eeeeffffeeeeffffeeee",
            "eeeeffffeeeeffffeeee",
            "aaaabbbbaaaabbbbaaaa",
            "aaaabbbbaaaabbbbaaaa",
            "aaaabbbbaaaabbbbaaaa");

        private static readonly BuildingPlan Inn = new BuildingPlan(Place.Motel, Look.SidingGreen, Look.RoofTar, "S1 S5 S9",
            new[] { ('a', Kind.Bedroom), ('b', Kind.Bedroom), ('e', Kind.Bath), ('f', Kind.Bath) },
            "eeeeffffeeee",
            "eeeeffffeeee",
            "aaaabbbbaaaa",
            "aaaabbbbaaaa",
            "aaaabbbbaaaa");

        // ---- In the old town ----

        private static readonly BuildingPlan Supermarket = new BuildingPlan(Place.Market, Look.BrickRed, Look.RoofTar, "S4g N12",
            new[] { ('a', Kind.Market), ('b', Kind.Office), ('c', Kind.Storage) },
            "bbbbcccccccccc",
            "bbbbcccccccccc",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa",
            "aaaaaaaaaaaaaa") { Name = "Supermarket" };

        private static readonly BuildingPlan TownClinic = new BuildingPlan(Place.Clinic, Look.SidingWhite, Look.RoofTar, "S5c W4",
            new[] { ('a', Kind.Ward), ('b', Kind.Ward), ('c', Kind.Storage), ('d', Kind.Pharmacy), ('e', Kind.Office), ('f', Kind.Reception) },
            "aaaabbbbbcccc",
            "aaaabbbbbcccc",
            "aaaabbbbbcccc",
            ".............",
            ".............",
            "dddd...eeefff",
            "dddd...eeefff",
            "dddd...eeefff",
            "dddd...eeefff") { HasLadder = true };

        private static readonly BuildingPlan TownHospital = new BuildingPlan(Place.Hospital, Look.SidingWhite, Look.RoofTar, "S6 W5 E5",
            new[] { ('a', Kind.Ward), ('b', Kind.Ward), ('c', Kind.Pharmacy), ('d', Kind.Ward), ('e', Kind.Reception), ('f', Kind.Ward), ('g', Kind.Office), ('h', Kind.Bath) },
            "aaaabbbbbccccdddd",
            "aaaabbbbbccccdddd",
            "aaaabbbbbccccdddd",
            "aaaabbbbbccccdddd",
            ".................",
            ".................",
            "eeee....ffffggghh",
            "eeee....ffffggghh",
            "eeee....ffffggghh",
            "eeee....ffffggghh",
            "eeee....ffffggghh") { HasLadder = true };

        private static readonly BuildingPlan OldBarracks = new BuildingPlan(Place.Military, Look.Concrete, Look.RoofTar, "S3",
            new[] { ('a', Kind.Barracks), ('b', Kind.Bath) },
            "aaaaabb",
            "aaaaabb",
            "aaaaabb",
            "aaaaabb");

        private static readonly BuildingPlan OldArmory = new BuildingPlan(Place.Military, Look.Concrete, Look.RoofTar, "S1c",
            new[] { ('a', Kind.Armory), ('b', Kind.Storage) },
            "aaabb",
            "aaabb",
            "aaabb",
            "aaabb");

        private static readonly BuildingPlan OldCommand = new BuildingPlan(Place.Military, Look.Concrete, Look.RoofTar, "S1c",
            new[] { ('a', Kind.Control), ('b', Kind.Office) },
            "aaabb",
            "aaabb",
            "aaabb",
            "aaabb");

        // ---- The north: industry and the army ----

        private static readonly BuildingPlan PowerPlant = new BuildingPlan(Place.Factory, Look.Concrete, Look.RoofTar, "S13 W9 N7g",
            new[] { ('a', Kind.Turbines), ('b', Kind.Control), ('c', Kind.Office), ('d', Kind.Storage), ('e', Kind.Bath), ('f', Kind.Lockers), ('g', Kind.Canteen), ('h', Kind.Workshop) },
            "aaaaaaaaaaaaaabbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbb",
            "aaaaaaaaaaaaaaccccdddd",
            "aaaaaaaaaaaaaaccccdddd",
            "aaaaaaaaaaaaaaccccdddd",
            "aaaaaaaaaaaaaaccccdddd",
            "......................",
            "......................",
            "eeeeffffgggg..hhhhhhhh",
            "eeeeffffgggg..hhhhhhhh",
            "eeeeffffgggg..hhhhhhhh",
            "eeeeffffgggg..hhhhhhhh") { Name = "Power plant", Sign = 15, HasLadder = true };

        private static readonly BuildingPlan BigFactory = new BuildingPlan(Place.Factory, Look.BrickRed, Look.RoofTar, "S18 E14g N7g N21g W10",
            new[] { ('a', Kind.Machines), ('b', Kind.Machines), ('c', Kind.Office), ('d', Kind.OpenOffice), ('e', Kind.Bath), ('f', Kind.Racks), ('g', Kind.Canteen), ('h', Kind.Lockers) },
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "aaaaaaaaaaaaaabbbbbbbbbbbbbb",
            "............................",
            "............................",
            "ccccccddddddeeee....ffffffff",
            "ccccccddddddeeee....ffffffff",
            "ccccccddddddeeee....ffffffff",
            "ccccccddddddeeee....ffffffff",
            "gggggggggghhhhhh....ffffffff",
            "gggggggggghhhhhh....ffffffff",
            "gggggggggghhhhhh....ffffffff",
            "gggggggggghhhhhh....ffffffff",
            "gggggggggghhhhhh....ffffffff") { Name = "Factory", HasLadder = true };

        private static readonly BuildingPlan BigDepot = new BuildingPlan(Place.Warehouse, Look.MetalSheet, Look.RoofTar, "S4g S10g E2 W6g",
            new[] { ('a', Kind.Racks), ('b', Kind.Office), ('c', Kind.Lockers), ('d', Kind.Storage) },
            "aaaaaaaaaaaaaabbbb",
            "aaaaaaaaaaaaaabbbb",
            "aaaaaaaaaaaaaabbbb",
            "aaaaaaaaaaaaaabbbb",
            "aaaaaaaaaaaaaacccc",
            "aaaaaaaaaaaaaacccc",
            "aaaaaaaaaaaaaacccc",
            "aaaaaaaaaaaaaadddd",
            "aaaaaaaaaaaaaadddd",
            "aaaaaaaaaaaaaadddd",
            "aaaaaaaaaaaaaadddd",
            "aaaaaaaaaaaaaadddd",
            "aaaaaaaaaaaaaadddd") { Name = "Warehouse", HasLadder = true };

        private static readonly BuildingPlan AutoShop = new BuildingPlan(Place.Garage, Look.SidingBlue, Look.RoofTar, "S2g S6g S10",
            new[] { ('a', Kind.CarBay), ('b', Kind.Workshop), ('c', Kind.Reception) },
            "aaaaaaaabbbb",
            "aaaaaaaabbbb",
            "aaaaaaaabbbb",
            "aaaaaaaacccc",
            "aaaaaaaacccc",
            "aaaaaaaacccc",
            "aaaaaaaacccc",
            "aaaaaaaacccc") { Name = "Auto shop", Sign = 16, HasLadder = true };

        private static readonly BuildingPlan CarWash = new BuildingPlan(Place.Garage, Look.SidingBlue, Look.RoofTar, "S1cg N1cg",
            new[] { ('a', Kind.CarWash) }, "aaa", "aaa", "aaa", "aaa", "aaa", "aaa", "aaa") { Name = "Car wash", Sign = 17 };

        private static readonly BuildingPlan Barracks = new BuildingPlan(Place.Military, Look.ArmyGreen, Look.RoofTar, "S4 E2",
            new[] { ('a', Kind.Barracks), ('b', Kind.Lockers), ('c', Kind.Bath) },
            "aaaaaaaacccc",
            "aaaaaaaacccc",
            "aaaaaaaacccc",
            "aaaaaaaabbbb",
            "aaaaaaaabbbb",
            "aaaaaaaabbbb");

        private static readonly BuildingPlan Armory = new BuildingPlan(Place.Military, Look.Concrete, Look.RoofTar, "S3",
            new[] { ('a', Kind.Armory), ('b', Kind.Storage) },
            "aaaaabbb",
            "aaaaabbb",
            "aaaaabbb",
            "aaaaabbb",
            "aaaaabbb",
            "aaaaabbb") { HasLadder = true };

        private static readonly BuildingPlan MessHall = new BuildingPlan(Place.Military, Look.ArmyGreen, Look.RoofTar, "S3",
            new[] { ('a', Kind.Canteen), ('b', Kind.Kitchen) },
            "aaaaaaabbb",
            "aaaaaaabbb",
            "aaaaaaabbb",
            "aaaaaaabbb",
            "aaaaaaabbb",
            "aaaaaaabbb",
            "aaaaaaabbb");

        private static readonly BuildingPlan Command = new BuildingPlan(Place.Military, Look.Concrete, Look.RoofTar, "S6",
            new[] { ('a', Kind.Control), ('b', Kind.OpenOffice), ('c', Kind.Office), ('d', Kind.Ward) },
            "aaaaaabbbbbb",
            "aaaaaabbbbbb",
            "aaaaaabbbbbb",
            "............",
            "............",
            "ccccc..ddddd",
            "ccccc..ddddd",
            "ccccc..ddddd") { Name = "Army base", Sign = 18, HasLadder = true };

        // ---- The south ----

        private static readonly BuildingPlan CellBlock = new BuildingPlan(Place.Police, Look.Concrete, Look.RoofTar, "S4 N4",
            new[] { ('x', Kind.Cell), ('y', Kind.Cell), ('g', Kind.Office), ('h', Kind.Bath) },
            "xx....yy",
            "xx....yy",
            "yy....xx",
            "yy....xx",
            "xx....yy",
            "xx....yy",
            "yy....xx",
            "yy....xx",
            "xx....yy",
            "xx....yy",
            "yy....xx",
            "yy....xx",
            "xx....yy",
            "xx....yy",
            "gg....hh",
            "gg....hh") { Name = "Cell block" };

        private static readonly BuildingPlan PrisonOffice = new BuildingPlan(Place.Police, Look.Concrete, Look.RoofTar, "S7 N7",
            new[] { ('a', Kind.Reception), ('b', Kind.Office), ('c', Kind.Armory), ('d', Kind.Lockers), ('e', Kind.Ward) },
            "cccddd..eeeeee",
            "cccddd..eeeeee",
            "cccddd..eeeeee",
            "..............",
            "..............",
            "aaaaaa..bbbbbb",
            "aaaaaa..bbbbbb") { Name = "Prison", Sign = 14, HasLadder = true };

        private static readonly BuildingPlan PrisonCanteen = new BuildingPlan(Place.Police, Look.Concrete, Look.RoofTar, "S4 S11",
            new[] { ('a', Kind.Canteen), ('b', Kind.Kitchen), ('c', Kind.Workshop) },
            "aaaaaaaabbbbbb",
            "aaaaaaaabbbbbb",
            "aaaaaaaabbbbbb",
            "aaaaaaaacccccc",
            "aaaaaaaacccccc",
            "aaaaaaaacccccc",
            "aaaaaaaacccccc",
            "aaaaaaaacccccc") { Name = "Canteen", HasLadder = true };

        private static readonly BuildingPlan Mall = new BuildingPlan(Place.Market, Look.BrickTan, Look.RoofTar, "S16g W6 E7 N27g",
            new[] { ('a', Kind.Clothing), ('b', Kind.Pharmacy), ('c', Kind.Clothing), ('d', Kind.Shop), ('e', Kind.Storage), ('f', Kind.Market), ('g', Kind.Library), ('h', Kind.Dining), ('i', Kind.Canteen) },
            "aaaaaabbbbbbccccccddddddeeeeee",
            "aaaaaabbbbbbccccccddddddeeeeee",
            "aaaaaabbbbbbccccccddddddeeeeee",
            "aaaaaabbbbbbccccccddddddeeeeee",
            "aaaaaabbbbbbccccccddddddeeeeee",
            "..............................",
            "..............................",
            "..............................",
            "ffffffffffffff....gggggghhhhhh",
            "ffffffffffffff....gggggghhhhhh",
            "ffffffffffffff....gggggghhhhhh",
            "ffffffffffffff....gggggghhhhhh",
            "ffffffffffffff....gggggghhhhhh",
            "ffffffffffffff....iiiiiiiiiiii",
            "ffffffffffffff....iiiiiiiiiiii",
            "ffffffffffffff....iiiiiiiiiiii",
            "ffffffffffffff....iiiiiiiiiiii",
            "ffffffffffffff....iiiiiiiiiiii",
            "ffffffffffffff....iiiiiiiiiiii",
            "ffffffffffffff....iiiiiiiiiiii") { Name = "Mall", Sign = 13, HasLadder = true };

        private static readonly BuildingPlan BigSchool = new BuildingPlan(Place.School, Look.BrickRed, Look.RoofTar, "S13 W5 W11 E4",
            new[] { ('a', Kind.Classroom), ('b', Kind.Classroom), ('c', Kind.Classroom), ('d', Kind.Gym), ('e', Kind.Library), ('f', Kind.Office), ('g', Kind.Bath), ('h', Kind.Canteen), ('i', Kind.Classroom), ('j', Kind.Classroom) },
            "aaaaabbbbbcccccddddddd",
            "aaaaabbbbbcccccddddddd",
            "aaaaabbbbbcccccddddddd",
            "aaaaabbbbbcccccddddddd",
            "...............ddddddd",
            "...............ddddddd",
            "eeeeeffffgg....ddddddd",
            "eeeeeffffgg....ddddddd",
            "eeeeeffffgg....hhhhhhh",
            "eeeeeffffgg....hhhhhhh",
            "...............hhhhhhh",
            "...............hhhhhhh",
            "iiiiiijjjjjj...hhhhhhh",
            "iiiiiijjjjjj...hhhhhhh",
            "iiiiiijjjjjj...hhhhhhh") { Name = "High school", HasLadder = true };

        private static readonly BuildingPlan Headquarters = new BuildingPlan(Place.Police, Look.BrickTan, Look.RoofTar, "S9 W4 E4",
            new[]
            {
                ('a', Kind.Lockers), ('b', Kind.Lockers), ('c', Kind.Armory), ('d', Kind.Bath), ('e', Kind.Storage), ('f', Kind.OpenOffice), ('g', Kind.Office),
                ('h', Kind.Classroom), ('k', Kind.Reception), ('i', Kind.Storage), ('1', Kind.Cell), ('2', Kind.Cell)
            },
            "aaaabbbbccccdddeee",
            "aaaabbbbccccdddeee",
            "aaaabbbbccccdddeee",
            "..................",
            "..................",
            "ffffffffgggg11..22",
            "ffffffffgggg11..22",
            "ffffffffgggg22..11",
            "ffffffffgggg22..11",
            "ffffffff....11..22",
            "hhhhhh......11..22",
            "hhhhhhkkkkkk...iii",
            "hhhhhhkkkkkk...iii") { Name = "Police headquarters", HasLadder = true };

        // ---- Where they stand ----

        /// <summary>Pumps below a roof on posts, in front of a shop.</summary>
        private void AddPumps(float x, float z, bool alongX)
        {
            const float length = 11f, deep = 4.6f, post = 0.3f;
            float width = alongX ? length : deep, depth = alongX ? deep : length;
            roofs.Add(new Block(BlockKind.Wall, x, z, width, depth, WallHeight + 0.35f, 0f, Look.RoofTar, Look.CarRed));
            Pave(x, z, width + 1.6f, depth + 1.6f, Look.Concrete);
            foreach (float side in new[] { -1f, 1f })
            {
                float end = side * (length / 2f - 0.5f), pump = side * 2.1f;
                blocks.Add(new Block(BlockKind.Post, alongX ? x + end : x, alongX ? z : z + end, post, post, WallHeight + 0.35f));
                blocks.Add(new Block(BlockKind.FuelPump, alongX ? x + pump : x, alongX ? z : z + pump, alongX ? 0.9f : 0.6f, alongX ? 0.6f : 0.9f, 1.75f, turn: (byte)(alongX ? 0 : 1)));
            }
        }

        private readonly List<Block> paved = new List<Block>();

        /// <summary>Yards and parking lots, on which nothing grows. Only their look and outline count.</summary>
        public IReadOnlyList<Block> Paved => paved;

        private void Pave(float x, float z, float width, float depth, Look look = Look.AsphaltWorn) => paved.Add(new Block(BlockKind.Wall, x, z, width, depth, 0f, 0f, look));

        /// <summary>Lines between parked cars.</summary>
        private void AddBays(float x, float z, int count, float step)
        {
            for (int i = 0; i <= count; i++) Pave(x + (i - count / 2f) * step, z, 0.12f, 5f, Look.RoadLine);
        }

        /// <summary>A fence around a yard with gaps of 7 m, each given by its side and its distance from the middle.</summary>
        private void AddYard(float west, float east, float south, float north, float height, params (Side Side, float Offset)[] gates)
        {
            const float thick = 0.3f, gate = 7f;
            foreach (Side side in new[] { Side.North, Side.South, Side.East, Side.West })
            {
                bool alongX = side == Side.North || side == Side.South;
                float across = side == Side.North ? north : side == Side.South ? south : side == Side.East ? east : west;
                float middle = alongX ? (west + east) / 2f : (south + north) / 2f, length = alongX ? east - west : north - south, from = -length / 2f;
                foreach ((Side at, float offset) in gates)
                {
                    if (at != side) continue;
                    Piece(from, offset - gate / 2f);
                    from = offset + gate / 2f;
                }

                Piece(from, length / 2f);

                void Piece(float start, float end)
                {
                    // In parts, because every one is a thing of its own that is only drawn when it is near.
                    int parts = Math.Max(1, (int)Math.Round((end - start) / 14f));
                    for (int i = 0; i < parts; i++)
                    {
                        float size = (end - start) / parts, at = middle + start + (i + 0.5f) * size;
                        blocks.Add(new Block(BlockKind.Fence, alongX ? at : across, alongX ? across : at, alongX ? size : thick, alongX ? thick : size, height));
                    }
                }
            }
        }

        private void AddIndustry()
        {
            const float road = Industry;
            AddPowerPlant();
            Pave(57f, 345f, 78f, 48f);
            Pave(151f, 341f, 62f, 44f);
            Pave(46f, 287f, 42f, 32f);
            Pave(92f, 288f, 34f, 30f);

            // The factory, with silos and a yard for trucks.
            AddPlan(BigFactory, 58f, 347f, Side.South);
            foreach (float x in new[] { 92f, 97.5f }) Thing(BlockKind.StorageTank, x, 360f, 4.6f, 4.6f, 7.5f, 0);
            Thing(BlockKind.Smokestack, 93f, 369f, 3f, 3f, 17f, 0);
            Thing(BlockKind.Generator, 91f, 352f, 3f, 1.6f, 1.9f, 1);
            foreach ((float x, float z, int turn) in new[] { (24f, 336f, 0), (20.5f, 336f, 0), (22f, 358f, 1) }) Thing(BlockKind.Container, x, z, 2.5f, 6.1f, 2.6f, turn);
            Thing(BlockKind.Dumpster, 47f, 324f, 2f, 1.2f, 1.3f, 0);
            AddCar(66f, 321.5f, true);
            AddCar(36f, 320f, true);

            // The warehouse and its containers.
            AddPlan(BigDepot, 141f, 343f, Side.South);
            foreach ((float x, float z, int turn) in new[] { (167f, 336f, 0), (171f, 336f, 0), (175f, 337f, 0), (169f, 350f, 1), (169f, 354f, 1), (178f, 352f, 0) }) Thing(BlockKind.Container, x, z, 2.5f, 6.1f, 2.6f, turn);
            foreach ((float x, float z) in new[] { (128f, 325f), (150f, 324.5f) }) Thing(BlockKind.Pallet, x, z, 1.2f, 1f, 1f, 0);
            AddCar(137f, 322f, false);

            AddArmyBase();

            // For everybody who still has a car.
            AddPlan(AutoShop, 46f, 284f, Side.North);
            foreach ((float x, float z) in new[] { (28f, 290f), (28f, 284f), (28f, 278f) }) AddCar(x, z, true);
            Thing(BlockKind.Tires, 60.5f, 290f, 0.85f, 0.85f, 0.95f, 0);
            AddPlan(Station, 82f, 284f, Side.North);
            AddPumps(82f, 297.5f, true);
            AddPlan(CarWash, 100f, 285f, Side.North);
            AddHomeAt(125f, 285f, Side.North);
            AddHomeAt(148f, 285f, Side.North, 1);
            AddHomeAt(171f, 285f, Side.North);
            AddHomeAt(-165f, 285f, Side.North, 1);
            AddHomeAt(-165f, road + 25f, Side.South);
            AddHomeAt(-188f, road + 25f, Side.South);
        }

        private void AddPowerPlant()
        {
            const float west = -142f, east = -44f, south = 320f, north = 384f;
            AddYard(west, east, south, north, 2.4f, (Side.South, 18f), (Side.East, -8f));
            AddPlan(PowerPlant, -75f, 342f, Side.South);
            Pave(-75f, 341f, 56f, 40f);
            Pave(-123f, 340f, 29f, 23f, Look.Concrete);
            Pave(-117f, 371f, 36f, 17f, Look.Concrete);
            Thing(BlockKind.CoolingTower, -126f, 371f, 14f, 14f, 17f, 0);
            Thing(BlockKind.CoolingTower, -108f, 371f, 14f, 14f, 17f, 0);
            Thing(BlockKind.Smokestack, -92f, 376f, 3.4f, 3.4f, 18f, 0);
            foreach (float x in new[] { -80f, -73f }) Thing(BlockKind.StorageTank, x, 374f, 5f, 5f, 6.5f, 0);
            // The transformers, behind a fence of their own.
            AddYard(-138f, -108f, 328f, 352f, 2.35f, (Side.East, 0f));
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Thing(BlockKind.Transformer, -131f + i * 7f, 334.5f + j * 9f, 2.8f, 2.2f, 2.8f, 0);
            Thing(BlockKind.Generator, -103.5f, 352f, 3f, 1.6f, 1.9f, 1);
            Thing(BlockKind.Container, -50f, 362f, 2.5f, 6.1f, 2.6f, 0);
            Thing(BlockKind.Dumpster, -50f, 330f, 2f, 1.2f, 1.3f, 1);
            foreach ((float x, float z) in new[] { (-101f, 324f), (-60f, 324f), (-101f, 362f) }) Thing(BlockKind.Floodlight, x, z, 0.4f, 0.4f, 6f, 0);
            AddCar(-84f, 322.8f, true);
            foreach ((float x, float z) in new[] { (-104f, 332f), (-119f, 358f), (-62f, 362f), (-86f, 365f) }) startingZombies.Add(new Spot(x, z));
        }

        private void AddArmyBase()
        {
            const float west = -113f, east = -21f, south = 250f, north = 300.5f, gate = -67f;
            AddYard(west, east, south, north, 2.6f, (Side.North, 0f));
            Pave(-67f, 275f, 88f, 15f);
            Pave(-67f, 291.5f, 17f, 18f);
            AddPlan(Barracks, -97f, 289f, Side.South);
            AddPlan(Barracks, -97f, 261f, Side.North);
            AddPlan(MessHall, -70f, 261f, Side.North);
            AddPlan(Command, -40f, 262f, Side.North);
            AddPlan(Armory, -38f, 289f, Side.South);
            foreach (float side in new[] { -12f, 11f }) AddLookout(gate + side, 294.5f);
            foreach (float side in new[] { -1f, 1f }) Thing(BlockKind.Sandbags, gate + side * 5.4f, 302f, 2.6f, 0.7f, 0.95f, 0);
            foreach ((float x, float z) in new[] { (-82f, 275f), (-77f, 275f) }) Thing(BlockKind.Tent, x, z, 2.4f, 2.8f, 1.7f, 0);
            foreach ((float x, float z, int turn) in new[] { (-27f, 276f, 1), (-106f, 275f, 1) }) Thing(BlockKind.Container, x, z, 2.5f, 6.1f, 2.6f, turn);
            Thing(BlockKind.Generator, -55f, 274.5f, 3f, 1.6f, 1.9f, 0);
            Thing(BlockKind.Barrels, -58f, 275f, 1.3f, 1.3f, 1f, 0);
            foreach ((float x, float z) in new[] { (-86f, 280f), (-48f, 277.5f) }) Thing(BlockKind.Floodlight, x, z, 0.4f, 0.4f, 6f, 0);
            AddLoot(Place.Military, -90.5f, 275f);
            AddLoot(Place.Military, -51f, 279f);
            foreach ((float x, float z) in new[] { (-67f, 284f), (-74f, 279f), (-60f, 280f), (-44f, 275f), (-95f, 275.5f), (-30f, 272f) }) startingZombies.Add(new Spot(x, z));
        }

        private void AddSouthTown()
        {
            AddPrison();

            // The mall with its parking lot.
            AddPlan(Mall, 50f, -353f, Side.North);
            Pave(50f, -324.3f, 66f, 16.6f);
            AddBays(50f, -322f, 9, 6f);
            for (int i = 0; i < 9; i++) if (i != 4 && i != 3) AddCar(26f + i * 6f, -322f, false);
            foreach (float x in new[] { 22f, 78f }) Thing(BlockKind.Dumpster, x, -330.5f, 2f, 1.2f, 1.3f, 0);
            foreach (float x in new[] { 35f, 65f }) Thing(BlockKind.Floodlight, x, -327.5f, 0.4f, 0.4f, 6f, 0);

            // The high school, with a court outside.
            AddPlan(BigSchool, -35f, -279f, Side.South);
            Pave(-35f, -299f, 50f, 9.6f);
            Pave(-70f, -275f, 15f, 21f, Look.Concrete);
            Thing(BlockKind.Hoop, -70f, -266f, 1.7f, 1.3f, 3.3f, 0);
            Thing(BlockKind.Hoop, -70f, -284f, 1.7f, 1.3f, 3.3f, 2);
            foreach (float z in new[] { -271f, -279f }) Thing(BlockKind.Bench, -63f, z, 1.7f, 0.45f, 0.48f, 1);
            AddCar(-52f, -299.5f, true);

            AddPlan(Headquarters, 32f, -282f, Side.South);
            Pave(32f, -299.6f, 42f, 8.8f);
            foreach (float x in new[] { 17f, 24f, 44f }) AddCar(x, -299.5f, true);
            Thing(BlockKind.Floodlight, 53f, -297f, 0.4f, 0.4f, 6f, 0);
            AddPlan(DrugStore, 67f, -287f, Side.South);
            AddHomeAt(90f, -286f, Side.South, 1);
            AddHomeAt(110f, -286f, Side.South);
            AddHomeAt(150f, -286f, Side.South);
            AddHomeAt(172f, -286f, Side.South, 1);
            AddHomeAt(105f, -334f, Side.North);
            AddHomeAt(150f, -334f, Side.North, 1);
            AddHomeAt(172f, -334f, Side.North);
            foreach (float x in new[] { -94f, -117f, -140f, -163f }) AddHomeAt(x, -286f, Side.South, x == -117f ? 1 : 0);
            AddPlan(Diner, 126f, -345f, Side.North);
        }

        /// <summary>Two blocks of cells, a canteen and the offices around a yard, with towers in the corners.</summary>
        private void AddPrison()
        {
            const float west = -168f, east = -62f, south = -389f, north = -320.5f;
            AddYard(west, east, south, north, 2.8f, (Side.North, 22f));
            AddPlan(PrisonOffice, -121f, -333f, Side.North);
            Pave(-115.5f, -355f, 40.5f, 21.5f, Look.Concrete);
            Pave(-115f, -333f, 46f, 20f);
            AddPlan(CellBlock, -148f, -358f, Side.North);
            AddPlan(CellBlock, -82f, -358f, Side.North, true);
            AddPlan(PrisonCanteen, -115f, -377f, Side.North);
            AddLookout(-163.5f, -326.5f);
            AddLookout(-71f, -326.5f);
            AddLookout(-163.5f, -383f);
            AddLookout(-71f, -383f);
            // The yard, where a second fence keeps everybody away from the gate.
            AddYard(-136f, -95f, -366f, -344f, 2.35f, (Side.East, 0f), (Side.West, 0f), (Side.South, 0f));
            Thing(BlockKind.Hoop, -124f, -346.5f, 1.7f, 1.3f, 3.3f, 0);
            Thing(BlockKind.Hoop, -124f, -363f, 1.7f, 1.3f, 3.3f, 2);
            foreach (float x in new[] { -107f, -102f }) Thing(BlockKind.WeightBench, x, -349f, 1.6f, 1.5f, 1.15f, 0);
            foreach (float x in new[] { -109f, -103f }) Thing(BlockKind.PicnicTable, x, -361f, 1.8f, 1.7f, 0.78f, 0);
            foreach ((float x, float z) in new[] { (-98.5f, -326f), (-138f, -369f), (-92.5f, -369f) }) Thing(BlockKind.Floodlight, x, z, 0.4f, 0.4f, 6f, 0);
            foreach ((float x, float z) in new[] { (-115f, -354f), (-118f, -350f), (-127f, -355f), (-104f, -355f), (-92f, -330f), (-88f, -334f), (-158f, -340f), (-112f, -368f) }) startingZombies.Add(new Spot(x, z));
        }

        private const float Industry = 310f, SouthTown = -310f;

        private static readonly ParkedCar[] NewCars =
        {
            new ParkedCar(VehicleKind.Truck, Look.CarWhite, 112f, Industry + 2.3f, 90f, 0.5f, 0.7f),
            new ParkedCar(VehicleKind.Truck, Look.ArmyGreen, -66f, 279f, 0f, 0.8f, 0.9f),
            new ParkedCar(VehicleKind.Van, Look.SidingBlue, -20f, Industry - 2.3f, 270f, 0.4f, 0.8f),
            new ParkedCar(VehicleKind.Sedan, Look.CarWhite, 70f, SouthTown + 2.3f, 270f, 0.5f, 0.6f),
            new ParkedCar(VehicleKind.Pickup, Look.CarRust, -75f, SouthTown - 2.3f, 90f, 0.6f, 0.7f),
            new ParkedCar(VehicleKind.Motorbike, Look.CarRed, 2.4f, -262f, 0f, 0.8f, 0.9f)
        };

        private static readonly Spot[] NewSpawnPoints =
        {
            new Spot(0f, 250f), new Spot(0f, 290f), new Spot(0f, 340f), new Spot(-5f, 365f), new Spot(-128f, 250f), new Spot(-170f, Industry), new Spot(-155f, 360f), new Spot(-35f, 335f),
            new Spot(-67f, Industry), new Spot(40f, Industry), new Spot(100f, Industry), new Spot(165f, Industry), new Spot(112f, 350f), new Spot(190f, 345f), new Spot(66f, 268f), new Spot(140f, 262f),
            new Spot(0f, -240f), new Spot(0f, -280f), new Spot(0f, -330f), new Spot(5f, -365f), new Spot(130f, -250f), new Spot(-180f, SouthTown), new Spot(-92f, SouthTown), new Spot(-30f, SouthTown),
            new Spot(50f, SouthTown), new Spot(100f, SouthTown), new Spot(165f, SouthTown), new Spot(95f, -360f), new Spot(-45f, -345f), new Spot(-60f, -250f), new Spot(70f, -258f), new Spot(150f, -258f),
            new Spot(-20f, -365f), new Spot(155f, -360f), new Spot(-180f, -355f)
        };

        private static readonly (Species, Spot, int)[] NewAnimals =
        {
            (Species.Deer, new Spot(30f, 242f), 3), (Species.Wolf, new Spot(160f, 225f), 2), (Species.Rabbit, new Spot(-40f, 232f), 2), (Species.Boar, new Spot(-160f, 245f), 2),
            (Species.Deer, new Spot(60f, -236f), 3), (Species.Boar, new Spot(-130f, -240f), 2), (Species.Wolf, new Spot(190f, -375f), 2), (Species.Rabbit, new Spot(-20f, -238f), 3)
        };
    }
}

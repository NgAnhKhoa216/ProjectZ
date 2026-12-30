using System;
using ProjectZ.Core;

namespace ProjectZ.TownPlan
{
    /// <summary>Everything outside of the old town: the lake in the west, the harbour in the east, the woods and the farms.</summary>
    public sealed partial class TownLayout
    {
        private const float West = -200f, East = 205f, North = 175f, South = -180f;

        private static readonly Look[] HomeWalls = { Look.SidingWhite, Look.SidingBlue, Look.SidingGreen, Look.BrickRed, Look.BrickTan, Look.BarnRed };

        private void AddOutskirts()
        {
            AddLakeside();
            AddHarbour();
            AddNorthWoods();
            AddFarmland();
        }

        /// <summary>One of many homes, in a look that depends on its place.</summary>
        private void AddHomeAt(float x, float z, Side front, int upperFloors = 0, float width = 13f, float depth = 12f)
        {
            int look = SeedOf(x, z);
            AddHouse(Place.Home, x, z, upperFloors > 0 ? 15f : width, depth, front, upperFloors, HomeWalls[look % HomeWalls.Length],
                look % 2 == 0 ? Look.ShinglesBrown : Look.ShinglesDark, true);
        }

        private void AddLakeside()
        {
            const float left = West - 19f, right = West + 19f;
            AddHomeAt(left, 72f, Side.East, 1);
            AddHomeAt(left, 50f, Side.East);
            AddHouse(Place.Diner, left, 28f, 14f, 13f, Side.East, 0, Look.Planks, Look.ShinglesDark, true);
            AddHomeAt(left, -28f, Side.East);
            AddHouse(Place.Market, left, -51f, 15f, 14f, Side.East, 0, Look.BrickTan, Look.RoofTar, false);
            AddHomeAt(left, -75f, Side.East, 1);

            AddHouse(Place.Clinic, right, 74f, 15f, 13f, Side.West, 0, Look.SidingWhite, Look.RoofTar, false);
            AddHomeAt(right, 50f, Side.West, 1);
            AddHomeAt(right, 28f, Side.West);
            AddHouse(Place.GasStation, right, -28f, 13f, 11f, Side.West, 0, Look.SidingWhite, Look.RoofTar, false);
            AddHomeAt(right, -50f, Side.West);
            AddHouse(Place.School, right, -76f, 18f, 13f, Side.West, 1, Look.BrickRed, Look.RoofTar, false);

            AddHomeAt(-232f, 112f, Side.South);
            AddHomeAt(-166f, 112f, Side.South, 1);
            AddHouse(Place.Camp, -232f, -112f, 12f, 10f, Side.North, 0, Look.BarnRed, Look.ShinglesBrown, true);
            AddHomeAt(-166f, -113f, Side.North);

            // Boats on the beach, and picnic places at the water.
            foreach ((float x, float z, int turn) in new[] { (-232f, 46f, 0), (-233.5f, 14f, 1), (-231f, -12f, 0), (-233f, -34f, 1) }) Thing(BlockKind.Boat, x, z, 2f, 5f, 2f, turn);
            foreach ((float x, float z) in new[] { (-230f, 8f), (-229f, 60f), (-231f, -20f), (-150f, 20f), (-150f, -24f) }) Thing(BlockKind.PicnicTable, x, z, 1.8f, 1.7f, 0.78f, 0);
        }

        private void AddHarbour()
        {
            const float left = East - 20f;
            AddHouse(Place.Apartment, left, 102f, 18f, 13f, Side.East, 2, Look.BrickTan, Look.RoofTar, false);
            AddHouse(Place.Police, left, 46f, 16f, 13f, Side.East, 1, Look.Concrete, Look.RoofTar, false);
            AddHouse(Place.Market, left, 21f, 18f, 15f, Side.East, 0, Look.BrickRed, Look.RoofTar, false);
            AddHouse(Place.Apartment, left, -22f, 18f, 13f, Side.East, 2, Look.BrickRed, Look.RoofTar, false);
            AddHouse(Place.Garage, left, -44f, 17f, 13f, Side.East, 0, Look.MetalSheet, Look.MetalSheet, false);
            AddHouse(Place.Apartment, left, -86f, 18f, 13f, Side.East, 1, Look.SidingBlue, Look.RoofTar, false);
            AddHouse(Place.Diner, left, -109f, 15f, 12f, Side.East, 0, Look.SidingGreen, Look.RoofTar, false);

            // Large halls at the water.
            const float right = East + 27f;
            AddHouse(Place.Warehouse, right, 101f, 30f, 20f, Side.West, 0, Look.MetalSheet, Look.MetalSheet, true);
            AddHouse(Place.Factory, right, 41f, 30f, 22f, Side.West, 0, Look.BrickRed, Look.MetalSheet, true);
            AddHouse(Place.Warehouse, right, -36f, 30f, 20f, Side.West, 0, Look.MetalSheet, Look.MetalSheet, true);
            AddHouse(Place.Factory, right, -92f, 30f, 22f, Side.West, 0, Look.Concrete, Look.MetalSheet, true);

            // Containers between them, which nobody can climb.
            foreach ((float x, float z, int turn) in new[]
            {
                (222f, 14f, 0), (226f, 14f, 0), (234f, 13f, 1), (244f, 16f, 0), (248f, 16f, 0), (220f, -14f, 1), (232f, -13f, 0), (236f, -13f, 0), (246f, -12f, 1),
                (256f, 14f, 0), (222f, 83f, 1), (234f, 82f, 1), (222f, -76f, 1)
            }) Thing(BlockKind.Container, x, z, 2.5f, 6.1f, 2.6f, turn);
            foreach ((float x, float z, int turn) in new[] { (268f, 24f, 0), (267f, -24f, 1), (268f, 92f, 0) }) Thing(BlockKind.Boat, x, z, 2f, 5f, 2f, turn);

            // Homes along the two roads from the old town.
            foreach (float x in new[] { 131f, 150f, 169f }) AddHomeAt(x, 87f, Side.South, x > 140f && x < 160f ? 1 : 0);
            foreach (float x in new[] { 140f, 162f }) AddHomeAt(x, 53f, Side.North);
            foreach (float x in new[] { 124f, 146f }) AddHomeAt(x, -47f, Side.South, x > 130f ? 1 : 0);
            AddHouse(Place.Clinic, 128f, -82f, 15f, 12f, Side.North, 0, Look.SidingWhite, Look.RoofTar, false);
            AddHomeAt(152f, -81f, Side.North);
        }

        private void AddNorthWoods()
        {
            const float upper = North + 17f, lower = North - 17f;
            AddHouse(Place.Camp, -100f, upper, 18f, 12f, Side.South, 1, Look.BarnRed, Look.ShinglesBrown, true);
            AddHouse(Place.Camp, -62f, upper, 12f, 10f, Side.South, 0, Look.Planks, Look.ShinglesDark, true);
            AddHouse(Place.GasStation, -26f, upper, 13f, 11f, Side.South, 0, Look.SidingWhite, Look.RoofTar, false);
            AddHouse(Place.Warehouse, 36f, upper + 1f, 26f, 15f, Side.South, 0, Look.Planks, Look.MetalSheet, true);
            AddHouse(Place.Camp, 76f, upper, 12f, 10f, Side.South, 0, Look.BarnRed, Look.ShinglesDark, true);
            AddHouse(Place.Police, 104f, upper - 1f, 14f, 12f, Side.South, 0, Look.BrickTan, Look.RoofTar, false);
            AddHomeAt(-84f, lower, Side.North);
            AddHouse(Place.Camp, -48f, lower, 12f, 10f, Side.North, 0, Look.Planks, Look.ShinglesBrown, true);
            AddHomeAt(38f, lower, Side.North, 1);
            AddHouse(Place.Motel, 84f, lower, 26f, 11f, Side.North, 0, Look.SidingGreen, Look.RoofTar, false);

            // The campsite.
            foreach ((float x, float z, int turn) in new[] { (-10f, 153f, 0), (-14f, 146f, 1), (10f, 148f, 3), (12f, 155f, 0), (-20f, 154f, 0) }) Thing(BlockKind.Tent, x, z, 2.2f, 2.4f, 1.5f, turn);
            foreach ((float x, float z) in new[] { (-9f, 142f), (9f, 142f) }) Thing(BlockKind.PicnicTable, x, z, 1.8f, 1.7f, 0.78f, 0);
            // The sawmill.
            foreach ((float x, float z) in new[] { (54f, 194f), (57f, 189f), (17f, 190f) }) blocks.Add(new Block(BlockKind.Crate, x, z, 3f, 1.8f, 1.4f));
        }

        private void AddFarmland()
        {
            const float upper = South + 18f, lower = South - 18f;
            AddHouse(Place.Farm, -112f, lower, 20f, 13f, Side.North, 0, Look.BarnRed, Look.ShinglesDark, true);
            AddHomeAt(-82f, lower, Side.North, 1);
            AddHomeAt(-112f, upper, Side.South);
            AddHouse(Place.Farm, -62f, upper + 1f, 20f, 13f, Side.South, 0, Look.BarnRed, Look.ShinglesBrown, true);
            AddHomeAt(-34f, upper, Side.South);
            AddHouse(Place.Church, 26f, lower - 2f, 12f, 20f, Side.North, 0, Look.SidingWhite, Look.ShinglesDark, true);
            AddHomeAt(56f, lower, Side.North);
            AddHouse(Place.Farm, 40f, upper + 1f, 20f, 13f, Side.South, 0, Look.SidingGreen, Look.MetalSheet, true);
            AddHomeAt(72f, upper, Side.South, 1);
            AddHouse(Place.Garage, 104f, upper, 16f, 12f, Side.South, 0, Look.MetalSheet, Look.MetalSheet, false);
            AddHomeAt(-150f, upper, Side.South);

            foreach ((float x, float z) in new[] { (-140f, -192f), (-146f, -199f), (-133f, -201f), (124f, -165f), (130f, -171f), (92f, -192f), (100f, -196f), (108f, -190f) })
            {
                Thing(BlockKind.HayRoll, x, z, 1.3f, 1.5f, 1.5f, (int)(Math.Abs(x) + Math.Abs(z)) % 2);
            }

            foreach ((float x, float z, float width, float depth) in new[] { (-140f, -187.5f, 24f, 0.2f), (-128f, -197f, 0.2f, 18f), (100f, -187.5f, 24f, 0.2f), (88f, -196f, 0.2f, 16f) })
            {
                blocks.Add(new Block(BlockKind.Fence, x, z, width, depth, 1.1f));
            }

            for (int i = 0; i < 6; i++) blocks.Add(new Block(BlockKind.Grave, 37f + i % 2 * 3f, -204f + i / 2 * 4f, 0.8f, 0.25f, 0.95f));
        }

        /// <param name="turn">0 looks south, then west, north and east. An odd one swaps width and depth.</param>
        private void Thing(BlockKind kind, float x, float z, float width, float depth, float height, int turn) =>
            blocks.Add(new Block(kind, x, z, turn % 2 == 1 ? depth : width, turn % 2 == 1 ? width : depth, height, turn: (byte)turn));

        private static readonly ParkedCar[] FarCars =
        {
            new ParkedCar(VehicleKind.Pickup, Look.BarnRed, West - 2.3f, 60f, 180f, 0.6f, 0.7f),
            new ParkedCar(VehicleKind.Sedan, Look.CarWhite, West + 2.3f, -40f, 0f, 0.4f, 0.9f),
            new ParkedCar(VehicleKind.Motorbike, Look.CarRed, -150f, 2.4f, 270f, 0.7f, 0.9f),
            new ParkedCar(VehicleKind.Truck, Look.CarBlue, East + 2.2f, 70f - 16f, 0f, 0.6f, 0.8f),
            new ParkedCar(VehicleKind.Van, Look.SidingGreen, East - 2.3f, -34f, 180f, 0.5f, 0.6f),
            new ParkedCar(VehicleKind.Sedan, Look.CarRed, 130f, 67.7f, 90f, 0.5f, 0.8f),
            new ParkedCar(VehicleKind.Pickup, Look.CarWhite, -44f, North - 2.3f, 90f, 0.7f, 0.9f),
            new ParkedCar(VehicleKind.Motorbike, Look.CarBlue, 92f, North + 2.4f, 270f, 0.8f, 1f),
            new ParkedCar(VehicleKind.Truck, Look.BarnRed, -92f, South + 2.2f, 270f, 0.8f, 0.7f),
            new ParkedCar(VehicleKind.Pickup, Look.SidingBlue, 58f, South - 2.3f, 90f, 0.6f, 0.8f)
        };

        private static readonly Spot[] FarSpawnPoints =
        {
            new Spot(West, 100f), new Spot(West, 60f), new Spot(West, 12f), new Spot(West, -40f), new Spot(West, -90f), new Spot(-160f, 0f), new Spot(-222f, 0f),
            new Spot(-240f, 95f), new Spot(-160f, 95f), new Spot(-240f, -95f), new Spot(-160f, -95f), new Spot(-145f, 40f), new Spot(-145f, -40f),
            new Spot(East, 110f), new Spot(East, 40f), new Spot(East, 4f), new Spot(East, -40f), new Spot(East, -110f), new Spot(160f, 0f), new Spot(255f, 0f),
            new Spot(150f, 70f), new Spot(100f, 70f), new Spot(245f, 70f), new Spot(140f, -64f), new Spot(245f, -64f), new Spot(100f, -64f),
            new Spot(0f, 160f), new Spot(0f, 205f), new Spot(-110f, North), new Spot(-60f, North), new Spot(60f, North), new Spot(112f, North),
            new Spot(0f, -150f), new Spot(0f, -205f), new Spot(-130f, South), new Spot(-60f, South), new Spot(60f, South), new Spot(130f, South), new Spot(-90f, -145f), new Spot(90f, -145f)
        };

        private static readonly (Species, Spot, int)[] FarAnimals =
        {
            (Species.Deer, new Spot(-60f, 160f), 3), (Species.Wolf, new Spot(-130f, 160f), 3), (Species.Bear, new Spot(130f, 185f), 1), (Species.Deer, new Spot(110f, 150f), 2),
            (Species.Deer, new Spot(-130f, -150f), 3), (Species.Deer, new Spot(10f, -160f), 2), (Species.Wolf, new Spot(-60f, -212f), 2), (Species.Bear, new Spot(-245f, -100f), 1),
            (Species.Deer, new Spot(-150f, 60f), 3), (Species.Wolf, new Spot(160f, -125f), 2),
            (Species.Boar, new Spot(-110f, 162f), 2), (Species.Boar, new Spot(46f, 214f), 2), (Species.Boar, new Spot(-122f, -146f), 2), (Species.Boar, new Spot(130f, -158f), 1),
            (Species.Leopard, new Spot(178f, 158f), 1), (Species.Leopard, new Spot(-34f, 214f), 1), (Species.Leopard, new Spot(-214f, -154f), 1), (Species.Leopard, new Spot(-266f, -78f), 1),
            (Species.Snake, new Spot(-126f, 198f), 1), (Species.Snake, new Spot(150f, 142f), 2), (Species.Snake, new Spot(-234f, 138f), 1), (Species.Snake, new Spot(-42f, -202f), 2),
            (Species.Snake, new Spot(-174f, -150f), 1), (Species.Snake, new Spot(-234f, -50f), 1), (Species.Rabbit, new Spot(-150f, 150f), 3), (Species.Rabbit, new Spot(26f, 142f), 2),
            (Species.Rabbit, new Spot(62f, -146f), 3), (Species.Rabbit, new Spot(-90f, -214f), 2), (Species.Rabbit, new Spot(-238f, 82f), 2)
        };
    }
}

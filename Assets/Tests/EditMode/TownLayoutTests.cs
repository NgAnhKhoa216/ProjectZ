using ProjectZ.TownPlan;
using ProjectZ.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectZ.Core.Lan;
using ProjectZ.Editor;

namespace ProjectZ.Tests
{
    /// <summary>Walks every storey of the town on a grid, keeping the distance from walls that zombies need.</summary>
    public sealed class TownLayoutTests
    {
        private const float Cell = 0.25f;

        private const float BodyRadius = 0.5f;

        /// <summary>From somebody to the side of a box, like PlayerConfig.LootRange.</summary>
        private const float LootReach = 1f;
        private const int Columns = (int)(TownLand.HalfWidth * 2f / Cell) + 1, Lines = (int)(TownLand.HalfDepth * 2f / Cell) + 1;

        private static readonly TownLayout Town = new TownLayout();
        private const float HeadHeight = 2f;

        // A place is blocked when it is closer to something than a body is wide. Drawn once per storey, because the
        // town is too large to ask every block about every cell.
        private static readonly bool[][,] Taken = Enumerable.Range(0, 3).Select(storey => Draw(storey * TownLayout.StoreyHeight)).ToArray();

        /// <summary>One grid per storey, starting with the ground.</summary>
        private static readonly bool[][,] Reachable =
            Enumerable.Range(0, 3).Select(storey => Walk(storey * TownLayout.StoreyHeight)).ToArray();

        [Test]
        public void Fires_BurnAtThePlaneAndElsewhere_ButNotWhereSomebodyBegins()
        {
            const float safe = 4f;
            Assert.That(Town.Fires.Count(fire => Math.Abs(fire.X + 72f) < 20f && Math.Abs(fire.Z - 139f) < 12f), Is.GreaterThanOrEqualTo(5), "at the plane");
            Assert.That(Town.Fires.Count(fire => fire.Y > 3f), Is.EqualTo(15), "on three roofs");
            Assert.That(Town.Fires.Count, Is.InRange(24, 60));
            foreach (Spot spot in Town.Arrivals.SelectMany(arrival => arrival.Spots).Concat(Town.SpawnPoints))
            {
                foreach (BurningPlace fire in Town.Fires.Where(fire => fire.Y < 3f))
                {
                    double away = Math.Sqrt((fire.X - spot.X) * (fire.X - spot.X) + (fire.Z - spot.Z) * (fire.Z - spot.Z)) - fire.Size;
                    Assert.That(away, Is.GreaterThan(safe), $"({spot.X}, {spot.Z}) next to ({fire.X}, {fire.Z})");
                }
            }
        }

        [Test]
        public void SpawnPointsAndStartingZombies_AreReachableFromThePlayerStart()
        {
            foreach (Spot spot in Town.SpawnPoints.Concat(Town.StartingZombies))
            {
                Assert.That(IsReachable(spot.X, spot.Z, spot.Y), Is.True, $"({spot.X}, {spot.Y}, {spot.Z})");
            }
        }

        [Test]
        public void Loot_CanBeReachedWithoutAWallInBetween()
        {
            foreach ((Place place, Spot spot) in Town.Loot.Where(box => !IsOnRoof(box.Spot)))
            {
                Assert.That(CanReachLoot(spot, FurnitureModel.LootSize(place, spot)), Is.True, $"{place} ({spot.X}, {spot.Y}, {spot.Z})");
            }
        }

        [Test]
        public void Furniture_ThatCanBeSearchedCanBeReached()
        {
            string[] blocked = Town.Searches.Select(one => Town.Blocks[one.Block]).Where(block => !CanReachLoot(new Spot(block.X, block.Z, block.Bottom), (block.Width, block.Height, block.Depth)))
                .Select(block => $"{block.Kind} ({block.X}, {block.Bottom}, {block.Z})").ToArray();
            Assert.That(blocked, Is.Empty);
        }

        [Test]
        public void Houses_HaveManyPlacesToSearch()
        {
            var counts = new List<int>();
            foreach (Block roof in Town.Roofs.Where(one => Town.Loot.Any(box => box.Place == Place.Home && Inside(box.Spot.X - one.X, box.Spot.Z - one.Z, one.Width, one.Depth, 0f))))
            {
                counts.Add(Town.Loot.Count(box => Inside(box.Spot.X - roof.X, box.Spot.Z - roof.Z, roof.Width, roof.Depth, 0f))
                    + Town.Searches.Select(one => Town.Blocks[one.Block]).Count(block => Inside(block.X - roof.X, block.Z - roof.Z, roof.Width, roof.Depth, 0f)));
            }

            TestContext.Out.WriteLine($"{Town.Loot.Count} boxes, {Town.Searches.Count} pieces of furniture, {Town.WallThings.Count} things on walls, {Town.Details.Count} on floors. Homes: {string.Join(" ", counts.OrderBy(one => one))}");
            // A trailer is small.
            Assert.That(counts.Min(), Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void Boxes_ThatLookLikeAFridgeHoldFood()
        {
            Place[] homes = Town.Loot.Where(box => box.Place == Place.Home || box.Place == Place.Apartment || box.Place == Place.Motel)
                .Select(box => FurnitureModel.HeldBy(box.Place, box.Spot)).Distinct().ToArray();
            Assert.That(homes, Is.EquivalentTo(new[] { Place.Fridge, Place.Closet, Place.Drawers }));
            Assert.That(Town.Loot.Where(box => box.Place == Place.Police).Select(box => FurnitureModel.HeldBy(box.Place, box.Spot)), Is.All.EqualTo(Place.Police));
        }

        [Test]
        public void WallThings_HangOnAWall()
        {
            foreach ((int wall, Block thing) in Town.WallThings)
            {
                Block behind = Town.Blocks[wall];
                Assert.That(behind.Kind, Is.EqualTo(BlockKind.Wall));
                Assert.That(Inside(thing.X - behind.X, thing.Z - behind.Z, behind.Width, behind.Depth, 0.2f), Is.True, $"{thing.Kind} ({thing.X}, {thing.Z})");
            }
        }

        [Test]
        public void Loot_DoesNotOverlapAnything()
        {
            foreach ((Place place, Spot spot) in Town.Loot)
            {
                (float width, float _, float depth) = FurnitureModel.LootSize(place, spot);
                Block hit = BlocksAt(spot.X, spot.Z).FirstOrDefault(block =>
                    block.Bottom < spot.Y + 0.8f && block.Bottom + block.Height > spot.Y + 0.01f &&
                    Math.Abs(block.X - spot.X) < (block.Width + width) / 2f &&
                    Math.Abs(block.Z - spot.Z) < (block.Depth + depth) / 2f);
                Assert.That(hit.Width, Is.Zero, $"{place} ({spot.X}, {spot.Z}) overlaps a {hit.Kind}");
            }
        }

        [Test]
        public void SpawnPoints_AreNeverOnTopOfThePlayerStart()
        {
            Assert.That(Town.SpawnPoints.All(spot => spot.X * spot.X + spot.Z * spot.Z > 100f), Is.True);
        }

        [Test]
        public void AnimalHomes_AreReachableAndDangerousOnesAreFarFromTheStart()
        {
            foreach ((Species species, Spot spot, int _) in Town.AnimalHomes)
            {
                Assert.That(IsReachable(spot.X, spot.Z, 0f), Is.True, $"{species} ({spot.X}, {spot.Z})");
                if (species == Species.Deer || species == Species.Rabbit) continue;
                Assert.That(Math.Sqrt(spot.X * spot.X + spot.Z * spot.Z), Is.GreaterThan(45), $"{species}");
            }
        }

        [Test]
        public void Stairs_StartInReachAndEndAtTheRoof()
        {
            Assert.That(Town.Flights.Count + Town.Ladders.Count, Is.EqualTo(Town.WalkableRoofs.Count));
            foreach (Flight flight in Town.Flights)
            {
                float x = flight.X - flight.DirectionX * 0.75f;
                float z = flight.Z - flight.DirectionZ * 0.75f;
                Assert.That(IsReachable(x, z, 0f), Is.True, $"bottom ({x}, {z})");

                float topX = flight.X + flight.DirectionX * (Flight.Length + 0.75f);
                float topZ = flight.Z + flight.DirectionZ * (Flight.Length + 0.75f);
                float side = Flight.Width / 2f;
                Assert.That(Town.WalkableRoofs.Any(roof =>
                {
                    float gapX = Math.Abs(topX - roof.X) - roof.Width / 2f;
                    float gapZ = Math.Abs(topZ - roof.Z) - roof.Depth / 2f;
                    return Math.Abs(Math.Max(gapX, gapZ) - side) < 0.01f && Math.Min(gapX, gapZ) < -side;
                }), Is.True, $"top ({topX}, {topZ}) does not touch a roof");
            }
        }

        [Test]
        public void Ladders_StandOnAWallAndLeadOntoARoof()
        {
            foreach (Climb ladder in Town.Ladders)
            {
                float x = ladder.X - ladder.DirectionX * Climb.Away, z = ladder.Z - ladder.DirectionZ * Climb.Away;
                Assert.That(IsReachable(x, z, 0f), Is.True, $"foot ({x}, {z})");
                float topX = ladder.X + ladder.DirectionX * Climb.Onto, topZ = ladder.Z + ladder.DirectionZ * Climb.Onto;
                Assert.That(Town.WalkableRoofs.Any(roof => Inside(topX - roof.X, topZ - roof.Z, roof.Width, roof.Depth, -0.4f)), Is.True, $"top ({topX}, {topZ})");
                Assert.That(Town.Blocks.Any(block => block.Bottom + block.Height > ladder.Height + 0.1f && Inside(topX - block.X, topZ - block.Z, block.Width, block.Depth, BodyRadius)), Is.False, $"top ({topX}, {topZ})");
                Assert.That(Town.Panes.Any(pane => Math.Abs(pane.X - ladder.X) < 1.6f && Math.Abs(pane.Z - ladder.Z) < 1.6f), Is.False, $"a window behind ({x}, {z})");
            }
        }

        [Test]
        public void Stairs_DoNotStandInAnythingElse()
        {
            foreach (Block stairs in Town.Blocks.Where(block => block.Kind == BlockKind.Stairs))
            {
                foreach (Block other in BlocksAt(stairs.X, stairs.Z).Where(block => block.Kind != BlockKind.Stairs))
                {
                    bool isSameHeight = stairs.Bottom < other.Bottom + other.Height - 0.01f &&
                        other.Bottom < stairs.Bottom + stairs.Height - 0.01f;
                    bool overlaps = isSameHeight && Math.Abs(stairs.X - other.X) < (stairs.Width + other.Width) / 2f - 0.01f &&
                        Math.Abs(stairs.Z - other.Z) < (stairs.Depth + other.Depth) / 2f - 0.01f;
                    Assert.That(overlaps, Is.False, $"{other.Kind} at ({other.X}, {other.Z})");
                }
            }
        }

        [Test]
        public void RoofLoot_StandsOnAWalkableRoof()
        {
            foreach ((Place place, Spot spot) in Town.Loot.Where(box => IsOnRoof(box.Spot)))
            {
                Assert.That(Town.WalkableRoofs.Any(roof =>
                    Inside(spot.X - roof.X, spot.Z - roof.Z, roof.Width, roof.Depth, -1f)), Is.True, $"{place}");
            }
        }

        [Test]
        public void Loot_HasDifferentPlacesOnTheMap()
        {
            // Both computers sort the boxes by place to agree on their numbers.
            IEnumerable<(float, float, float)> spots = Town.Loot.Select(box => (box.Spot.X, box.Spot.Z, box.Spot.Y))
                .Concat(Town.Searches.Select(one => Town.Blocks[one.Block]).Select(block => (block.X, block.Z, block.Bottom)));
            Assert.That(spots.Distinct().Count(), Is.EqualTo(Town.Loot.Count + Town.Searches.Count));
        }

        [Test]
        public void InnerStairs_CanBeWalkedFromFloorToFloor()
        {
            Assert.That(Town.InnerFlights.Count, Is.EqualTo(Town.Floors.Count));
            foreach (Flight flight in Town.InnerFlights)
            {
                float before = flight.X - flight.DirectionX * 0.6f;
                Assert.That(IsReachable(before, flight.Z, flight.Y), Is.True, $"bottom ({before}, {flight.Y}, {flight.Z})");

                float after = flight.X + flight.DirectionX * (Flight.Length + 0.75f);
                float top = flight.Y + TownLayout.StoreyHeight;
                Assert.That(IsReachable(after, flight.Z, top), Is.True, $"top ({after}, {top}, {flight.Z})");
            }
        }

        [Test]
        public void Doors_OpenOnBothSidesAndLeaveRoomToBuild()
        {
            // Enough is left for what four players build.
            Assert.That(Town.AllDoors.Count(), Is.InRange(Town.Doors.Count + 200, GameMessages.MaxStructures - 400));
            foreach (Doorway door in Town.Doors)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = door.X + (door.IsAlongX ? 0f : side);
                    float z = door.Z + (door.IsAlongX ? side : 0f);
                    Assert.That(IsReachable(x, z, 0f), Is.True, $"({x}, {z})");
                }
            }
        }

        [Test]
        public void Panes_OnTheGround_CanMostlyBeClimbedByZombies()
        {
            // The same distance as in WindowPane.GetFloor.
            const float away = 0.95f;
            Pane[] low = Town.Panes.Where(pane => pane.Y < TownLayout.StoreyHeight).ToArray();
            int open = low.Count(pane => IsFree(pane, away) && IsFree(pane, -away));
            TestContext.Out.WriteLine($"{open} of {low.Length} windows");
            Assert.That(open, Is.GreaterThan(low.Length * 0.7f));

            bool IsFree(Pane pane, float side) =>
                IsReachable(pane.X + (pane.IsAlongX ? 0f : side), pane.Z + (pane.IsAlongX ? side : 0f), 0f);
        }

        [Test]
        public void Trees_AreManyAndFitInASnapshot()
        {
            Block[] trees = Town.Blocks.Where(block => block.Kind == BlockKind.Tree).ToArray();
            TestContext.Out.WriteLine($"{trees.Length} trees");
            Assert.That(trees.Length, Is.InRange(500, GameMessages.MaxTrees));
            Assert.That(trees.Select(tree => TreeModel.SpeciesAt(tree.X, tree.Z)).Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void Grass_GrowsInMeadowsAndNeitherOnRoadsNorInHouses()
        {
            byte[] free = Town.FindGrass();
            int size = (int)(TownLand.HalfWidth * 2f);
            Assert.That(Grows(0f, 20f), Is.False, "road");
            foreach (Block roof in Town.Roofs) Assert.That(Grows(roof.X, roof.Z), Is.False, $"({roof.X}, {roof.Z})");
            Assert.That(free.Sum(bits => Enumerable.Range(0, 8).Count(bit => (bits & (1 << bit)) != 0)), Is.GreaterThan(90000));

            bool Grows(float x, float z)
            {
                int bit = (int)(z + TownLand.HalfDepth) * size + (int)(x + TownLand.HalfWidth);
                return (free[bit / 8] & (1 << (bit % 8))) != 0;
            }
        }

        [Test]
        public void Panes_FitInASnapshotAndHaveDifferentPlaces()
        {
            Assert.That(Town.Panes.Count, Is.InRange(1, GameMessages.MaxWindows));
            Assert.That(Town.Panes.Select(pane => (pane.X, pane.Y, pane.Z)).Distinct().Count(), Is.EqualTo(Town.Panes.Count));
        }

        [Test]
        public void Furniture_StandsFreeAndNotInADoorOrBelowTheStairs()
        {
            foreach (Block item in Town.Blocks.Where(block => block.Kind >= BlockKind.Bed))
            {
                string name = $"{item.Kind} at ({item.X}, {item.Bottom}, {item.Z})";
                foreach (Block other in BlocksAt(item.X, item.Z))
                {
                    if (other.Equals(item) || other.Bottom >= item.Bottom + 1f
                        || other.Bottom + other.Height <= item.Bottom + 0.01f) continue;
                    bool overlaps = Math.Abs(item.X - other.X) < (item.Width + other.Width) / 2f - 0.01f
                        && Math.Abs(item.Z - other.Z) < (item.Depth + other.Depth) / 2f - 0.01f;
                    Assert.That(overlaps, Is.False, $"{name} stands in a {other.Kind} at ({other.X}, {other.Z})");
                }

                foreach (Flight flight in Town.InnerFlights.Where(flight => Math.Abs(flight.Y - item.Bottom) < 0.01f
                    || Math.Abs(flight.Y + TownLayout.StoreyHeight - item.Bottom) < 0.01f))
                {
                    float middle = flight.X + flight.DirectionX * Flight.Length / 2f;
                    Assert.That(Inside(middle - item.X, flight.Z - item.Z, item.Width + Flight.Length,
                        item.Depth + Flight.Width, 0f), Is.False, $"{name} is on the stairs");
                }

                foreach (Doorway door in Town.Doors.Where(door => item.Bottom < 1f))
                {
                    Assert.That(Inside(door.X - item.X, door.Z - item.Z, item.Width, item.Depth, 0.9f), Is.False,
                        $"{name} is in front of a door");
                }
            }
        }

        [Test]
        public void Blocks_StayInsideTheTown()
        {
            foreach (Block block in Town.Blocks)
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    foreach (float z in new[] { -1f, 1f })
                    {
                        Assert.That(TownLand.IsLand(block.X + x * block.Width / 2f, block.Z + z * block.Depth / 2f), Is.True, $"{block.Kind} at ({block.X}, {block.Z})");
                    }
                }
            }
        }

        [Test]
        public void Arrivals_WakeEverybodyInTheOpenAndNotTooFarApart()
        {
            Assert.That(Town.Arrivals.Select(arrival => arrival.Kind).Distinct().Count(), Is.EqualTo(3));
            foreach (Arrival arrival in Town.Arrivals)
            {
                Assert.That(arrival.Spots.Length, Is.EqualTo(LanProtocol.MaxPlayers));
                foreach (Spot spot in arrival.Spots)
                {
                    foreach (float x in new[] { -1.5f, 0f, 1.5f })
                    {
                        foreach (float z in new[] { -1.5f, 0f, 1.5f }) Assert.That(IsReachable(spot.X + x, spot.Z + z, 0f), Is.True, $"{arrival.Kind} ({spot.X + x}, {spot.Z + z})");
                    }

                    foreach (Spot other in arrival.Spots.Where(other => !other.Equals(spot)))
                    {
                        Assert.That(Math.Sqrt(Math.Pow(other.X - spot.X, 2) + Math.Pow(other.Z - spot.Z, 2)), Is.InRange(15.0, 80.0), $"{arrival.Kind} ({spot.X}, {spot.Z})");
                    }

                    Assert.That(Town.BearTraps.Min(trap => Math.Sqrt(Math.Pow(trap.X - spot.X, 2) + Math.Pow(trap.Z - spot.Z, 2))), Is.GreaterThan(8.0), $"{arrival.Kind} ({spot.X}, {spot.Z})");
                    Assert.That(Town.AnimalHomes.Where(home => home.Species != Species.Deer && home.Species != Species.Rabbit).Min(home => Math.Sqrt(Math.Pow(home.Spot.X - spot.X, 2) + Math.Pow(home.Spot.Z - spot.Z, 2))),
                        Is.GreaterThan(25.0), $"{arrival.Kind} ({spot.X}, {spot.Z})");
                }
            }
        }

        [Test]
        public void BearTraps_LieWhereSomebodyCanStepIntoThem()
        {
            foreach (Spot trap in Town.BearTraps)
            {
                Assert.That(IsReachable(trap.X, trap.Z, 0f), Is.True, $"({trap.X}, {trap.Z})");
                Assert.That(TownLayout.Roads.Any(road => road.Covers(trap.X, trap.Z, 1f)), Is.False, $"({trap.X}, {trap.Z})");
            }
        }

        [Test]
        public void Cars_StandFreeAndCanBeReached()
        {
            foreach (ParkedCar car in Town.Cars)
            {
                bool isAlongX = Math.Abs(Math.Sin(car.Yaw * Math.PI / 180.0)) > 0.5;
                foreach (Block block in Town.Blocks.Where(block => block.Bottom < 1f))
                {
                    Assert.That(Inside(block.X - car.X, block.Z - car.Z, block.Width + (isAlongX ? VehicleSpec.Of(car.Kind).Length : VehicleSpec.Of(car.Kind).Width),
                        block.Depth + (isAlongX ? VehicleSpec.Of(car.Kind).Width : VehicleSpec.Of(car.Kind).Length), 0.3f), Is.False, $"{block.Kind} at ({block.X}, {block.Z})");
                }

                Assert.That(IsReachable(car.X, car.Z, 0f), Is.True, $"({car.X}, {car.Z})");
            }

            Assert.That(Town.Cars.Count, Is.LessThanOrEqualTo(GameMessages.MaxCars));
            Assert.That(Town.Cars.Select(car => car.Kind).Distinct().Count(), Is.EqualTo(5));
        }

        [Test]
        public void Story_EverythingCanBeReachedAndTheHelicopterHasRoom()
        {
            const float reach = 1.4f;
            foreach (Spot spot in new[] { Town.Radio })
            {
                bool canReach = false;
                for (float x = -reach; x <= reach; x += Cell)
                {
                    for (float z = -reach; z <= reach; z += Cell)
                    {
                        canReach |= IsReachable(spot.X + x, spot.Z + z, spot.Y) && HasClearLine(spot.X + x, spot.Z + z, spot);
                    }
                }

                Assert.That(canReach, Is.True, $"({spot.X}, {spot.Y}, {spot.Z})");
            }

            Assert.That(IsReachable(Town.Landing.X, Town.Landing.Z, 0f), Is.True);
            foreach (Block block in Town.Blocks)
            {
                // Trees are wider above.
                float margin = block.Kind == BlockKind.Tree ? 6.3f : 5.5f;
                Assert.That(Inside(Town.Landing.X - block.X, Town.Landing.Z - block.Z, block.Width, block.Depth, margin * 0.75f)
                    && Math.Sqrt(Math.Pow(Town.Landing.X - block.X, 2) + Math.Pow(Town.Landing.Z - block.Z, 2)) < margin, Is.False, $"{block.Kind}");
            }
        }

        [Test]
        public void Roads_LeaveRoomForACarEverywhere()
        {
            foreach (Road road in TownLayout.Roads)
            {
                Block[] near = Town.Blocks.Where(block => road.Covers(block.X, block.Z, 3f)).ToArray();
                for (float along = -road.Length / 2f + 3f; along < road.Length / 2f - 3f; along += 0.5f)
                {
                    // The widest gap across the road at this place.
                    float gap = 0f, widest = 0f;
                    for (float across = -Road.Half; across <= Road.Half; across += 0.1f)
                    {
                        float x = road.IsAlongX ? road.Along + along : road.Across + across;
                        float z = road.IsAlongX ? road.Across + across : road.Along + along;
                        bool isLand = TownLand.IsLand(x, z);
                        gap = !isLand || near.Any(block => block.Bottom < HeadHeight && Inside(x - block.X, z - block.Z, block.Width, block.Depth, 0f)) ? 0f : gap + 0.1f;
                        widest = Math.Max(widest, gap);
                    }

                    Assert.That(widest, Is.GreaterThan(3f), $"road at {road.Across}, {along} along it");
                }
            }
        }

        [Test]
        public void Land_IsOnePieceAndNotASquare()
        {
            for (int row = 0; row < TownLand.RowCount; row++)
            {
                for (int column = 0; column < TownLand.Columns; column++)
                {
                    if (!TownLand.IsLand(TownLand.Letter(column, row))) continue;
                    (float x, float z) = TownLand.Middle(column, row);
                    bool isReached = false;
                    for (float dx = -9f; dx <= 9f; dx += 1f) for (float dz = -9f; dz <= 9f; dz += 1f) isReached |= IsReachable(x + dx, z + dz, 0f);
                    Assert.That(isReached, Is.True, $"({x}, {z})");
                }
            }

            float area = TownLand.Pieces.Sum(piece => piece.Width * piece.Depth);
            TestContext.Out.WriteLine($"{area} square metres, {Town.Roofs.Count + Town.WalkableRoofs.Count} buildings, {Town.Loot.Count} boxes, {Town.Panes.Count} windows, "
                + $"{Town.Doors.Count} doors, {Town.Blocks.Count(block => block.Kind >= BlockKind.Bed)} pieces of furniture");
            Assert.That(area, Is.LessThan(TownLand.HalfWidth * TownLand.HalfDepth * 4f * 0.85f));
        }

        [Test]
        public void Details_DoNotLieOnEachOther()
        {
            for (int i = 0; i < Town.Details.Count; i++)
            {
                Block one = Town.Details[i];
                for (int j = 0; j < i; j++)
                {
                    Block other = Town.Details[j];
                    if (Math.Abs(one.Bottom - other.Bottom) > 0.1f) continue;
                    Assert.That(Math.Abs(one.X - other.X) >= (one.Width + other.Width) / 2f || Math.Abs(one.Z - other.Z) >= (one.Depth + other.Depth) / 2f,
                        Is.True, $"{one.Kind} and {other.Kind} at ({one.X}, {one.Z})");
                }
            }
        }

        /// <summary>Two colours in the same plane flicker, because neither is in front.</summary>
        [Test]
        public void Things_HaveNoFacesThatFlicker()
        {
            var found = new HashSet<string>();
            foreach (Block block in Town.Blocks.Concat(Town.WallThings.Select(one => one.Block)).Concat(Town.Details).Where(one => ThingModel.Knows(one.Kind)))
            {
                bool isTurned = block.Turn % 2 == 1;
                float width = isTurned ? block.Depth : block.Width, depth = isTurned ? block.Width : block.Depth;
                if (!found.Add($"{block.Kind} {width:0.00} {depth:0.00} {block.Height:0.00}")) continue;
                for (int variant = 0; variant < ThingModel.Variants; variant++)
                {
                    string flicker = FindFlicker(ThingModel.Of(block.Kind, width, depth, block.Height, variant));
                    if (flicker != null) TestContext.Out.WriteLine($"{block.Kind} {width} x {depth} x {block.Height}, {variant}: {flicker}");
                    if (flicker != null) found.Add("! " + block.Kind);
                }
            }

            Assert.That(found.Where(one => one.StartsWith("!")), Is.Empty);
        }

        private static string FindFlicker(TownModel.Model model)
        {
            const float together = 0.0025f, minArea = 0.0015f;
            var faces = new List<(Look Look, int Axis, bool IsPositive, float At, float A0, float A1, float B0, float B1)>();
            foreach (KeyValuePair<Look, MeshShape> part in model)
            {
                List<float> all = part.Value.Positions;
                foreach (IGrouping<int, int> face in Enumerable.Range(0, part.Value.Triangles.Count / 3).GroupBy(i => part.Value.Triangles[i * 3]))
                {
                    // Boxes only: two triangles.
                    if (face.Count() != 2) continue;
                    int[] corners = face.SelectMany(i => part.Value.Triangles.Skip(i * 3).Take(3)).Distinct().ToArray();
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if (corners.Max(c => all[c * 3 + axis]) - corners.Min(c => all[c * 3 + axis]) > 0.0001f) continue;
                        int a = (axis + 1) % 3, b = (axis + 2) % 3;
                        float ua = all[corners[1] * 3 + a] - all[corners[0] * 3 + a], ub = all[corners[1] * 3 + b] - all[corners[0] * 3 + b];
                        float va = all[corners[2] * 3 + a] - all[corners[0] * 3 + a], vb = all[corners[2] * 3 + b] - all[corners[0] * 3 + b];
                        faces.Add((part.Key, axis, ua * vb - ub * va > 0f, all[corners[0] * 3 + axis], corners.Min(c => all[c * 3 + a]), corners.Max(c => all[c * 3 + a]),
                            corners.Min(c => all[c * 3 + b]), corners.Max(c => all[c * 3 + b])));
                    }
                }
            }

            for (int i = 0; i < faces.Count; i++)
            {
                // Nobody looks up from below.
                if (faces[i].Axis == 1 && !faces[i].IsPositive) continue;
                for (int j = 0; j < i; j++)
                {
                    var one = faces[i];
                    var other = faces[j];
                    if (one.Look == other.Look || one.Axis != other.Axis || one.IsPositive != other.IsPositive || Math.Abs(one.At - other.At) > together) continue;
                    float a = Math.Min(one.A1, other.A1) - Math.Max(one.A0, other.A0), b = Math.Min(one.B1, other.B1) - Math.Max(one.B0, other.B0);
                    if (a > 0f && b > 0f && a * b > minArea) return $"{one.Look} and {other.Look}, axis {one.Axis} at {one.At:0.000}, {a:0.00} x {b:0.00}";
                }
            }

            return null;
        }

        [Test]
        public void Loot_FitsInANetworkSnapshot()
        {
            Assert.That(Town.Loot.Count + Town.Searches.Count, Is.LessThanOrEqualTo(GameMessages.MaxLootBoxes));
        }

        [Test]
        public void Loot_EveryPlaceHasSome()
        {
            foreach (Place place in Enum.GetValues(typeof(Place)))
            {
                Assert.That(Town.Loot.Any(entry => entry.Place == place) || Town.Searches.Any(entry => entry.Holds == place), Is.True, place.ToString());
            }
        }

        // By squares, because there are too many blocks to ask all of them every time.
        private const float Square = 20f;
        private static readonly Dictionary<(int, int), List<Block>> Squares = Sort();

        private static Dictionary<(int, int), List<Block>> Sort()
        {
            var squares = new Dictionary<(int, int), List<Block>>();
            foreach (Block block in Town.Blocks)
            {
                // Everything that could touch something large whose middle is in the square.
                const float reach = 9f;
                for (int i = ToSquare(block.X - block.Width / 2f - reach); i <= ToSquare(block.X + block.Width / 2f + reach); i++)
                {
                    for (int j = ToSquare(block.Z - block.Depth / 2f - reach); j <= ToSquare(block.Z + block.Depth / 2f + reach); j++)
                    {
                        if (!squares.TryGetValue((i, j), out List<Block> list)) squares.Add((i, j), list = new List<Block>());
                        list.Add(block);
                    }
                }
            }

            return squares;
        }

        private static int ToSquare(float place) => (int)Math.Floor(place / Square);

        private static IReadOnlyList<Block> BlocksAt(float x, float z) => Squares.TryGetValue((ToSquare(x), ToSquare(z)), out List<Block> list) ? list : new List<Block>();

        private static bool IsOnRoof(Spot spot) => Math.Abs(spot.Y - TownLayout.RoofTop) < 0.01f &&
            Town.WalkableRoofs.Any(roof => Inside(spot.X - roof.X, spot.Z - roof.Z, roof.Width, roof.Depth, 0f));

        private static bool IsReachable(float x, float z, float y) =>
            Reachable[(int)Math.Round(y / TownLayout.StoreyHeight)][ToColumn(x), ToLine(z)];

        private static bool CanReachLoot(Spot loot, (float Width, float Height, float Depth) size)
        {
            int range = (int)((LootReach + Math.Max(size.Width, size.Depth) / 2f) / Cell);
            for (int i = -range; i <= range; i++)
            {
                for (int j = -range; j <= range; j++)
                {
                    // The middle of a cell, because that is what is known to be free.
                    float x = ToX(ToColumn(loot.X) + i), z = ToZ(ToLine(loot.Z) + j);
                    double aside = Math.Max(0f, Math.Abs(x - loot.X) - size.Width / 2f), ahead = Math.Max(0f, Math.Abs(z - loot.Z) - size.Depth / 2f);
                    if (aside * aside + ahead * ahead > LootReach * LootReach) continue;
                    if (IsReachable(x, z, loot.Y) && HasClearLine(x, z, loot)) return true;
                }
            }

            return false;
        }

        private static bool HasClearLine(float x, float z, Spot target)
        {
            const int steps = 30;
            // Furniture to search is not in its own way.
            Block[] near = BlocksAt(target.X, target.Z).Where(block => (block.X != target.X || block.Z != target.Z) && Inside(target.X - block.X, target.Z - block.Z, block.Width, block.Depth, 2f)
                && block.Bottom < target.Y + HeadHeight && block.Bottom + block.Height > target.Y + 0.01f).ToArray();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (near.Any(block => Inside(x + (target.X - x) * t - block.X, z + (target.Z - z) * t - block.Z, block.Width, block.Depth, 0f))) return false;
            }

            return true;
        }

        /// <summary>The ground is entered at the player start, and an upper floor from its stairs.</summary>
        private static bool[,] Walk(float level)
        {
            var reached = new bool[Columns, Lines];
            var open = new Queue<(int, int)>();
            if (level == 0f) Visit(ToColumn(0f), ToLine(0f));
            foreach (Flight flight in Town.InnerFlights)
            {
                if (Math.Abs(flight.Y + TownLayout.StoreyHeight - level) > 0.01f) continue;
                Visit(ToColumn(flight.X + flight.DirectionX * (Flight.Length + 0.75f)), ToLine(flight.Z));
            }

            while (open.Count > 0)
            {
                (int i, int j) = open.Dequeue();
                Visit(i + 1, j);
                Visit(i - 1, j);
                Visit(i, j + 1);
                Visit(i, j - 1);
            }

            return reached;

            void Visit(int i, int j)
            {
                if (i < 0 || j < 0 || i >= Columns || j >= Lines || reached[i, j]) return;
                if (level == 0f && !TownLand.IsLand(ToX(i), ToZ(j), BodyRadius)) return;
                if (Taken[(int)Math.Round(level / TownLayout.StoreyHeight)][i, j]) return;
                if (level > 0f && !IsOnFloor(ToX(i), ToZ(j), level)) return;
                reached[i, j] = true;
                open.Enqueue((i, j));
            }
        }

        /// <summary>Whether there is floor all around, also between two pieces.</summary>
        private static bool IsOnFloor(float x, float z, float level)
        {
            return HasFloor(0f, 0f) && HasFloor(BodyRadius, 0f) && HasFloor(-BodyRadius, 0f)
                && HasFloor(0f, BodyRadius) && HasFloor(0f, -BodyRadius);

            bool HasFloor(float dx, float dz) => Town.Floors.Any(pieces => pieces.Any(piece =>
                Math.Abs(piece.Bottom + piece.Height - level) < 0.01f &&
                Inside(x + dx - piece.X, z + dz - piece.Z, piece.Width, piece.Depth, 0.001f)));
        }

        private static bool[,] Draw(float level)
        {
            var taken = new bool[Columns, Lines];
            foreach (Block block in Town.Blocks)
            {
                // What is above the head or below the feet is not in the way.
                if (block.Bottom >= level + HeadHeight || block.Bottom + block.Height <= level + 0.01f) continue;
                Fill(block.X, block.Z, block.Width, block.Depth);
            }

            foreach ((Place place, Spot spot) in Town.Loot.Where(box => Math.Abs(box.Spot.Y - level) <= 0.01f))
            {
                (float width, float _, float depth) = FurnitureModel.LootSize(place, spot);
                Fill(spot.X, spot.Z, width, depth);
            }

            return taken;

            void Fill(float x, float z, float width, float depth)
            {
                float halfX = width / 2f + BodyRadius, halfZ = depth / 2f + BodyRadius;
                for (int i = Math.Max(0, ToColumn(x - halfX)); i <= Math.Min(Columns - 1, ToColumn(x + halfX)); i++)
                {
                    for (int j = Math.Max(0, ToLine(z - halfZ)); j <= Math.Min(Lines - 1, ToLine(z + halfZ)); j++)
                    {
                        taken[i, j] |= Inside(ToX(i) - x, ToZ(j) - z, width, depth, BodyRadius);
                    }
                }
            }
        }

        private static bool Inside(float dx, float dz, float width, float depth, float margin) =>
            Math.Abs(dx) < width / 2f + margin && Math.Abs(dz) < depth / 2f + margin;

        private static int ToColumn(float x) => (int)Math.Round((x + TownLand.HalfWidth) / Cell);

        private static int ToLine(float z) => (int)Math.Round((z + TownLand.HalfDepth) / Cell);

        private static float ToX(int column) => column * Cell - TownLand.HalfWidth;

        private static float ToZ(int line) => line * Cell - TownLand.HalfDepth;
    }
}

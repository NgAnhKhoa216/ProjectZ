using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectZ.Core.Lan;
using ProjectZ.Editor;

namespace ProjectZ.Tests
{
    /// <summary>Walks the town on a grid, keeping the distance from walls that zombies need.</summary>
    public sealed class TownLayoutTests
    {
        private const float Cell = 0.25f;
        private const float BodyRadius = 0.5f;
        private const float LootReach = 1.5f;
        private const int Size = (int)(TownLayout.HalfSize * 2f / Cell) + 1;

        private static readonly TownLayout Town = new TownLayout();
        private static readonly bool[,] Reachable = Walk();

        [Test]
        public void SpawnPointsAndStartingZombies_AreReachableFromThePlayerStart()
        {
            foreach (Spot spot in Town.SpawnPoints.Concat(Town.StartingZombies))
            {
                Assert.That(Reachable[ToCell(spot.X), ToCell(spot.Z)], Is.True, $"({spot.X}, {spot.Z})");
            }
        }

        [Test]
        public void Loot_CanBeReachedWithoutAWallInBetween()
        {
            foreach ((Place place, Spot spot) in Town.Loot)
            {
                Assert.That(CanReachLoot(spot), Is.True, $"{place} ({spot.X}, {spot.Z})");
            }
        }

        [Test]
        public void Loot_DoesNotOverlapAnything()
        {
            foreach ((Place place, Spot spot) in Town.Loot)
            {
                Block hit = Town.Blocks.FirstOrDefault(block =>
                    Math.Abs(block.X - spot.X) < (block.Width + TownLayout.LootWidth) / 2f &&
                    Math.Abs(block.Z - spot.Z) < (block.Depth + TownLayout.LootDepth) / 2f);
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
                Assert.That(Reachable[ToCell(spot.X), ToCell(spot.Z)], Is.True, $"{species} ({spot.X}, {spot.Z})");
                if (species == Species.Deer) continue;
                Assert.That(Math.Sqrt(spot.X * spot.X + spot.Z * spot.Z), Is.GreaterThan(45), $"{species}");
            }
        }

        [Test]
        public void Stairs_StartInReachAndEndAtTheRoof()
        {
            Assert.That(Town.Flights.Count, Is.EqualTo(Town.WalkableRoofs.Count));
            foreach (Flight flight in Town.Flights)
            {
                float x = flight.X - flight.DirectionX * 0.75f;
                float z = flight.Z - flight.DirectionZ * 0.75f;
                Assert.That(Reachable[ToCell(x), ToCell(z)], Is.True, $"bottom ({x}, {z})");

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
        public void Stairs_DoNotStandInAnythingElse()
        {
            foreach (Block stairs in Town.Blocks.Where(block => block.Kind == BlockKind.Stairs))
            {
                foreach (Block other in Town.Blocks.Where(block => block.Kind != BlockKind.Stairs))
                {
                    bool overlaps = Math.Abs(stairs.X - other.X) < (stairs.Width + other.Width) / 2f - 0.01f &&
                        Math.Abs(stairs.Z - other.Z) < (stairs.Depth + other.Depth) / 2f - 0.01f;
                    Assert.That(overlaps, Is.False, $"{other.Kind} at ({other.X}, {other.Z})");
                }
            }
        }

        [Test]
        public void RoofLoot_StandsOnAWalkableRoof()
        {
            foreach ((Place place, Spot spot) in Town.RoofLoot)
            {
                Assert.That(Town.WalkableRoofs.Any(roof =>
                    Inside(spot.X - roof.X, spot.Z - roof.Z, roof.Width, roof.Depth, -1f)), Is.True, $"{place}");
            }
        }

        [Test]
        public void Loot_HasDifferentPlacesOnTheMap()
        {
            // Both computers sort the boxes by place to agree on their numbers.
            IEnumerable<(float, float)> spots = Town.Loot.Concat(Town.RoofLoot).Select(box => (box.Spot.X, box.Spot.Z));
            Assert.That(spots.Distinct().Count(), Is.EqualTo(Town.Loot.Count + Town.RoofLoot.Count));
        }

        [Test]
        public void Blocks_StayInsideTheTown()
        {
            foreach (Block block in Town.Blocks.Where(block => block.Kind != BlockKind.Fence))
            {
                Assert.That(Math.Abs(block.X) + block.Width / 2f, Is.LessThan(TownLayout.HalfSize), $"{block.Kind}");
                Assert.That(Math.Abs(block.Z) + block.Depth / 2f, Is.LessThan(TownLayout.HalfSize), $"{block.Kind}");
            }
        }

        [Test]
        public void Loot_FitsInANetworkSnapshot()
        {
            Assert.That(Town.Loot.Count + Town.RoofLoot.Count, Is.LessThanOrEqualTo(GameMessages.MaxLootBoxes));
        }

        [Test]
        public void Loot_EveryPlaceHasSome()
        {
            foreach (Place place in Enum.GetValues(typeof(Place)))
            {
                Assert.That(Town.Loot.Any(entry => entry.Place == place), Is.True, place.ToString());
            }
        }

        private static bool CanReachLoot(Spot loot)
        {
            int range = (int)(LootReach / Cell);
            for (int i = -range; i <= range; i++)
            {
                for (int j = -range; j <= range; j++)
                {
                    float x = loot.X + i * Cell;
                    float z = loot.Z + j * Cell;
                    if (i * i + j * j > range * range) continue;
                    if (Math.Abs(x) >= TownLayout.HalfSize || Math.Abs(z) >= TownLayout.HalfSize) continue;
                    if (Reachable[ToCell(x), ToCell(z)] && HasClearLine(x, z, loot)) return true;
                }
            }

            return false;
        }

        private static bool HasClearLine(float x, float z, Spot target)
        {
            const int steps = 30;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (IsBlocked(x + (target.X - x) * t, z + (target.Z - z) * t, 0f, false)) return false;
            }

            return true;
        }

        private static bool[,] Walk()
        {
            var reached = new bool[Size, Size];
            var open = new Queue<(int, int)>();
            Visit(ToCell(0f), ToCell(0f));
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
                if (i < 0 || j < 0 || i >= Size || j >= Size || reached[i, j]) return;
                if (IsBlocked(ToWorld(i), ToWorld(j), BodyRadius, true)) return;
                reached[i, j] = true;
                open.Enqueue((i, j));
            }
        }

        private static bool IsBlocked(float x, float z, float margin, bool includeLoot)
        {
            foreach (Block block in Town.Blocks)
            {
                if (Inside(x - block.X, z - block.Z, block.Width, block.Depth, margin)) return true;
            }

            if (!includeLoot) return false;
            foreach ((Place _, Spot spot) in Town.Loot)
            {
                if (Inside(x - spot.X, z - spot.Z, TownLayout.LootWidth, TownLayout.LootDepth, margin)) return true;
            }

            return false;
        }

        private static bool Inside(float dx, float dz, float width, float depth, float margin) =>
            Math.Abs(dx) < width / 2f + margin && Math.Abs(dz) < depth / 2f + margin;

        private static int ToCell(float value) => (int)Math.Round((value + TownLayout.HalfSize) / Cell);

        private static float ToWorld(int cell) => cell * Cell - TownLayout.HalfSize;
    }
}

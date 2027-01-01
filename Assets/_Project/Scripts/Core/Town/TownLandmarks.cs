using System.Collections.Generic;

namespace ProjectZ.TownPlan
{
    /// <summary>How the players came here. The number is used in messages.</summary>
    public enum ArrivalKind : byte
    {
        PlaneCrash,
        Shipwreck,
        Bunker
    }

    /// <summary>A way to come here, with one place to wake up at for each player.</summary>
    public readonly struct Arrival
    {
        public Arrival(ArrivalKind kind, Spot origin, params Spot[] spots)
        {
            Kind = kind;
            Origin = origin;
            Spots = spots;
        }

        public ArrivalKind Kind { get; }

        /// <summary>The hole in the plane, the ship, or the room behind the door of the bunker.</summary>
        public Spot Origin { get; }

        /// <summary>The first one is right at the wreck. The others are a walk away from it.</summary>
        public Spot[] Spots { get; }
    }

    /// <summary>Wrecks, the bunker, the radar and the camp of the last survivors.</summary>
    public sealed partial class TownLayout
    {
        /// <summary>One of these begins a new game.</summary>
        public IReadOnlyList<Arrival> Arrivals { get; } = new[]
        {
            new Arrival(ArrivalKind.PlaneCrash, new Spot(-67f, 138.6f), new Spot(-70f, 134f), new Spot(-34f, 137f), new Spot(-100f, 133f), new Spot(-47f, 104f)),
            new Arrival(ArrivalKind.Shipwreck, new Spot(270f, 108f), new Spot(260f, 108f), new Spot(247f, 128f), new Spot(262f, 72f), new Spot(248f, 84f)),
            new Arrival(ArrivalKind.Bunker, new Spot(-182f, 187f), new Spot(-182f, 175f), new Spot(-206f, 154f), new Spot(-150f, 184f), new Spot(-166f, 152f))
        };

        /// <summary>Hunters set them up, and nobody came back for them.</summary>
        public IReadOnlyList<Spot> BearTraps { get; } = new[]
        {
            new Spot(-164f, 196f), new Spot(-140f, 202f), new Spot(-54f, 220f), new Spot(-92f, 216f), new Spot(140f, 164f), new Spot(174f, 150f),
            new Spot(186f, 164f), new Spot(64f, 206f), new Spot(-212f, 140f), new Spot(-190f, 160f), new Spot(-212f, -160f), new Spot(-262f, -66f),
            new Spot(154f, -152f), new Spot(170f, -160f), new Spot(-54f, -220f), new Spot(-30f, -220f)
        };

        private void AddLandmarks()
        {
            AddPlaneWreck();
            AddShipwreck();
            AddBunker();
            AddRadarSite();
            AddOutpost();
        }

        private void AddPlaneWreck()
        {
            // It came from the east: first the tail, then a wing and an engine, and the nose at last.
            Thing(BlockKind.PlaneTail, -53.5f, 140.5f, 3.4f, 5f, 4.4f, 1);
            Thing(BlockKind.PlaneBody, -74f, 139f, 3f, 13f, 3f, 1);
            Thing(BlockKind.PlaneNose, -87f, 136.6f, 3f, 5.6f, 3f, 1);
            Thing(BlockKind.PlaneWing, -72.5f, 144.8f, 2.8f, 7.6f, 0.7f, 2);
            Thing(BlockKind.PlaneWing, -61f, 128.5f, 2.6f, 7f, 0.7f, 1);
            Thing(BlockKind.PlaneEngine, -64.5f, 146.5f, 1.4f, 2.5f, 1.4f, 3);
            Thing(BlockKind.PlaneEngine, -81.5f, 130.5f, 1.4f, 2.5f, 1.4f, 0);
            Thing(BlockKind.PlaneSeats, -64f, 135f, 1.6f, 0.7f, 1.05f, 2);
            Thing(BlockKind.PlaneSeats, -61.5f, 142.5f, 1.6f, 0.7f, 1.05f, 1);
            Thing(BlockKind.PlaneSeats, -78f, 133.8f, 1.6f, 0.7f, 1.05f, 0);
            foreach ((float x, float z) in new[] { (-64.5f, 139f), (-59.5f, 137f), (-60.5f, 145.5f), (-70f, 134.3f), (-82.5f, 141.5f), (-57f, 132.8f), (-49f, 143.5f), (-49.5f, 137.5f), (-78f, 144f), (-91f, 140f), (-68.5f, 128f) })
            {
                details.Add(new Block(BlockKind.PlaneDebris, x, z, 3.4f, 3.4f, 0.3f));
            }

            AddLoot(Place.Warehouse, -67f, 131f);
            AddLoot(Place.Warehouse, -58f, 135f);
        }

        private void AddShipwreck()
        {
            Thing(BlockKind.Shipwreck, 270f, 108f, 7f, 22f, 4.6f, 0);
            Thing(BlockKind.Boat, 259f, 118f, 2f, 5f, 2f, 1);
            Thing(BlockKind.Barrels, 263f, 100f, 1.3f, 1.3f, 1f, 0);
            AddLoot(Place.Warehouse, 263.5f, 113f);
            AddLoot(Place.Warehouse, 264f, 104f);
        }

        /// <summary>One room for the guards and one for what was done here, below a hill of earth.</summary>
        private void AddBunker()
        {
            const float x = -182f, z = 185f, width = 14f, depth = 9f, slope = 1.4f;
            Paint(Look.Concrete, Look.Grass, false);
            AddBuilding(x, z, width, depth, Door(Side.South, 0f, 2f));
            // The explosion tore its door off. It lies in front, between what is left of the wall.
            doors.RemoveAt(doors.Count - 1);
            details.Add(new Block(BlockKind.BlastDoor, x + 3.1f, z - 6.6f, 2.1f, 2.4f, 0.3f));
            foreach ((float across, float ahead) in new[] { (-2.4f, 5.4f), (1.1f, 9.4f), (-4.6f, 8.9f), (5.9f, 9.3f) }) details.Add(new Block(BlockKind.Rubble, x + across, z - ahead, 1.6f, 1.6f, 0.3f));
            // It leaves a gap in the north.
            AddWall(x + 1.5f, z - 1.2f, WallThickness, depth - 2.6f);
            const float aside = WallThickness / 2f + slope / 2f;
            Thing(BlockKind.Mound, x, z + depth / 2f + aside, width + 1f, slope, 2.9f, 2);
            Thing(BlockKind.Mound, x - width / 2f - aside, z, depth, slope, 2.9f, 1);
            Thing(BlockKind.Mound, x + width / 2f + aside, z, depth, slope, 2.9f, 3);
            Thing(BlockKind.HospitalBed, x + 5.7f, z - 3f, 1f, 2f, 0.85f, 3);
            Thing(BlockKind.HospitalBed, x + 5.7f, z - 1f, 1f, 2f, 0.85f, 3);
            Thing(BlockKind.Machine, x + 3f, z - 3.7f, 1.4f, 0.8f, 1.4f, 2);
            Thing(BlockKind.OfficeDesk, x - 5.4f, z - 3.7f, 1.6f, 0.8f, 0.85f, 2);
            Thing(BlockKind.LockerRow, x - 2.6f, z + 4f, 1.8f, 0.55f, 1.9f, 0);
            AddLoot(Place.Military, x - 6.1f, z + 3.7f);
            AddLoot(Place.Clinic, x + 6f, z + 3.7f);
            startingZombies.Add(new Spot(x - 4f, z + 0.5f));
            Thing(BlockKind.Sandbags, x - 4.5f, z - 7.5f, 2.6f, 0.7f, 0.95f, 0);
            Thing(BlockKind.Sandbags, x + 4.5f, z - 7.5f, 2.6f, 0.7f, 0.95f, 0);
        }

        private void AddRadarSite()
        {
            const float x = 126f, z = -120f, half = 9f, gate = 4f;
            Thing(BlockKind.RadarTower, x + 2f, z + 2f, 2.6f, 2.6f, 15f, 0);
            foreach (float side in new[] { -1f, 1f }) blocks.Add(new Block(BlockKind.Fence, x + side * half, z, 0.3f, half * 2f, 2.4f));
            blocks.Add(new Block(BlockKind.Fence, x, z - half, half * 2f, 0.3f, 2.4f));
            foreach (float side in new[] { -1f, 1f }) blocks.Add(new Block(BlockKind.Fence, x + side * (half + gate / 2f) / 2f, z + half, half - gate / 2f, 0.3f, 2.4f));
            Thing(BlockKind.Container, x - 6.5f, z - 3f, 2.5f, 6.1f, 2.6f, 0);
            Thing(BlockKind.Barrels, x + 6.5f, z - 6.8f, 1.3f, 1.3f, 1f, 0);
            Thing(BlockKind.Sandbags, x - 5f, z + 11.5f, 2.6f, 0.7f, 0.95f, 0);
            AddLoot(Place.Checkpoint, x - 1f, z - 7.6f);
            AddLoot(Place.Checkpoint, x + 7.2f, z + 5f);
            startingZombies.Add(new Spot(x - 2f, z - 3f));
            startingZombies.Add(new Spot(x + 4f, z - 4f));
        }

        /// <summary>Sharpened trunks around tents and a lookout. Whoever lived here is gone.</summary>
        private void AddOutpost()
        {
            const float x = -116f, z = -111f, halfX = 14f, halfZ = 11f, gate = 5f, height = 2.5f, thick = 0.4f;
            Thing(BlockKind.Palisade, x, z + halfZ, halfX * 2f, thick, height, 0);
            Thing(BlockKind.Palisade, x, z - halfZ, halfX * 2f, thick, height, 0);
            Thing(BlockKind.Palisade, x - halfX, z, halfZ * 2f - thick, thick, height, 1);
            const float part = halfZ - gate / 2f - thick / 2f;
            foreach (float side in new[] { -1f, 1f }) Thing(BlockKind.Palisade, x + halfX, z + side * (gate + part) / 2f, part, thick, height, 1);

            AddLookout(x - 8.5f, z - 5.5f);
            Thing(BlockKind.Tent, x + 3f, z + 7f, 2.4f, 2.8f, 1.7f, 0);
            Thing(BlockKind.Tent, x - 2.5f, z + 7.4f, 2.2f, 2.4f, 1.5f, 0);
            Thing(BlockKind.CookPot, x + 1f, z + 2.4f, 1.3f, 1.3f, 1.3f, 0);
            Thing(BlockKind.Grill, x + 9f, z + 7.5f, 0.7f, 0.6f, 1f, 0);
            Thing(BlockKind.PicnicTable, x + 6f, z - 5f, 1.8f, 1.7f, 0.78f, 0);
            Thing(BlockKind.Pallet, x + 10.5f, z - 8.6f, 1.2f, 1f, 0.5f, 0);
            Thing(BlockKind.Sandbags, x + 18f, z + 4f, 2.6f, 0.7f, 0.95f, 1);
            Thing(BlockKind.Sandbags, x + 18f, z - 4f, 2.6f, 0.7f, 0.95f, 1);
            blocks.Add(new Block(BlockKind.Crate, x + 2f, z - 9f, 3f, 1.8f, 1.3f));
            AddLoot(Place.Camp, x - 9.5f, z + 9.6f);
            AddLoot(Place.Camp, x + 11.5f, z + 3.4f);
            startingZombies.Add(new Spot(x + 5f, z));
            startingZombies.Add(new Spot(x - 6f, z + 4f));
        }

        /// <summary>A deck on posts, with stairs and a railing. From there a rifle reaches far.</summary>
        private void AddLookout(float x, float z)
        {
            const float size = 5.6f, half = size / 2f, rail = 0.95f, post = 0.3f;
            foreach (float right in new[] { -1f, 1f })
            {
                foreach (float up in new[] { -1f, 1f }) blocks.Add(new Block(BlockKind.Post, x + right * (half - post), z + up * (half - post), post, post, WallHeight));
            }

            walkableRoofs.Add(new Block(BlockKind.Wall, x, z, size, size, WallHeight, 0f, Look.Planks, Look.Planks));
            // Up along the east side, and onto the deck in the north.
            AddSteps(x + half + Flight.Width / 2f, z - half - 0.6f, 0f, 1f);
            blocks.Add(new Block(BlockKind.Post, x - half + 0.06f, z, 0.12f, size, rail, RoofTop));
            blocks.Add(new Block(BlockKind.Post, x, z - half + 0.06f, size - 0.3f, 0.12f, rail, RoofTop));
            blocks.Add(new Block(BlockKind.Post, x, z + half - 0.06f, size - 0.3f, 0.12f, rail, RoofTop));
            blocks.Add(new Block(BlockKind.Post, x + half - 0.06f, z - 0.9f, 0.12f, size - 2.1f, rail, RoofTop));
            AddLoot(Place.Military, x - 1.6f, z - 1.6f, RoofTop);
        }
    }
}

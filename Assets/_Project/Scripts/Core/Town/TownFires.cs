using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>A place that never stops burning.</summary>
    public readonly struct BurningPlace
    {
        public BurningPlace(float x, float y, float z, float size)
        {
            X = x;
            Y = y;
            Z = z;
            Size = size;
        }

        public float X { get; }

        /// <summary>Height of the lower end of the flames.</summary>
        public float Y { get; }
        public float Z { get; }

        /// <summary>Radius in metres.</summary>
        public float Size { get; }
    }

    public sealed partial class TownLayout
    {
        private List<BurningPlace> fires;

        /// <summary>The wreck of the plane, some cars and barrels, and three houses that nobody puts out.</summary>
        public IReadOnlyList<BurningPlace> Fires => fires ??= FindFires();

        private List<BurningPlace> FindFires()
        {
            var found = new List<BurningPlace>
            {
                // Both engines, the ends of the body, and what lies around.
                new BurningPlace(-64.5f, 1.1f, 146.5f, 1.2f), new BurningPlace(-81.5f, 1.1f, 130.5f, 1.2f), new BurningPlace(-66.4f, 0.1f, 141.6f, 1f),
                new BurningPlace(-82.3f, 0.1f, 142.6f, 0.9f), new BurningPlace(-57f, 0.1f, 133.4f, 0.8f), new BurningPlace(-73f, 0.7f, 145.2f, 1.1f)
            };

            // Every few cars and barrels, spread over the whole map, but never where somebody begins.
            int number = 0;
            foreach (Block block in blocks)
            {
                bool isCar = block.Kind == BlockKind.Car, isBarrel = block.Kind == BlockKind.Barrels;
                if (!isCar && !isBarrel || block.Bottom > 0.1f || onDrives.Contains((block.X, block.Z)) || IsBelowRoof(block.X, block.Z)) continue;
                if (++number % 2 != 0 || IsNearStart(block.X, block.Z)) continue;
                found.Add(new BurningPlace(block.X, block.Height * (isCar ? 0.6f : 0.9f), block.Z, isCar ? 1.3f : 0.6f));
            }

            // One burning house in each of three villages. The flames are on the roof, so that one can still go inside.
            foreach ((float x, float z) in new[] { (-34f, 114f), (-166f, 112f), (72f, -162f) })
            {
                foreach (Block roof in Roofs)
                {
                    if (System.Math.Abs(roof.X - x) > 1f || System.Math.Abs(roof.Z - z) > 1f) continue;
                    bool alongX = roof.Width >= roof.Depth;
                    float length = (alongX ? roof.Width : roof.Depth) / 2f, span = (alongX ? roof.Depth : roof.Width) / 2f;
                    foreach ((float along, float across, float size) in new[] { (-0.7f, 0.1f, 1.5f), (-0.2f, -0.45f, 1.3f), (0.35f, 0.05f, 1.6f), (0.75f, 0.5f, 1.1f), (0.8f, -0.6f, 1f) })
                    {
                        // On the slope of the gable, see TownModel.
                        float y = roof.Height + 0.1f + span * 0.55f * (1f - System.Math.Abs(across));
                        float a = along * length, b = across * span;
                        found.Add(alongX ? new BurningPlace(roof.X + a, y, roof.Z + b, size) : new BurningPlace(roof.X + b, y, roof.Z + a, size));
                    }
                }
            }

            return found;
        }

        private bool IsBelowRoof(float x, float z)
        {
            foreach (Block roof in roofs.Concat(walkableRoofs))
            {
                if (System.Math.Abs(roof.X - x) < roof.Width / 2f + 0.5f && System.Math.Abs(roof.Z - z) < roof.Depth / 2f + 0.5f) return true;
            }

            return false;
        }

        private bool IsNearStart(float x, float z)
        {
            const float distance = 9f;
            foreach (Arrival arrival in Arrivals)
            {
                foreach (Spot spot in arrival.Spots) if (Near(spot)) return true;
            }

            foreach (Spot spot in SpawnPoints) if (Near(spot)) return true;
            return Near(new Spot(0f, 0f));

            bool Near(Spot spot) => (spot.X - x) * (spot.X - x) + (spot.Z - z) * (spot.Z - z) < distance * distance;
        }
    }
}

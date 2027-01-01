using System;
using System.Linq;
using NUnit.Framework;
using ProjectZ.TownPlan;

namespace ProjectZ.Tests
{
    public sealed class TownGroundTests
    {
        private static readonly TownLayout Town = new TownLayout();

        [Test]
        public void Ground_HasHillsThatEverybodyGetsUp()
        {
            float highest = 0f;
            for (float x = -298f; x < 298f; x += 1.3f)
            {
                for (float z = -398f; z < 398f; z += 1.3f)
                {
                    float here = Town.GroundAt(x, z), steepness = Math.Max(Math.Abs(Town.GroundAt(x + 1f, z) - here), Math.Abs(Town.GroundAt(x, z + 1f) - here));
                    highest = Math.Max(highest, here);
                    Assert.That(here, Is.InRange(0f, TownLayout.HighestGround));
                    Assert.That(steepness, Is.LessThan(TownLayout.SteepestGround * 1.05f), $"({x}, {z})");
                }
            }

            Assert.That(highest, Is.GreaterThan(8f));
        }

        [Test]
        public void Ground_BelowEveryBuildingIsLevel()
        {
            foreach (Block roof in Town.Roofs.Concat(Town.WalkableRoofs))
            {
                Assert.That(Town.IsLevel(roof.X - roof.Width / 2f, roof.X + roof.Width / 2f, roof.Z - roof.Depth / 2f, roof.Z + roof.Depth / 2f), Is.True, $"({roof.X}, {roof.Z})");
            }
        }

        [Test]
        public void Ground_AtTheWaterIsAsHighAsTheWater()
        {
            foreach (Shore shore in TownLand.Shores.Where(one => one.IsWater))
            {
                Assert.That(Town.GroundAt((shore.FromX + shore.ToX) / 2f, (shore.FromZ + shore.ToZ) / 2f), Is.EqualTo(0f).Within(0.3f));
            }
        }

        [Test]
        public void Lay_Streets_LieExactlyOnTheGround()
        {
            var flat = new TownModel.Model();
            const float height = 0.02f;
            // Across a hill, and not along the squares.
            flat.Of(Look.Asphalt).AddFace((0f, 1f, 0f), (-40f, height, 190f), (-52f, height, 233f), (71f, height, 251f), (66f, height, 187f));
            var parts = new TownModel.Model[Draping.Parts];
            Draping.Lay(flat, Town, parts);
            float area = 0f;
            foreach (MeshShape shape in parts.Where(part => part != null).SelectMany(part => part.Values))
            {
                for (int i = 0; i < shape.Triangles.Count; i += 3)
                {
                    float[] x = Of(0), y = Of(1), z = Of(2);
                    Assert.That(y.Average() - Town.GroundAt(x.Average(), z.Average()), Is.EqualTo(height).Within(0.002f));
                    area += Math.Abs((x[1] - x[0]) * (z[2] - z[0]) - (x[2] - x[0]) * (z[1] - z[0])) / 2f;

                    float[] Of(int axis) => Enumerable.Range(0, 3).Select(corner => shape.Positions[shape.Triangles[i + corner] * 3 + axis]).ToArray();
                }
            }

            // Nothing got lost on the way.
            float whole = Math.Abs(Cross(-40f, 190f, -52f, 233f) + Cross(-52f, 233f, 71f, 251f) + Cross(71f, 251f, 66f, 187f) + Cross(66f, 187f, -40f, 190f)) / 2f;
            Assert.That(area, Is.EqualTo(whole).Within(whole * 0.001f));

            float Cross(float ax, float az, float bx, float bz) => ax * bz - bx * az;
        }

        [Test]
        public void Ground_TwoPlans_AreTheSame()
        {
            var other = new TownLayout();
            for (float along = -290f; along < 290f; along += 7f) Assert.That(other.GroundAt(along, along), Is.EqualTo(Town.GroundAt(along, along)));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.TownPlan;

namespace ProjectZ.Tests
{
    public sealed class VehicleModelTests
    {
        private static readonly VehicleKind[] Kinds = (VehicleKind[])Enum.GetValues(typeof(VehicleKind));

        [TestCaseSource(nameof(Kinds))]
        public void Of_EveryKind_StandsOnTheGroundAndFitsItsSize(VehicleKind kind)
        {
            // Mirrors, bars and pipes stick out a little.
            const float beyond = 0.35f;
            VehicleSpec spec = VehicleSpec.Of(kind);
            TownModel.Model model = VehicleModel.Of(kind, Look.CarRed);
            Check(model);
            Assert.That(Extent(model, 0), Is.InRange(spec.Width * 0.9f, spec.Width + 2f * beyond));
            Assert.That(Extent(model, 2), Is.InRange(spec.Length * 0.9f, spec.Length + 2f * beyond));
            Assert.That(model.Values.SelectMany(shape => Along(shape, 1)).Min(), Is.EqualTo(0f).Within(0.02f));
            Assert.That(model.Values.SelectMany(shape => Along(shape, 1)).Max(), Is.LessThan(spec.Height + 0.6f));
        }

        [Test]
        public void Abandoned_EverySeed_IsWhole()
        {
            for (int seed = 0; seed < 15; seed++) Check(VehicleModel.Abandoned(Look.CarRust, seed));
        }

        [Test]
        public void AddProfile_OutlineWithADent_CoversOnlyTheOutline()
        {
            // Like a U, in both directions. Its area is 7 of 9.
            (float, float)[] outline = { (0f, 0f), (3f, 0f), (3f, 3f), (2f, 3f), (2f, 1f), (1f, 1f), (1f, 3f), (0f, 3f) };
            foreach ((float, float)[] corners in new[] { outline, outline.Reverse().ToArray() })
            {
                var shape = new MeshShape();
                shape.AddProfile(corners, (z, y) => 0.5f);
                float volume = 0f;
                for (int i = 0; i < shape.Triangles.Count; i += 3)
                {
                    (float x, float y, float z) a = At(i), b = At(i + 1), c = At(i + 2);
                    volume += a.x * (b.y * c.z - b.z * c.y) + a.y * (b.z * c.x - b.x * c.z) + a.z * (b.x * c.y - b.y * c.x);
                }

                // Only a closed shape whose faces all look outward has this volume.
                Assert.That(volume / 6f, Is.EqualTo(7f).Within(0.001f));

                (float, float, float) At(int i)
                {
                    int corner = shape.Triangles[i] * 3;
                    return (shape.Positions[corner], shape.Positions[corner + 1], shape.Positions[corner + 2]);
                }
            }
        }

        private static void Check(TownModel.Model model)
        {
            foreach (MeshShape shape in model.Values)
            {
                Assert.That(shape.Positions.Any(value => float.IsNaN(value) || float.IsInfinity(value)), Is.False);
                Assert.That(shape.Uvs.Count / 2, Is.EqualTo(shape.Positions.Count / 3));
                Assert.That(shape.Triangles.Max(), Is.LessThan(shape.Positions.Count / 3));
            }
        }

        private static IEnumerable<float> Along(MeshShape shape, int axis) => shape.Positions.Where((_, i) => i % 3 == axis);

        private static float Extent(TownModel.Model model, int axis) =>
            model.Values.SelectMany(shape => Along(shape, axis)).Max() - model.Values.SelectMany(shape => Along(shape, axis)).Min();
    }
}

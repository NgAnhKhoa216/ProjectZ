using System.Linq;
using NUnit.Framework;
using ProjectZ.TownPlan;

namespace ProjectZ.Tests
{
    /// <summary>What the background makes has to be what one thread made before.</summary>
    public sealed class TownShapesTests
    {
        [Test]
        public void Current_HasTheSameLandAsWithoutThreads()
        {
            TownLayout layout = TownShapes.Layout;
            TownModel.Model[] land = Draping.OfGrass(layout);
            Draping.Lay(TownModel.OfStreets(layout), layout, land);
            for (int i = 0; i < Draping.Parts; i++) Draping.Lay(TownModel.OfNature(layout, i), layout, land);
            TownShapes shapes = TownShapes.Current;
            Assert.That(TownShapes.IsReady, Is.True);
            for (int i = 0; i < Draping.Parts; i++)
            {
                Assert.That(shapes.Land[i] == null, Is.EqualTo(land[i] == null), $"part {i}");
                if (land[i] == null) continue;
                Assert.That(shapes.Land[i].Keys, Is.EquivalentTo(land[i].Keys), $"part {i}");
                foreach (Look look in land[i].Keys)
                {
                    Assert.That(shapes.Land[i][look].Positions.SequenceEqual(land[i][look].Positions), Is.True, $"part {i}, {look}");
                    Assert.That(shapes.Land[i][look].Triangles.SequenceEqual(land[i][look].Triangles), Is.True, $"part {i}, {look}");
                }
            }

            Assert.That(shapes.Grass, Is.EqualTo(layout.FindGrass()));
        }
    }
}

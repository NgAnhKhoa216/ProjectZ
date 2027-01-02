using ProjectZ.TownPlan;
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectZ.Editor;

namespace ProjectZ.Tests
{
    public sealed class TownModelTests
    {
        /// <summary>Two looks at the same height flicker.</summary>
        [Test]
        public void RoadPieces_CoverEveryRoadAndNeverEachOther()
        {
            var pieces = TownModel.RoadPieces();
            for (int i = 0; i < pieces.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    bool isApart = Math.Abs(pieces[i].X - pieces[j].X) >= (pieces[i].Width + pieces[j].Width) / 2f - 0.001f
                        || Math.Abs(pieces[i].Z - pieces[j].Z) >= (pieces[i].Depth + pieces[j].Depth) / 2f - 0.001f;
                    Assert.That(isApart, Is.True, $"{pieces[i]} and {pieces[j]}");
                }
            }

            foreach (Road road in TownLayout.Roads)
            {
                for (float along = -road.Length / 2f + 0.5f; along < road.Length / 2f; along += 1f)
                {
                    float x = road.IsAlongX ? road.Along + along : road.Across + 1.3f, z = road.IsAlongX ? road.Across + 1.3f : road.Along + along;
                    Assert.That(pieces.Any(one => Math.Abs(one.X - x) <= one.Width / 2f + 0.001f && Math.Abs(one.Z - z) <= one.Depth / 2f + 0.001f), Is.True, $"({x}, {z})");
                }
            }
        }

        [Test]
        public void Rocks_AreSolidAndManyAndNotOnARoad()
        {
            Block[] rocks = TownShapes.Layout.Blocks.Where(one => one.Kind == BlockKind.Rock).ToArray();
            TestContext.Out.WriteLine($"{rocks.Length} rocks");
            Assert.That(rocks.Length, Is.GreaterThan(150));
            Assert.That(rocks.Where(rock => TownLayout.Roads.Any(road => road.Covers(rock.X, rock.Z, 1f))), Is.Empty);
        }

        [Test]
        public void Box_EveryFace_LooksOutward()
        {
            var shape = new MeshShape();
            shape.AddBox(5f, 1f, -3f, 2f, 1f, 4f, (0.2f, 0.3f));

            for (int i = 0; i < shape.Triangles.Count; i += 3)
            {
                float[] a = Corner(shape, i), b = Corner(shape, i + 1), c = Corner(shape, i + 2);
                float x = (b[1] - a[1]) * (c[2] - a[2]) - (b[2] - a[2]) * (c[1] - a[1]);
                float y = (b[2] - a[2]) * (c[0] - a[0]) - (b[0] - a[0]) * (c[2] - a[2]);
                float z = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
                float outward = x * (a[0] - 5f) + y * (a[1] - 1.5f) + z * (a[2] + 3f);
                Assert.That(outward, Is.GreaterThan(0f), $"triangle {i / 3}");
            }
        }

        [Test]
        public void Town_EveryShape_StaysInTheTownAndHasALook()
        {
            var town = new TownLayout();
            IEnumerable<TownModel.Model> models = town.Blocks.Select(block => TownModel.OfBlock(block))
                .Concat(town.Roofs.Concat(town.WalkableRoofs).Select(roof => TownModel.OfRoof(roof)))
                .Concat(town.Floors.Select(floor => TownModel.OfFloor(floor, town.Details)))
                .Concat(town.Panes.Select(pane => OpeningModel.OfPane(pane.Style, pane.Width)))
                .Concat(town.Panes.Select(pane => TownModel.OfBrokenPane(pane.Width, 5)))
                .Append(TownModel.OfStreets(town))
                .Concat(Enumerable.Range(0, TownModel.NatureColumns * TownModel.NatureRows).Select(part => TownModel.OfNature(town, part)));
            foreach (TownModel.Model model in models)
            {
                foreach (KeyValuePair<Look, MeshShape> part in model)
                {
                    Assert.That(TownLooks.Of(part.Key).Metres, Is.GreaterThan(0f));
                    Assert.That(part.Value.Uvs.Count / 2, Is.EqualTo(part.Value.Positions.Count / 3));
                    Assert.That(part.Value.Positions.All(value => Math.Abs(value) < TownLand.HalfDepth + 62f), Is.True, $"{part.Key}");
                }
            }
        }

        [Test]
        public void Trees_StandOnTheGroundAndAreNotTooDetailed()
        {
            foreach (TreeSpecies species in Enum.GetValues(typeof(TreeSpecies)))
            {
                for (int variant = 0; variant < TreeModel.Variants; variant++)
                {
                    TownModel.Model model = TreeModel.Of(species, variant);
                    float[] heights = model.SelectMany(part => part.Value.Positions.Where((_, i) => i % 3 == 1)).ToArray();
                    Assert.That(heights.Min(), Is.EqualTo(0f).Within(0.05f), $"{species} {variant}");
                    Assert.That(heights.Max(), Is.InRange(4f, 9.5f), $"{species} {variant}");
                    Assert.That(model.Sum(part => part.Value.Triangles.Count / 3), Is.LessThan(420), $"{species} {variant}");
                }
            }
        }

        [Test]
        public void SignBoards_HaveATextInTheTexture()
        {
            Assert.That(new TownLayout().SignBoards.All(sign => sign.Name < TownModel.SignNames.Length), Is.True);
        }

        private static float[] Corner(MeshShape shape, int triangleCorner)
        {
            int at = shape.Triangles[triangleCorner] * 3;
            return new[] { shape.Positions[at], shape.Positions[at + 1], shape.Positions[at + 2] };
        }
    }
}

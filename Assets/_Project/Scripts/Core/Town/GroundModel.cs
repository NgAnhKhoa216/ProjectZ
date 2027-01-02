using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>What lies and grows on the ground everywhere: rocks, bushes and fallen trunks.</summary>
    public static class GroundModel
    {
        /// <summary>A rock: a block from which slanted pieces were cut, so that every side is flat and none is like another.</summary>
        /// <param name="bottom">A little of it is below that.</param>
        /// <param name="hasMoss">On what looks up.</param>
        /// <param name="cuts">Fewer for a small one.</param>
        public static void AddRock(TownModel.Model model, float x, float bottom, float z, float width, float height, float depth, int seed, bool hasMoss, int cuts = 13)
        {
            const float below = -0.15f;
            // All in shares of its size, from -0.5 to 0.5 and from below the ground to 1.
            var faces = new List<List<(float X, float Y, float Z)>>();
            foreach ((int axis, float at) in new[] { (0, -0.5f), (0, 0.5f), (1, below), (1, 1f), (2, -0.5f), (2, 0.5f) })
            {
                (float X, float Y, float Z) Corner(float one, float other) => axis == 0 ? (at, other > 0f ? 1f : below, one) : axis == 1 ? (one, at, other) : (one, other > 0f ? 1f : below, at);
                faces.Add(new List<(float X, float Y, float Z)> { Corner(-0.5f, -0.5f), Corner(0.5f, -0.5f), Corner(0.5f, 0.5f), Corner(-0.5f, 0.5f) });
            }

            float turn = Roll(0) * 6.28f;
            for (int i = 0; i < cuts; i++)
            {
                // The first ones go around it, the others take the edges of the top.
                bool isSide = i < cuts * 0.55f;
                float angle = turn + i * (isSide ? 6.2832f / (cuts * 0.55f) : 2.4f) + 0.7f * Roll(i * 3 + 1);
                float up = isSide ? 0.08f + 0.34f * Roll(i * 3 + 2) : 0.75f + 0.9f * Roll(i * 3 + 2), flat = (float)Math.Sqrt(1f / (1f + up * up));
                float nx = Cos(angle) * flat, ny = up * flat, nz = Sin(angle) * flat;
                // How far the plane is from the middle of the ground.
                Cut(nx, ny, nz, isSide ? 0.4f + 0.1f * Roll(i * 3 + 3) + ny * 0.25f : (0.3f + 0.12f * Roll(i * 3 + 3)) * flat + ny * 0.72f);
            }

            foreach (List<(float X, float Y, float Z)> face in faces)
            {
                float middleX = face.Average(one => one.X), middleY = face.Average(one => one.Y), middleZ = face.Average(one => one.Z);
                if (middleY <= below + 0.001f) continue;
                (float nx, float ny, float nz) = NormalOf(face);
                if (nx * middleX + ny * (middleY - 0.3f) + nz * middleZ < 0f) (nx, ny, nz) = (-nx, -ny, -nz);
                // Of the whole size, where the slopes are others.
                (nx, ny, nz) = (nx / width, ny / height, nz / depth);
                bool isTop = ny > 0.9f * (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                model.Of(hasMoss && isTop ? Look.Leaves : Look.Stone).AddFace((nx, ny, nz), face.Select(one => (x + one.X * width, bottom + one.Y * height, z + one.Z * depth)).ToArray());
            }

            float Roll(int number) => MeshShape.Noise(seed * 31 + number);

            void Cut(float nx, float ny, float nz, float far)
            {
                const float thin = 0.0001f;
                var edge = new List<(float X, float Y, float Z)>();
                for (int f = faces.Count - 1; f >= 0; f--)
                {
                    List<(float X, float Y, float Z)> face = faces[f], left = new List<(float X, float Y, float Z)>();
                    for (int i = 0; i < face.Count; i++)
                    {
                        (float X, float Y, float Z) from = face[i], to = face[(i + 1) % face.Count];
                        float before = from.X * nx + from.Y * ny + from.Z * nz - far, after = to.X * nx + to.Y * ny + to.Z * nz - far;
                        if (before <= 0f) left.Add(from);
                        if (before <= 0f == after <= 0f) continue;
                        float share = before / (before - after);
                        var on = (from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share, from.Z + (to.Z - from.Z) * share);
                        left.Add(on);
                        if (!edge.Any(one => Math.Abs(one.X - on.Item1) + Math.Abs(one.Y - on.Item2) + Math.Abs(one.Z - on.Item3) < thin)) edge.Add(on);
                    }

                    if (left.Count < 3) faces.RemoveAt(f);
                    else faces[f] = left;
                }

                if (edge.Count < 3) return;
                // The new side, with its corners in order around its middle.
                float middleX = edge.Average(one => one.X), middleY = edge.Average(one => one.Y), middleZ = edge.Average(one => one.Z);
                float ux = -nz, uz = nx, size = (float)Math.Sqrt(ux * ux + uz * uz);
                (ux, uz) = (ux / size, uz / size);
                float vx = ny * uz, vy = nz * ux - nx * uz, vz = -ny * ux;
                faces.Add(edge.OrderBy(one => Math.Atan2((one.X - middleX) * vx + (one.Y - middleY) * vy + (one.Z - middleZ) * vz, (one.X - middleX) * ux + (one.Z - middleZ) * uz)).ToList());
            }
        }

        private static (float X, float Y, float Z) NormalOf(List<(float X, float Y, float Z)> face)
        {
            // Of the whole outline, because three corners can lie in one line.
            float x = 0f, y = 0f, z = 0f;
            for (int i = 0; i < face.Count; i++)
            {
                (float X, float Y, float Z) a = face[i], b = face[(i + 1) % face.Count];
                x += (a.Y - b.Y) * (a.Z + b.Z);
                y += (a.Z - b.Z) * (a.X + b.X);
                z += (a.X - b.X) * (a.Y + b.Y);
            }

            return (x, y, z);
        }

        /// <summary>A bush: a dark inside, and around it leaves in layers, which hang at the lower edge and stand at the top.</summary>
        /// <param name="leaves">Its inside and the lower leaves.</param>
        /// <param name="tips">The upper leaves, in a lighter colour.</param>
        /// <param name="size">Radius.</param>
        public static void AddBush(MeshShape leaves, MeshShape tips, float x, float z, float size, int seed)
        {
            leaves.AddBlob(x, size * 0.42f, z, size * 0.78f, size * 0.62f, seed);
            // How many, how far out and how high they begin, and how much they rise.
            foreach ((int count, float far, float low, float rise, bool isTip) in new[]
            {
                (9, 0.62f, 0.3f, -0.12f, false), (8, 0.52f, 0.52f, 0.1f, true), (7, 0.38f, 0.74f, 0.25f, false), (6, 0.2f, 0.9f, 0.4f, true), (3, 0.04f, 1f, 0.75f, true)
            })
            {
                for (int i = 0; i < count; i++)
                {
                    int own = seed * 19 + count * 7 + i;
                    float angle = (i + 0.8f * MeshShape.Noise(own)) * 6.2832f / count, dx = Cos(angle), dz = Sin(angle);
                    float length = size * (0.5f + 0.2f * MeshShape.Noise(own + 1)), wide = length * 0.33f, out_ = length * (1f - Math.Max(0f, rise) * 0.55f), up = length * (rise + 0.15f * MeshShape.Noise(own + 2));
                    float footX = x + dx * far * size, footY = low * size, footZ = z + dz * far * size;
                    // Folded along its middle: one half is lighter than the other.
                    var foot = (footX, footY, footZ);
                    var tip = (footX + dx * out_, footY + up, footZ + dz * out_);
                    float middleX = footX + dx * out_ * 0.5f, middleY = footY + up * 0.5f + length * 0.14f, middleZ = footZ + dz * out_ * 0.5f;
                    MeshShape shape = isTip ? tips : leaves;
                    foreach (float side in new[] { -1f, 1f }) shape.AddFace((dz * side * 0.4f, 1f, -dx * side * 0.4f), foot, (middleX + dz * wide * side, middleY - wide * 0.5f, middleZ - dx * wide * side), tip);
                }
            }
        }

        /// <summary>A trunk that fell long ago, with broken branches and light wood at its ends.</summary>
        public static void AddLog(TownModel.Model model, float x, float z, float length, float radius, bool alongX, int seed)
        {
            MeshShape bark = model.Of(seed % 2 == 0 ? Look.DeadWood : Look.Bark);
            int axis = alongX ? 0 : 2;
            bark.AddCylinder(x, radius * 0.8f, z, radius, length, axis, 8);
            model.Of(Look.Planks).AddCylinder(x, radius * 0.8f, z, radius * 0.78f, length + 0.03f, axis, 8);
            for (int i = 0; i < 3; i++)
            {
                float along = (MeshShape.Noise(seed + i) - 0.5f) * length * 0.8f, side = i % 2 == 0 ? 1f : -1f, tall = 0.25f + 0.3f * MeshShape.Noise(seed + i + 9);
                bark.AddCone(x + (alongX ? along : 0f), radius, z + (alongX ? 0f : along), radius * 0.34f, radius * 0.16f, tall, 4, alongX ? 0.12f : side * tall * 0.8f, alongX ? side * tall * 0.8f : 0.12f);
            }

            if (seed % 3 == 0) model.Of(Look.LeavesDry).AddBlob(x + (alongX ? length * 0.2f : 0f), radius * 1.45f, z + (alongX ? 0f : length * 0.2f), radius * 1.1f, radius * 0.5f, seed);
        }

        private static float Cos(float angle) => (float)Math.Cos(angle);

        private static float Sin(float angle) => (float)Math.Sin(angle);
    }
}

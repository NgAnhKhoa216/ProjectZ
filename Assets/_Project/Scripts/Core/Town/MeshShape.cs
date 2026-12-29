using System;
using System.Collections.Generic;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// A low-poly shape in metres, as plain numbers without Unity types, so that it can also be drawn
    /// and tested without the editor. Every face has its own corners, which gives hard edges.
    /// </summary>
    public sealed class MeshShape
    {
        /// <summary>x, y, z of each corner.</summary>
        public List<float> Positions { get; } = new List<float>();

        /// <summary>u, v of each corner. Metres along the face, unless given.</summary>
        public List<float> Uvs { get; } = new List<float>();

        /// <summary>Three corners each, clockwise as seen from outside, which Unity expects.</summary>
        public List<int> Triangles { get; } = new List<int>();

        /// <summary>A flat face with any number of corners in order. It is turned to face outward.</summary>
        public void AddFace((float X, float Y, float Z) outward, params (float X, float Y, float Z)[] corners)
        {
            int first = Positions.Count / 3;
            foreach ((float x, float y, float z) in corners)
            {
                Positions.Add(x);
                Positions.Add(y);
                Positions.Add(z);
                // World positions, so that the pattern goes on from one wall piece to the next.
                float ax = Math.Abs(outward.X), ay = Math.Abs(outward.Y), az = Math.Abs(outward.Z);
                bool isTop = ay > ax && ay > az;
                Uvs.Add(!isTop && ax > az ? z : x);
                Uvs.Add(isTop ? z : y);
            }

            (float X, float Y, float Z) a = corners[0], b = corners[1], c = corners[2];
            float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            float facing = (uy * vz - uz * vy) * outward.X + (uz * vx - ux * vz) * outward.Y
                + (ux * vy - uy * vx) * outward.Z;
            for (int i = 1; i < corners.Length - 1; i++)
            {
                Triangles.Add(first);
                Triangles.Add(first + (facing >= 0f ? i : i + 1));
                Triangles.Add(first + (facing >= 0f ? i + 1 : i));
            }
        }

        /// <param name="x">Middle.</param>
        /// <param name="bottom">Lower side.</param>
        /// <param name="z">Middle.</param>
        /// <param name="width">Along x.</param>
        /// <param name="height">Along y.</param>
        /// <param name="depth">Along z.</param>
        /// <param name="taper">How much shorter the upper side is at each end, along x and z.</param>
        public void AddBox(float x, float bottom, float z, float width, float height, float depth,
            (float X, float Z) taper = default)
        {
            float x0 = x - width / 2f, x1 = x + width / 2f, z0 = z - depth / 2f, z1 = z + depth / 2f;
            float y0 = bottom, y1 = bottom + height;
            float a0 = x0 + taper.X, a1 = x1 - taper.X, b0 = z0 + taper.Z, b1 = z1 - taper.Z;
            AddFace((0f, 1f, 0f), (a0, y1, b0), (a0, y1, b1), (a1, y1, b1), (a1, y1, b0));
            AddFace((0f, -1f, 0f), (x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1));
            AddFace((-1f, 0f, 0f), (x0, y0, z0), (x0, y0, z1), (a0, y1, b1), (a0, y1, b0));
            AddFace((1f, 0f, 0f), (x1, y0, z0), (x1, y0, z1), (a1, y1, b1), (a1, y1, b0));
            AddFace((0f, 0f, -1f), (x0, y0, z0), (x1, y0, z0), (a1, y1, b0), (a0, y1, b0));
            AddFace((0f, 0f, 1f), (x0, y0, z1), (x1, y0, z1), (a1, y1, b1), (a0, y1, b1));
        }

        /// <summary>A rectangle that lies flat.</summary>
        public void AddFlat(float x, float y, float z, float width, float depth) => AddFace((0f, 1f, 0f),
            (x - width / 2f, y, z - depth / 2f), (x - width / 2f, y, z + depth / 2f),
            (x + width / 2f, y, z + depth / 2f), (x + width / 2f, y, z - depth / 2f));

        /// <summary>A flat spot with an uneven outline, such as dirt.</summary>
        public void AddPatch(float x, float y, float z, float radius, int seed)
        {
            const int sides = 9;
            var corners = new (float, float, float)[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * (float)Math.PI / sides;
                float reach = radius * (0.65f + 0.5f * Noise(seed * 31 + i));
                corners[i] = (x + Sin(angle) * reach, y, z + Cos(angle) * reach);
            }

            // One by one from the middle, because the outline can bend inward.
            for (int i = 0; i < sides; i++) AddFace((0f, 1f, 0f), (x, y, z), corners[i], corners[(i + 1) % sides]);
        }

        /// <summary>A standing or lying cylinder with few sides.</summary>
        /// <param name="axis">0 along x, 1 upright, 2 along z.</param>
        public void AddCylinder(float x, float y, float z, float radius, float length, int axis, int sides = 8)
        {
            var ends = new[] { new (float, float, float)[sides], new (float, float, float)[sides] };
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + 0.5f) * 2f * (float)Math.PI / sides;
                for (int end = 0; end < 2; end++)
                {
                    ends[end][i] = Turn(Cos(angle) * radius, (end - 0.5f) * length, Sin(angle) * radius);
                }
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                float middle = (i + 1f) * 2f * (float)Math.PI / sides;
                AddFace(Direction(Cos(middle), 0f, Sin(middle)), ends[0][i], ends[0][next], ends[1][next], ends[1][i]);
            }

            AddFace(Direction(0f, -1f, 0f), ends[0]);
            AddFace(Direction(0f, 1f, 0f), ends[1]);

            (float, float, float) Turn(float across, float along, float side)
            {
                (float dx, float dy, float dz) = Direction(across, along, side);
                return (x + dx, y + dy, z + dz);
            }

            (float, float, float) Direction(float across, float along, float side) =>
                axis == 0 ? (along, across, side) : axis == 1 ? (across, along, side) : (across, side, along);
        }

        /// <summary>A trunk, a branch or a layer of a pine: a cone that can lean, with or without a point.</summary>
        /// <param name="x">Middle of the lower end.</param>
        /// <param name="bottom">Height of the lower end.</param>
        /// <param name="z">Middle of the lower end.</param>
        /// <param name="low">Radius of the lower end.</param>
        /// <param name="high">Radius of the upper end.</param>
        /// <param name="height">From end to end.</param>
        /// <param name="sides">How round it is.</param>
        /// <param name="leanX">How far the upper end is moved aside.</param>
        /// <param name="leanZ">The same along z.</param>
        /// <param name="turn">In radians.</param>
        /// <param name="droop">How much lower every second corner hangs.</param>
        public void AddCone(float x, float bottom, float z, float low, float high, float height, int sides,
            float leanX = 0f, float leanZ = 0f, float turn = 0f, float droop = 0f)
        {
            var foot = new (float X, float Y, float Z)[sides];
            var top = new (float X, float Y, float Z)[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = turn + i * 2f * (float)Math.PI / sides;
                foot[i] = (x + Cos(angle) * low, bottom - (i % 2 == 0 ? droop : 0f), z + Sin(angle) * low);
                top[i] = (x + leanX + Cos(angle) * high, bottom + height, z + leanZ + Sin(angle) * high);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                float middle = turn + (i + 0.5f) * 2f * (float)Math.PI / sides;
                AddFace((Cos(middle), (low - high) / height, Sin(middle)), foot[i], foot[next], top[next], top[i]);
            }

            AddFace((0f, -1f, 0f), foot);
            AddFace((0f, 1f, 0f), top);
        }

        /// <summary>An uneven ball with 20 faces, for leaves.</summary>
        public void AddBlob(float x, float y, float z, float radius, float height, int seed)
        {
            const float t = 1.618034f;
            var corners = new (float X, float Y, float Z)[]
            {
                (-1f, t, 0f), (1f, t, 0f), (-1f, -t, 0f), (1f, -t, 0f), (0f, -1f, t), (0f, 1f, t),
                (0f, -1f, -t), (0f, 1f, -t), (t, 0f, -1f), (t, 0f, 1f), (-t, 0f, -1f), (-t, 0f, 1f)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            float length = (float)Math.Sqrt(1f + t * t);
            for (int i = 0; i < corners.Length; i++)
            {
                float size = (0.8f + 0.35f * Noise(seed * 17 + i)) / length;
                corners[i] = (corners[i].X * size * radius, corners[i].Y * size * height, corners[i].Z * size * radius);
            }

            for (int i = 0; i < faces.Length; i += 3)
            {
                (float X, float Y, float Z) a = corners[faces[i]], b = corners[faces[i + 1]], c = corners[faces[i + 2]];
                AddFace((a.X + b.X + c.X, a.Y + b.Y + c.Y, a.Z + b.Z + c.Z),
                    (x + a.X, y + a.Y, z + a.Z), (x + b.X, y + b.Y, z + b.Z), (x + c.X, y + c.Y, z + c.Z));
            }
        }

        /// <summary>Always the same number from 0 to 1 for the same seed.</summary>
        public static float Noise(int seed)
        {
            unchecked
            {
                uint n = (uint)seed * 2654435761u;
                n ^= n >> 15;
                n *= 2246822519u;
                n ^= n >> 13;
                return (n & 0xFFFF) / 65535f;
            }
        }

        private static float Sin(float angle) => (float)Math.Sin(angle);

        private static float Cos(float angle) => (float)Math.Cos(angle);
    }
}

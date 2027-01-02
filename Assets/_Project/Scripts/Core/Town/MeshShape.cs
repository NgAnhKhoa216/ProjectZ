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

        /// <summary>
        /// Cuts an outline that is seen from the side, and gives it a width. With an inner side it becomes two
        /// plates, one on the left and one on the right.
        /// </summary>
        /// <param name="outline">z and y of the corners in order. It may have dents, but must not cross itself.</param>
        /// <param name="outer">From the middle to the outer side at a z and y.</param>
        /// <param name="inner">The same for the inner side, or null for a solid piece.</param>
        public void AddProfile((float Z, float Y)[] outline, Func<float, float, float> outer, Func<float, float, float> inner = null)
        {
            float area = 0f;
            for (int i = 0; i < outline.Length; i++)
            {
                (float Z, float Y) a = outline[i], b = outline[(i + 1) % outline.Length];
                area += a.Z * b.Y - b.Z * a.Y;
            }

            if (area < 0f) Array.Reverse(outline = ((float, float)[])outline.Clone());
            List<int> ears = CutEars(outline);
            foreach (float side in new[] { -1f, 1f })
            {
                if (side < 0f && inner == null) continue;
                Func<float, float, float> far = (z, y) => side * outer(z, y), near = (z, y) => inner == null ? -outer(z, y) : side * inner(z, y);
                for (int i = 0; i < outline.Length; i++)
                {
                    (float Z, float Y) a = outline[i], b = outline[(i + 1) % outline.Length];
                    AddFace((0f, a.Z - b.Z, b.Y - a.Y), (near(a.Z, a.Y), a.Y, a.Z), (far(a.Z, a.Y), a.Y, a.Z), (far(b.Z, b.Y), b.Y, b.Z), (near(b.Z, b.Y), b.Y, b.Z));
                }

                AddSide(far, side > 0f);
                AddSide(near, side < 0f);
            }

            void AddSide(Func<float, float, float> x, bool isRight)
            {
                int first = Positions.Count / 3;
                foreach ((float z, float y) in outline)
                {
                    Positions.Add(x(z, y));
                    Positions.Add(y);
                    Positions.Add(z);
                    Uvs.Add(z);
                    Uvs.Add(y);
                }

                for (int i = 0; i < ears.Count; i += 3)
                {
                    Triangles.Add(first + ears[i]);
                    Triangles.Add(first + ears[isRight ? i + 2 : i + 1]);
                    Triangles.Add(first + ears[isRight ? i + 1 : i + 2]);
                }
            }
        }

        /// <summary>Divides an outline, counterclockwise with z to the right, into triangles.</summary>
        private static List<int> CutEars((float Z, float Y)[] outline)
        {
            var left = new List<int>();
            var result = new List<int>();
            for (int i = 0; i < outline.Length; i++) left.Add(i);
            while (left.Count > 2)
            {
                int ear = -1;
                float widest = 0f;
                for (int i = 0; i < left.Count; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    float area = Cross(a, b, c);
                    if (area <= 1e-9f) continue;
                    bool isFree = true;
                    foreach (int other in left)
                    {
                        if (other == a || other == b || other == c) continue;
                        if (Cross(a, b, other) >= 0f && Cross(b, c, other) >= 0f && Cross(c, a, other) >= 0f) isFree = false;
                    }

                    // The one with the widest corner, or there would be long splinters.
                    float around = Length(a, b) + Length(b, c) + Length(c, a), shape = area / (around * around);
                    if (!isFree || shape <= widest) continue;
                    widest = shape;
                    ear = i;
                }

                // Only what lies on a line is left.
                if (ear < 0) break;
                result.Add(left[(ear + left.Count - 1) % left.Count]);
                result.Add(left[ear]);
                result.Add(left[(ear + 1) % left.Count]);
                left.RemoveAt(ear);
            }

            return result;

            float Cross(int a, int b, int c) => (outline[b].Z - outline[a].Z) * (outline[c].Y - outline[a].Y) - (outline[b].Y - outline[a].Y) * (outline[c].Z - outline[a].Z);

            float Length(int a, int b) => (float)Math.Sqrt((outline[a].Z - outline[b].Z) * (outline[a].Z - outline[b].Z) + (outline[a].Y - outline[b].Y) * (outline[a].Y - outline[b].Y));
        }

        /// <summary>Adds another shape right where it is.</summary>
        public void Append(MeshShape other)
        {
            int first = Positions.Count / 3;
            Positions.AddRange(other.Positions);
            Uvs.AddRange(other.Uvs);
            foreach (int corner in other.Triangles) Triangles.Add(first + corner);
        }

        /// <summary>Adds another shape at a place on the ground.</summary>
        /// <param name="isTurned">Whether what looked along z looks along x.</param>
        public void AddShape(MeshShape other, float x, float z, bool isTurned)
        {
            int first = Positions.Count / 3;
            for (int i = 0; i < other.Positions.Count; i += 3)
            {
                Positions.Add(x + (isTurned ? other.Positions[i + 2] : other.Positions[i]));
                Positions.Add(other.Positions[i + 1]);
                Positions.Add(z + (isTurned ? -other.Positions[i] : other.Positions[i + 2]));
            }

            Uvs.AddRange(other.Uvs);
            foreach (int corner in other.Triangles) Triangles.Add(first + corner);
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

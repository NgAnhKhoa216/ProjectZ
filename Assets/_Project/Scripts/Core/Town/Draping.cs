using System;
using System.Collections.Generic;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// Lays flat shapes over the hills. They are cut along the squares of the ground, so that they lie exactly on it and nothing
    /// flickers, and they are sorted into parts of the town, so that only the near ones are drawn.
    /// </summary>
    public static class Draping
    {
        private struct Corner
        {
            public float X, Y, Z, U, V;
        }

        public const int Parts = TownModel.NatureColumns * TownModel.NatureRows;

        /// <summary>The grass everywhere, also beyond the edge of the map, where nobody gets.</summary>
        public static TownModel.Model[] OfGrass(TownLayout layout)
        {
            const float cell = TownLayout.GroundCell, margin = 60f, far = 20f;
            var parts = new TownModel.Model[Parts];
            for (float z = -TownLand.HalfDepth; z < TownLand.HalfDepth; z += cell)
            {
                for (float x = -TownLand.HalfWidth; x < TownLand.HalfWidth;)
                {
                    // Level squares next to each other are one.
                    float wide = cell;
                    int part = PartAt(x + cell / 2f, z + cell / 2f);
                    while (wide < 20f && PartAt(x + wide + cell / 2f, z + cell / 2f) == part && x + wide < TownLand.HalfWidth && layout.IsLevel(x, x + wide + cell, z, z + cell)) wide += cell;
                    Add(part, x, z, wide, cell);
                    x += wide;
                }
            }

            // Beyond the edge the land goes on as high as it is there.
            for (float z = -TownLand.HalfDepth - margin; z < TownLand.HalfDepth + margin; z += far)
            {
                for (float x = -TownLand.HalfWidth - margin; x < TownLand.HalfWidth + margin; x += far)
                {
                    bool isInside = x >= -TownLand.HalfWidth && x < TownLand.HalfWidth && z >= -TownLand.HalfDepth && z < TownLand.HalfDepth;
                    if (isInside) continue;
                    for (float i = 0f; i < far; i += cell)
                    {
                        // In strips along the edge, which is the only direction in which the height changes.
                        bool isAside = x < -TownLand.HalfWidth || x >= TownLand.HalfWidth;
                        if (isAside) Add(PartAt(x, z + i), x, z + i, far, cell);
                        else Add(PartAt(x + i, z), x + i, z, cell, far);
                    }
                }
            }

            return parts;

            void Add(int part, float x, float z, float width, float depth)
            {
                MeshShape grass = (parts[part] ??= new TownModel.Model()).Of(Look.Grass);
                int first = grass.Positions.Count / 3;
                foreach ((float cornerX, float cornerZ) in new[] { (x, z), (x, z + depth), (x + width, z + depth), (x + width, z) })
                {
                    grass.Positions.Add(cornerX);
                    grass.Positions.Add(layout.GroundAt(cornerX, cornerZ));
                    grass.Positions.Add(cornerZ);
                    grass.Uvs.Add(cornerX);
                    grass.Uvs.Add(cornerZ);
                }

                // The same two halves as in GroundAt.
                foreach (int corner in new[] { 0, 1, 2, 0, 2, 3 }) grass.Triangles.Add(first + corner);
            }
        }

        /// <summary>The corners and triangles of the ground that somebody can stand on, for one part. Empty where there is none.</summary>
        public static MeshShape Walkable(TownLayout layout, int part)
        {
            const float cell = TownLayout.GroundCell, size = TownLand.HalfWidth * 2f / TownModel.NatureColumns;
            const int count = (int)(size / cell);
            float west = part % TownModel.NatureColumns * size - TownLand.HalfWidth, south = part / TownModel.NatureColumns * size - TownLand.HalfDepth;
            var shape = new MeshShape();
            for (int j = 0; j <= count; j++)
            {
                for (int i = 0; i <= count; i++)
                {
                    float x = west + i * cell, z = south + j * cell;
                    shape.Positions.Add(x);
                    shape.Positions.Add(layout.GroundAt(x, z));
                    shape.Positions.Add(z);
                }
            }

            for (int j = 0; j < count; j++)
            {
                for (int i = 0; i < count; i++)
                {
                    if (!TownLand.IsLand(TownLand.At(west + (i + 0.5f) * cell, south + (j + 0.5f) * cell))) continue;
                    int at = j * (count + 1) + i, above = at + count + 1;
                    foreach (int corner in new[] { at, above, above + 1, at, above + 1, at + 1 }) shape.Triangles.Add(corner);
                }
            }

            return shape;
        }

        /// <param name="flat">A model on level ground.</param>
        /// <param name="layout">Knows the hills.</param>
        /// <param name="into">Parts to add to. Empty ones are made.</param>
        public static void Lay(TownModel.Model flat, TownLayout layout, TownModel.Model[] into)
        {
            const float cell = TownLayout.GroundCell;
            var pieces = new List<List<Corner>>();
            var next = new List<List<Corner>>();
            foreach (KeyValuePair<Look, MeshShape> look in flat)
            {
                float[] places = look.Value.Positions.ToArray(), uvs = look.Value.Uvs.ToArray();
                int[] corners = look.Value.Triangles.ToArray();
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Corner a = CornerOf(places, uvs, corners[i]), b = CornerOf(places, uvs, corners[i + 1]), c = CornerOf(places, uvs, corners[i + 2]);
                    float west = Math.Min(a.X, Math.Min(b.X, c.X)), east = Math.Max(a.X, Math.Max(b.X, c.X)), south = Math.Min(a.Z, Math.Min(b.Z, c.Z)), north = Math.Max(a.Z, Math.Max(b.Z, c.Z));
                    pieces.Clear();
                    pieces.Add(new List<Corner> { a, b, c });
                    if (!layout.IsLevel(west, east, south, north))
                    {
                        for (float line = (float)Math.Floor(west / cell + 1f) * cell; line < east; line += cell) Cut(1f, 0f, line);
                        for (float line = (float)Math.Floor(south / cell + 1f) * cell; line < north; line += cell) Cut(0f, 1f, line);
                        for (float line = (float)Math.Floor((west - north) / cell + 1f) * cell; line < east - south; line += cell) Cut(1f, -1f, line);
                    }

                    foreach (List<Corner> piece in pieces) Add(look.Key, piece);
                }
            }

            void Cut(float alongX, float alongZ, float line)
            {
                const float thin = 0.0005f;
                next.Clear();
                foreach (List<Corner> piece in pieces)
                {
                    bool hasLow = false, hasHigh = false;
                    foreach (Corner corner in piece)
                    {
                        float away = corner.X * alongX + corner.Z * alongZ - line;
                        hasLow |= away < -thin;
                        hasHigh |= away > thin;
                    }

                    if (!hasLow || !hasHigh)
                    {
                        next.Add(piece);
                        continue;
                    }

                    var low = new List<Corner>();
                    var high = new List<Corner>();
                    for (int i = 0; i < piece.Count; i++)
                    {
                        Corner from = piece[i], to = piece[(i + 1) % piece.Count];
                        float before = from.X * alongX + from.Z * alongZ - line, after = to.X * alongX + to.Z * alongZ - line;
                        if (before <= 0f) low.Add(from);
                        if (before >= 0f) high.Add(from);
                        if (before * after >= 0f) continue;
                        float share = before / (before - after);
                        var middle = new Corner
                        {
                            X = from.X + (to.X - from.X) * share, Y = from.Y + (to.Y - from.Y) * share, Z = from.Z + (to.Z - from.Z) * share,
                            U = from.U + (to.U - from.U) * share, V = from.V + (to.V - from.V) * share
                        };
                        low.Add(middle);
                        high.Add(middle);
                    }

                    if (low.Count > 2) next.Add(low);
                    if (high.Count > 2) next.Add(high);
                }

                pieces.Clear();
                pieces.AddRange(next);
            }

            void Add(Look look, List<Corner> piece)
            {
                float x = 0f, z = 0f;
                foreach (Corner corner in piece)
                {
                    x += corner.X / piece.Count;
                    z += corner.Z / piece.Count;
                }

                MeshShape shape = (into[PartAt(x, z)] ??= new TownModel.Model()).Of(look);
                int first = shape.Positions.Count / 3;
                foreach (Corner corner in piece)
                {
                    shape.Positions.Add(corner.X);
                    shape.Positions.Add(corner.Y + layout.GroundAt(corner.X, corner.Z));
                    shape.Positions.Add(corner.Z);
                    shape.Uvs.Add(corner.U);
                    shape.Uvs.Add(corner.V);
                }

                for (int i = 2; i < piece.Count; i++)
                {
                    shape.Triangles.Add(first);
                    shape.Triangles.Add(first + i - 1);
                    shape.Triangles.Add(first + i);
                }
            }
        }

        private static Corner CornerOf(float[] places, float[] uvs, int corner) => new Corner
        {
            X = places[corner * 3], Y = places[corner * 3 + 1], Z = places[corner * 3 + 2], U = uvs[corner * 2], V = uvs[corner * 2 + 1]
        };

        private static int PartAt(float x, float z)
        {
            const float size = TownLand.HalfWidth * 2f / TownModel.NatureColumns;
            int column = Math.Max(0, Math.Min(TownModel.NatureColumns - 1, (int)((x + TownLand.HalfWidth) / size))), row = Math.Max(0, Math.Min(TownModel.NatureRows - 1, (int)((z + TownLand.HalfDepth) / size)));
            return row * TownModel.NatureColumns + column;
        }
    }
}

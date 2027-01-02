using System;
using System.Linq;

namespace ProjectZ.TownPlan
{
    /// <summary>The outline of a sloped roof.</summary>
    public enum RoofShape : byte
    {
        Gable,

        /// <summary>Slopes on all four sides.</summary>
        Hip,

        /// <summary>Steep below and flat above, as on a barn.</summary>
        Barn,

        /// <summary>The ridge is not in the middle.</summary>
        Saltbox,

        /// <summary>One slope only.</summary>
        Lean,

        /// <summary>A gable with a second, smaller one that looks to the street.</summary>
        Cross
    }

    /// <summary>How a roof looks, in the one byte that a block has for it.</summary>
    public readonly struct RoofStyle
    {
        private const int Shapes = 8, Fronts = 4;

        /// <param name="shape">Of a sloped one.</param>
        /// <param name="front">Of the building: 0 looks south, then west, north and east.</param>
        /// <param name="isTurned">The ridge goes the short way.</param>
        /// <param name="hasFalseFront">A flat one with a wall that stands higher than the roof at the street.</param>
        public RoofStyle(RoofShape shape, int front, bool isTurned = false, bool hasFalseFront = false)
        {
            Shape = shape;
            Front = front;
            IsTurned = isTurned;
            HasFalseFront = hasFalseFront;
        }

        public RoofShape Shape { get; }
        public int Front { get; }
        public bool IsTurned { get; }
        public bool HasFalseFront { get; }

        public byte Packed => (byte)((int)Shape + Front * Shapes + (IsTurned ? Shapes * Fronts : 0) + (HasFalseFront ? Shapes * Fronts * 2 : 0));

        public static RoofStyle Of(byte packed) =>
            new RoofStyle((RoofShape)(packed % Shapes), packed / Shapes % Fronts, (packed & (Shapes * Fronts)) != 0, (packed & (Shapes * Fronts * 2)) != 0);
    }

    /// <summary>Roofs of many shapes, chimneys, dormers, porches and awnings.</summary>
    public static class RoofModel
    {
        private const float Overhang = 0.35f;

        /// <summary>A sloped roof with everything that stands on it.</summary>
        internal static void AddSlopes(TownModel.Model model, Block roof, float bottom)
        {
            RoofStyle style = RoofStyle.Of(roof.Turn);
            bool alongX = roof.Width >= roof.Depth != style.IsTurned;
            float halfLength = (alongX ? roof.Width : roof.Depth) / 2f, half = (alongX ? roof.Depth : roof.Width) / 2f;
            int seed = SeedOf(roof);
            float rise = Math.Min(3.6f, half * (0.46f + 0.26f * MeshShape.Noise(seed)));
            // To which side of the ridge the street is.
            float toFront = alongX ? style.Front == 0 ? -1f : 1f : style.Front == 1 ? -1f : 1f;
            (float At, float Up)[] outline;
            switch (style.Shape)
            {
                case RoofShape.Hip:
                    AddHip();
                    AddChimney(0.12f, 0.24f);
                    return;
                case RoofShape.Barn:
                    outline = new[] { (-half, 0f), (-half * 0.66f, rise * 0.86f), (0f, rise * 1.25f), (half * 0.66f, rise * 0.86f), (half, 0f) };
                    break;
                case RoofShape.Saltbox:
                    outline = new[] { (-half, 0f), (half * 0.36f * toFront, rise * 1.1f), (half, 0f) };
                    break;
                case RoofShape.Lean:
                    outline = toFront < 0f ? new[] { (-half, 0f), (half, rise * 0.72f), (half, 0f) } : new[] { (-half, 0f), (-half, rise * 0.72f), (half, 0f) };
                    break;
                default:
                    outline = new[] { (-half, 0f), (0f, rise), (half, 0f) };
                    break;
            }

            AddRidge(model, roof.Look, roof.WallLook, roof.X, roof.Z, bottom, alongX, -halfLength, halfLength, outline, true);
            if (style.Shape == RoofShape.Lean) return;
            bool looksAlong = alongX == (style.Front % 2 == 0);
            if (style.Shape == RoofShape.Cross && looksAlong) AddSecond();
            else if (looksAlong && rise > 1.5f && MeshShape.Noise(seed + 5) < 0.6f) AddDormers();
            AddChimney(0.3f, 0.3f);

            float HeightAt(float across)
            {
                for (int i = 1; i < outline.Length; i++)
                {
                    if (across > outline[i].At) continue;
                    float size = outline[i].At - outline[i - 1].At;
                    return size < 0.001f ? outline[i].Up : outline[i - 1].Up + (outline[i].Up - outline[i - 1].Up) * (across - outline[i - 1].At) / size;
                }

                return 0f;
            }

            (float, float, float) At(float along, float y, float across) => alongX ? (roof.X + along, y, roof.Z + across) : (roof.X + across, y, roof.Z + along);

            void Box(Look look, float along, float low, float across, float length, float height, float deep) =>
                model.Of(look).AddBox(alongX ? roof.X + along : roof.X + across, low, alongX ? roof.Z + across : roof.Z + along, alongX ? length : deep, height, alongX ? deep : length);

            void AddHip()
            {
                float end = halfLength + Overhang, edge = half + Overhang, ridge = Math.Max(0f, halfLength - half * 0.92f), eave = bottom - rise * Overhang / half;
                MeshShape cover = model.Of(roof.Look);
                foreach (float side in new[] { -1f, 1f })
                {
                    var slope = new[] { At(-ridge, bottom + rise, 0f), At(ridge, bottom + rise, 0f), At(end, eave, side * edge), At(-end, eave, side * edge) };
                    var small = new[] { At(side * ridge, bottom + rise, 0f), At(side * end, eave, -edge), At(side * end, eave, edge) };
                    Both(cover, alongX ? (0f, half, side * rise) : (side * rise, half, 0f), slope);
                    Both(cover, alongX ? (side * rise, half, 0f) : (0f, half, side * rise), small);
                }
            }

            void AddSecond()
            {
                float width = Math.Min(4.6f, halfLength * 0.9f), low = width * 0.5f * 0.8f;
                if (low > rise * 0.92f) low = rise * 0.92f;
                float along = (MeshShape.Noise(seed + 9) < 0.5f ? -1f : 1f) * (halfLength - width / 2f - 0.5f);
                // From inside of the large roof out to the street.
                float from = toFront * half * 0.1f, to = toFront * (half + 0.02f);
                (float x, float _, float z) = At(along, 0f, 0f);
                var small = new[] { (-width / 2f, 0f), (0f, low), (width / 2f, 0f) };
                AddRidge(model, roof.Look, roof.WallLook, x, z, bottom, !alongX, Math.Min(from, to), Math.Max(from, to), small, false);
                Box(Look.Trim, along, bottom + low * 0.2f, toFront * (half + 0.03f), 0.9f, low * 0.42f, 0.06f);
                Box(Look.Glass, along, bottom + low * 0.2f + 0.07f, toFront * (half + 0.05f), 0.76f, low * 0.42f - 0.14f, 0.06f);
            }

            void AddDormers()
            {
                const float width = 1.5f, height = 0.95f;
                int count = halfLength > 6.5f ? 3 : 2;
                float across = toFront * half * 0.6f, low = HeightAt(across);
                // Where the roof is as high as the top of it.
                float deep = half * 0.55f;
                for (int i = 0; i < count; i++)
                {
                    float along = (i - (count - 1) / 2f) * halfLength * 1.15f / count * 1.25f;
                    Box(roof.WallLook, along, bottom + low - 0.1f, across - toFront * deep / 2f, width, height, deep);
                    Box(roof.Look, along, bottom + low - 0.1f + height, across - toFront * (deep / 2f - 0.12f), width + 0.3f, 0.1f, deep + 0.24f);
                    Box(Look.Trim, along, bottom + low + 0.08f, across + toFront * 0.02f, 1f, 0.66f, 0.06f);
                    Box(Look.Glass, along, bottom + low + 0.14f, across + toFront * 0.04f, 0.86f, 0.54f, 0.06f);
                }
            }

            void AddChimney(float aside, float back)
            {
                if (half * halfLength < 14f || MeshShape.Noise(seed + 3) > 0.72f) return;
                float along = (MeshShape.Noise(seed + 4) < 0.5f ? -1f : 1f) * halfLength * (style.Shape == RoofShape.Hip ? aside : 0.35f + aside), across = -toFront * half * back;
                Look brick = roof.WallLook == Look.BrickRed ? Look.BrickDark : MeshShape.Noise(seed + 6) < 0.5f ? Look.BrickRed : Look.Stone;
                float top = bottom + rise * (style.Shape == RoofShape.Barn ? 1.25f : 1.1f) + 0.5f;
                Box(brick, along, bottom + 0.1f, across, 0.85f, top - bottom, 0.7f);
                Box(Look.Concrete, along, top + 0.1f, across, 1f, 0.12f, 0.85f);
                Box(Look.Rubber, along, top + 0.22f, across, 0.5f, 0.03f, 0.35f);
            }
        }

        /// <summary>What a flat roof has at the street: a wall that is higher than the roof, with a ledge on it.</summary>
        internal static void AddFront(TownModel.Model model, Block roof, float top)
        {
            RoofStyle style = RoofStyle.Of(roof.Turn);
            if (roof.IsGable || !style.HasFalseFront) return;
            int seed = SeedOf(roof);
            bool alongX = style.Front % 2 == 0;
            float length = alongX ? roof.Width : roof.Depth, side = style.Front == 0 || style.Front == 1 ? -1f : 1f, away = side * ((alongX ? roof.Depth : roof.Width) / 2f - 0.14f);
            float height = 0.55f + 0.5f * MeshShape.Noise(seed);
            Look wall = roof.WallLook == Look.None ? Look.Concrete : roof.WallLook;
            Piece(wall, 0f, 0.13f, length, height, 0.26f);
            Piece(Look.Trim, 0f, 0.13f + height, length + 0.1f, 0.12f, 0.42f);
            int kind = seed % 4;
            if (kind == 1)
            {
                // Higher in the middle, in two steps.
                Piece(wall, 0f, 0.13f + height, length * 0.5f, 0.45f, 0.26f);
                Piece(Look.Trim, 0f, 0.58f + height, length * 0.5f + 0.1f, 0.12f, 0.42f);
            }
            else if (kind == 2)
            {
                foreach (float end in new[] { -1f, 1f })
                {
                    Piece(wall, end * (length / 2f - 0.4f), 0.13f + height, 0.7f, 0.4f, 0.34f);
                    Piece(Look.Trim, end * (length / 2f - 0.4f), 0.53f + height, 0.84f, 0.1f, 0.48f);
                }
            }

            void Piece(Look look, float along, float low, float size, float high, float deep) =>
                model.Of(look).AddBox(roof.X + (alongX ? along : away), top + low, roof.Z + (alongX ? away : along), alongX ? size : deep, high, alongX ? deep : size);
        }

        /// <summary>A small roof over a door, or an awning in two colours.</summary>
        /// <param name="roof">Its height is where the lower edge is.</param>
        public static TownModel.Model OfPorch(Block roof)
        {
            const float rise = 0.42f;
            var model = new TownModel.Model();
            int front = RoofStyle.Of(roof.Turn).Front;
            bool alongX = front % 2 == 0, isAwning = roof.WallLook == Look.None;
            float outward = front == 0 || front == 1 ? -1f : 1f, half = (alongX ? roof.Depth : roof.Width) / 2f, length = alongX ? roof.Width : roof.Depth;
            int stripes = isAwning ? Math.Max(3, (int)(length / 0.45f) | 1) : 1;
            for (int i = 0; i < stripes; i++)
            {
                float from = -length / 2f + length * i / stripes, to = from + length / stripes;
                Look look = i % 2 == 0 ? roof.Look : Look.Trim;
                var slope = new[] { At(from, roof.Height + rise, -outward * half), At(to, roof.Height + rise, -outward * half), At(to, roof.Height, outward * half), At(from, roof.Height, outward * half) };
                Both(model.Of(look), alongX ? (0f, half * 2f, outward * rise) : (outward * rise, half * 2f, 0f), slope);
                if (isAwning) Piece(look, (from + to) / 2f, roof.Height - 0.2f, outward * half, length / stripes, 0.2f, 0.02f);
            }

            return model;

            (float, float, float) At(float along, float y, float across) => alongX ? (roof.X + along, y, roof.Z + across) : (roof.X + across, y, roof.Z + along);

            void Piece(Look look, float along, float low, float across, float size, float high, float deep) =>
                model.Of(look).AddBox(roof.X + (alongX ? along : across), low, roof.Z + (alongX ? across : along), alongX ? size : deep, high, alongX ? deep : size);
        }

        /// <summary>The floor, posts and rails below a porch. Empty for an awning.</summary>
        public static TownModel.Model OfPorchFloor(Block roof)
        {
            const float post = 0.13f;
            var model = new TownModel.Model();
            if (roof.WallLook == Look.None) return model;
            int front = RoofStyle.Of(roof.Turn).Front;
            bool alongX = front % 2 == 0;
            float outward = front == 0 || front == 1 ? -1f : 1f, half = (alongX ? roof.Depth : roof.Width) / 2f, length = alongX ? roof.Width : roof.Depth;
            Piece(Look.Trim, 0f, roof.Height - 0.14f, outward * (half - post), length - 0.1f, 0.14f, 0.1f);
            Piece(roof.WallLook, 0f, 0.02f, 0f, length, 0.07f, half * 2f);
            int posts = length > 5.5f ? 4 : 2;
            for (int i = 0; i < posts; i++) Piece(Look.Trim, (i / (posts - 1f) - 0.5f) * (length - 0.3f), 0.09f, outward * (half - post), post, roof.Height - 0.2f, post);
            // A rail on both sides of the way to the door.
            float rail = (length - 2.6f) / 2f;
            if (rail > 0.8f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float middle = side * (1.3f + rail / 2f);
                    Piece(Look.Trim, middle, 0.85f, outward * (half - post), rail, 0.07f, 0.09f);
                    for (int i = 0; i < (int)(rail / 0.3f); i++) Piece(Look.Trim, middle - rail / 2f + 0.15f + i * 0.3f, 0.09f, outward * (half - post), 0.05f, 0.77f, 0.05f);
                }
            }

            return model;

            void Piece(Look look, float along, float low, float across, float size, float high, float deep) =>
                model.Of(look).AddBox(roof.X + (alongX ? along : across), low, roof.Z + (alongX ? across : along), alongX ? size : deep, high, alongX ? deep : size);
        }

        /// <summary>A roof with the same outline everywhere along its ridge, and a wall at each end.</summary>
        private static void AddRidge(TownModel.Model model, Look look, Look wall, float x, float z, float bottom, bool alongX, float from, float to, (float At, float Up)[] outline, bool hasBothEnds)
        {
            MeshShape cover = model.Of(look);
            float low = from - (hasBothEnds || from < 0f ? Overhang : 0f), high = to + (hasBothEnds || to > 0f ? Overhang : 0f);
            for (int i = 1; i < outline.Length; i++)
            {
                (float At, float Up) a = outline[i - 1], b = outline[i];
                float run = b.At - a.At, up = b.Up - a.Up;
                if (run < 0.001f)
                {
                    // The high side of a roof with one slope is a wall.
                    model.Of(wall).AddFace(alongX ? (0f, 0f, a.At) : (a.At, 0f, 0f), At(from, bottom, a.At), At(to, bottom, a.At), At(to, bottom + Math.Max(a.Up, b.Up), a.At), At(from, bottom + Math.Max(a.Up, b.Up), a.At));
                    continue;
                }

                // The eaves go on a little further down, and a single slope also further up.
                if (i == 1) a = (a.At - Overhang, a.Up - up / run * Overhang);
                if (i == outline.Length - 1) b = (b.At + Overhang, b.Up + up / run * Overhang);
                else if (outline[i + 1].At - outline[i].At < 0.001f) b = (b.At + Overhang, b.Up + up / run * Overhang);
                if (i == 2 && outline[1].At - outline[0].At < 0.001f) a = (a.At - Overhang, a.Up - up / run * Overhang);
                Both(cover, alongX ? (0f, run, -up) : (-up, run, 0f), At(low, bottom + a.Up, a.At), At(high, bottom + a.Up, a.At), At(high, bottom + b.Up, b.At), At(low, bottom + b.Up, b.At));
            }

            foreach (float end in new[] { from, to })
            {
                float side = end == from ? -1f : 1f;
                if (!hasBothEnds && end * side < 0.5f) continue;
                model.Of(wall).AddFace(alongX ? (side, 0f, 0f) : (0f, 0f, side), outline.Select(one => At(end, bottom + one.Up, one.At)).ToArray());
            }

            (float, float, float) At(float along, float y, float across) => alongX ? (x + along, y, z + across) : (x + across, y, z + along);
        }

        /// <summary>A thin sheet that is seen from both sides.</summary>
        private static void Both(MeshShape shape, (float X, float Y, float Z) up, params (float X, float Y, float Z)[] corners)
        {
            shape.AddFace(up, corners);
            shape.AddFace((-up.X, -up.Y, -up.Z), corners);
        }

        private static int SeedOf(in Block roof) => (int)Math.Abs(roof.X * 17f + roof.Z * 31f) + 3;
    }
}

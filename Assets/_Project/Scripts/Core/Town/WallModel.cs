using System;

namespace ProjectZ.TownPlan
{
    public enum WallTrim : byte
    {
        None,

        /// <summary>Light boards at the edges and below the roof.</summary>
        Boards,

        /// <summary>Dark beams, with light plaster between them.</summary>
        Timber,

        /// <summary>A base of stones.</summary>
        Stone
    }

    /// <summary>What the outside of a wall has on it, in the one byte that a block has for it.</summary>
    public readonly struct WallStyle
    {
        private const int Trims = 4, Colours = 8;

        /// <param name="trim">On the wall itself.</param>
        /// <param name="shutters">0 for none, otherwise a colour from 1 to 7.</param>
        /// <param name="hasFlowers">Boxes below the windows.</param>
        public WallStyle(WallTrim trim, int shutters, bool hasFlowers, bool isOutsideLow = false)
        {
            Trim = trim;
            Shutters = shutters;
            HasFlowers = hasFlowers;
            IsOutsideLow = isOutsideLow;
        }

        public WallTrim Trim { get; }
        public int Shutters { get; }
        public bool HasFlowers { get; }

        /// <summary>The street is in the south or west of this wall, and not in the north or east.</summary>
        public bool IsOutsideLow { get; }

        public byte Packed => (byte)((int)Trim + Shutters * Trims + (HasFlowers ? Trims * Colours : 0) + (IsOutsideLow ? Trims * Colours * 2 : 0));

        public WallStyle Facing(bool isLow) => new WallStyle(Trim, Shutters, HasFlowers, isLow);

        public static WallStyle Of(byte packed) =>
            new WallStyle((WallTrim)(packed % Trims), packed / Trims % Colours, (packed & (Trims * Colours)) != 0, (packed & (Trims * Colours * 2)) != 0);
    }

    internal static class WallModel
    {
        private static readonly Look[] ShutterLooks = { Look.Trim, Look.CarBlue, Look.CarRed, Look.ShinglesGreen, Look.DarkMetal, Look.Logs, Look.SidingYellow };

        /// <summary>On a piece of wall without an opening.</summary>
        internal static void AddTrim(TownModel.Model model, Block wall, bool alongX, float length)
        {
            WallStyle style = WallStyle.Of(wall.Turn);
            if (style.Trim == WallTrim.None || length < 0.4f) return;
            float side = style.IsOutsideLow ? -1f : 1f, face = side * (alongX ? wall.Depth : wall.Width) / 2f;
            if (style.Trim == WallTrim.Stone)
            {
                if (wall.Bottom < 0.1f) Piece(Look.Stone, 0f, 0f, length, 0.62f, 0.09f);
                if (wall.Bottom < 0.1f) Piece(Look.Concrete, 0f, 0.62f, length, 0.06f, 0.13f);
                return;
            }

            bool isTimber = style.Trim == WallTrim.Timber;
            Look look = isTimber ? Look.Bark : Look.Trim;
            float wide = isTimber ? 0.17f : 0.14f, thick = isTimber ? 0.05f : 0.04f;
            Piece(look, 0f, wall.Height - wide, length, wide, thick);
            Piece(look, 0f, 0f, length, wide, thick);
            if (isTimber) Piece(look, 0f, wall.Height * 0.46f, length, wide * 0.8f, thick - 0.01f);
            int parts = isTimber ? Math.Max(1, (int)Math.Round(length / 1.15f)) : 1;
            for (int i = 0; i <= parts; i++) Piece(look, (i / (float)parts - 0.5f) * (length - wide), wide, wide, wall.Height - wide * 2f, thick + 0.01f);

            void Piece(Look piece, float along, float low, float size, float high, float deep) =>
                model.Of(piece).AddBox(wall.X + (alongX ? along : face + side * deep / 2f), wall.Bottom + low, wall.Z + (alongX ? face + side * deep / 2f : along), alongX ? size : deep, high, alongX ? deep : size);
        }

        /// <summary>Beside a window, and the flowers below it.</summary>
        internal static void AddShutters(TownModel.Model model, Block sill, bool alongX, float length, float low, float high)
        {
            WallStyle style = WallStyle.Of(sill.Turn);
            float side = style.IsOutsideLow ? -1f : 1f, face = side * (alongX ? sill.Depth : sill.Width) / 2f;
            if (style.Trim == WallTrim.Stone && sill.Bottom < 0.1f) Piece(Look.Stone, 0f, 0f, length, 0.62f, 0.09f);
            if (style.Shutters > 0)
            {
                const float wide = 0.46f;
                foreach (float end in new[] { -1f, 1f })
                {
                    float along = end * (length / 2f + 0.1f + wide / 2f);
                    Piece(ShutterLooks[style.Shutters - 1], along, low, wide, high - low - 0.1f, 0.1f);
                    for (int i = 0; i < 2; i++) Piece(ShutterLooks[style.Shutters - 1], along, low + 0.1f + i * (high - low) * 0.46f, wide - 0.12f, (high - low) * 0.38f, 0.125f);
                }
            }

            if (!style.HasFlowers) return;
            Piece(Look.Logs, 0f, low - 0.3f, length * 0.86f, 0.2f, 0.3f);
            for (int i = 0; i < 7; i++) Piece(i % 3 == 1 ? Look.Leaves : i % 2 == 0 ? Look.Hydrant : Look.Flower, (i - 3) * length * 0.115f, low - 0.1f, 0.17f, 0.12f + 0.05f * (i % 3), 0.2f);

            void Piece(Look piece, float along, float bottom, float size, float height, float deep) =>
                model.Of(piece).AddBox(sill.X + (alongX ? along : face + side * deep / 2f), sill.Bottom < 0.1f || bottom > sill.Bottom ? bottom : sill.Bottom + bottom, sill.Z + (alongX ? face + side * deep / 2f : along), alongX ? size : deep, height, alongX ? deep : size);
        }
    }
}

using System;

namespace ProjectZ.TownPlan
{
    /// <summary>What the doors and windows of a building look like.</summary>
    public enum OpeningStyle : byte
    {
        Home,
        Shop,
        School,
        Steel,
        Barn,

        /// <summary>A gate that is rolled up, in front of halls.</summary>
        Gate,

        /// <summary>A light one between two rooms.</summary>
        Room
    }

    /// <summary>Leaves of doors and the glass of windows, for every kind of building.</summary>
    public static class OpeningModel
    {
        private static readonly float[] Two = { -1f, 1f };

        internal static OpeningStyle StyleOf(Place place)
        {
            switch (place)
            {
                case Place.Market:
                case Place.Clinic:
                case Place.GasStation:
                case Place.Diner:
                case Place.Garage: return OpeningStyle.Shop;
                case Place.School:
                case Place.Hospital:
                case Place.Police: return OpeningStyle.School;
                case Place.Military:
                case Place.Checkpoint:
                case Place.Warehouse:
                case Place.Factory: return OpeningStyle.Steel;
                case Place.Farm:
                case Place.Camp:
                case Place.Church: return OpeningStyle.Barn;
                default: return OpeningStyle.Home;
            }
        }

        /// <summary>One leaf, from its hinge at 0 along x to its free edge. Its middle is at z = 0.</summary>
        /// <param name="style">Of the building.</param>
        /// <param name="width">Of the leaf.</param>
        /// <param name="height">From the floor.</param>
        /// <param name="seed">Not every home has the same colour.</param>
        public static TownModel.Model OfLeaf(OpeningStyle style, float width, float height, int seed)
        {
            var model = new TownModel.Model();
            float middle = width / 2f;
            switch (style)
            {
                case OpeningStyle.Home:
                    Look paint = new[] { Look.BarnRed, Look.SidingGreen, Look.Planks, Look.SidingBlue, Look.SidingWhite }[Math.Abs(seed) % 5];
                    P(paint, middle, 0f, 0f, width, height, 0.06f);
                    foreach (float side in Two)
                    {
                        foreach (float x in new[] { 0.28f, 0.72f })
                        {
                            P(Look.Bark, x * width, 0.18f, side * 0.032f, width * 0.34f, 0.72f, 0.012f);
                            P(Look.Bark, x * width, 1.08f, side * 0.032f, width * 0.34f, height - 1.5f, 0.012f);
                        }

                        P(Look.WindowGlass, middle, height - 0.34f, side * 0.032f, width * 0.66f, 0.2f, 0.01f);
                        Knob(Look.LeavesGold, side);
                    }

                    break;

                case OpeningStyle.Room:
                    Look wood = Math.Abs(seed) % 3 == 0 ? Look.Planks : Math.Abs(seed) % 3 == 1 ? Look.Trim : Look.Bark;
                    P(wood, middle, 0f, 0f, width, height, 0.045f);
                    foreach (float side in Two)
                    {
                        P(Look.Plaster, middle, 0.2f, side * 0.024f, width * 0.68f, 0.72f, 0.01f);
                        P(Look.Plaster, middle, 1.12f, side * 0.024f, width * 0.68f, height - 1.34f, 0.01f);
                        Knob(Look.MetalSheet, side);
                    }

                    break;

                case OpeningStyle.Shop:
                    // Glass in a metal frame, with a bar to push and a card that says open.
                    Frame(Look.MetalSheet, 0.1f, 0.06f);
                    P(Look.WindowGlass, middle, 0.16f, 0f, width - 0.19f, height - 0.25f, 0.02f);
                    foreach (float side in Two)
                    {
                        P(Look.DarkMetal, middle, 1.02f, side * 0.07f, width * 0.74f, 0.05f, 0.04f);
                        foreach (float x in new[] { 0.16f, 0.84f }) P(Look.DarkMetal, x * width, 1.02f, side * 0.04f, 0.04f, 0.05f, 0.05f);
                    }

                    P(Look.CarRed, middle, 1.45f, -0.018f, 0.34f, 0.18f, 0.012f);
                    P(Look.Trim, middle, 1.52f, -0.026f, 0.24f, 0.04f, 0.008f);
                    break;

                case OpeningStyle.School:
                    Look steel = Math.Abs(seed) % 2 == 0 ? Look.CarBlue : Look.SidingGreen;
                    P(steel, middle, 0f, 0f, width, 1.25f, 0.06f);
                    P(steel, middle, 1.95f, 0f, width, height - 1.95f, 0.06f);
                    P(steel, width * 0.14f, 1.25f, 0f, width * 0.28f, 0.7f, 0.06f);
                    P(steel, width * 0.86f, 1.25f, 0f, width * 0.28f, 0.7f, 0.06f);
                    P(Look.WindowGlass, middle, 1.25f, 0f, width * 0.44f, 0.7f, 0.018f);
                    // Wire in the glass.
                    for (int i = 1; i < 4; i++) P(Look.DarkMetal, width * (0.28f + 0.11f * i), 1.25f, 0f, 0.008f, 0.7f, 0.024f);
                    for (int i = 1; i < 5; i++) P(Look.DarkMetal, middle, 1.25f + 0.14f * i, 0f, width * 0.44f, 0.008f, 0.023f);
                    foreach (float side in Two)
                    {
                        P(Look.MetalSheet, middle, 0.04f, side * 0.034f, width - 0.08f, 0.26f, 0.01f);
                        P(Look.MetalSheet, middle, 0.98f, side * 0.06f, width * 0.78f, 0.06f, 0.05f);
                    }

                    break;

                case OpeningStyle.Steel:
                    P(Look.ArmyGreen, middle, 0f, 0f, width, height, 0.09f);
                    foreach (float side in Two)
                    {
                        foreach (float y in new[] { 0.12f, height * 0.5f - 0.05f, height - 0.22f }) P(Look.DarkMetal, middle, y, side * 0.052f, width - 0.04f, 0.1f, 0.025f);
                        foreach (float x in new[] { 0.09f, 0.91f }) for (int i = 0; i < 5; i++) P(Look.MetalSheet, x * width, 0.3f + i * (height - 0.6f) / 4f, side * 0.05f, 0.04f, 0.04f, 0.02f);
                        P(Look.Rubber, middle, 1.56f, side * 0.049f, 0.34f, 0.09f, 0.014f);
                        for (int i = 0; i < 4; i++) P(i % 2 == 0 ? Look.RoadLine : Look.Rubber, width * (0.2f + 0.2f * i), 0.42f, side * 0.049f, width * 0.2f, 0.12f, 0.012f);
                        P(Look.MetalSheet, width - 0.16f, 0.9f, side * 0.09f, 0.05f, 0.34f, 0.05f);
                    }

                    break;

                case OpeningStyle.Barn:
                    int boards = Math.Max(3, (int)(width / 0.17f));
                    for (int i = 0; i < boards; i++) P(i % 3 == 1 ? Look.Bark : Look.Planks, (i + 0.5f) * width / boards, 0.02f * (i % 2), 0f, width / boards - 0.012f, height - 0.03f * (i % 3), 0.05f);
                    foreach (float side in Two)
                    {
                        foreach (float y in new[] { 0.3f, height - 0.45f }) P(Look.Bark, middle, y, side * 0.036f, width - 0.06f, 0.14f, 0.025f);
                        Brace(side);
                        P(Look.DarkMetal, width - 0.12f, 0.95f, side * 0.05f, 0.04f, 0.26f, 0.05f);
                    }

                    break;

                default:
                    int strips = (int)(height / 0.2f);
                    for (int i = 0; i < strips; i++)
                    {
                        P(i % 2 == 0 ? Look.MetalSheet : Look.SidingWhite, middle, i * height / strips, 0f, width, height / strips - 0.012f, i % 2 == 0 ? 0.07f : 0.055f);
                    }

                    foreach (float side in Two)
                    {
                        P(Look.RoadLine, middle, 0.02f, side * 0.04f, width - 0.05f, 0.1f, 0.012f);
                        P(Look.DarkMetal, width * 0.8f, 0.5f, side * 0.06f, 0.26f, 0.05f, 0.05f);
                    }

                    break;
            }

            return model;

            void P(Look look, float x, float y, float z, float wide, float high, float deep) => model.Of(look).AddBox(x, y, z, wide, high, deep);

            void Frame(Look look, float thick, float deep)
            {
                foreach (float x in new[] { thick / 2f, width - thick / 2f }) P(look, x, 0f, 0f, thick, height, deep);
                P(look, middle, 0f, 0f, width - thick * 2f, 0.16f, deep);
                P(look, middle, height - thick, 0f, width - thick * 2f, thick, deep);
            }

            void Knob(Look look, float side) => P(look, width - 0.1f, 0.96f, side * 0.06f, 0.07f, 0.07f, 0.07f);

            void Brace(float side)
            {
                const float thin = 0.07f;
                float z = side * 0.05f, low = 0.44f, high = height - 0.45f;
                model.Of(Look.Bark).AddFace((0f, 0f, side), (0.05f, low, z), (0.05f + thin * 2f, low, z), (width - 0.05f, high, z), (width - 0.05f - thin * 2f, high, z));
            }
        }

        /// <summary>Glass with bars that break with it. Its middle is at 0, 0, 0, and it runs along x.</summary>
        public static TownModel.Model OfPane(OpeningStyle style, float width)
        {
            const float height = TownLayout.PaneHeight, low = -height / 2f;
            var model = new TownModel.Model();
            model.Of(Look.WindowGlass).AddBox(0f, low, 0f, width - 0.1f, height, 0.03f);
            switch (style)
            {
                case OpeningStyle.Shop:
                    // One large pane with a strip of colour below.
                    Bar(Look.MetalSheet, 0f, low, width - 0.1f, 0.08f, 0.07f);
                    Bar(Look.CarRed, 0f, low + 0.12f, width - 0.12f, 0.14f, 0.036f);
                    Bar(Look.Trim, -width * 0.24f, low + 0.62f, 0.5f, 0.34f, 0.036f);
                    break;

                case OpeningStyle.School:
                    Bars(Look.Trim, 4, 3, 0.045f);
                    break;

                case OpeningStyle.Steel:
                    // Small panes between dark iron, and one of them painted over.
                    Bars(Look.DarkMetal, 5, 4, 0.05f);
                    Bar(Look.ArmyGreen, -width * 0.3f, low + height * 0.5f, width * 0.17f, height * 0.22f, 0.04f);
                    break;

                case OpeningStyle.Barn:
                    Bars(Look.Bark, 2, 2, 0.09f);
                    break;

                default:
                    Bars(Look.Trim, 2, 2, 0.06f);
                    // Curtains behind it.
                    foreach (float side in Two) Bar(Look.Plaster, side * width * 0.37f, low + 0.06f, width * 0.2f, height - 0.1f, 0.05f);
                    break;
            }

            return model;

            void Bar(Look look, float x, float y, float wide, float high, float deep) => model.Of(look).AddBox(x, y, 0f, wide, high, deep);

            void Bars(Look look, int columns, int rows, float thick)
            {
                for (int i = 1; i < columns; i++) Bar(look, (i / (float)columns - 0.5f) * width, low, thick, height, 0.06f);
                for (int i = 1; i < rows; i++) Bar(look, 0f, low + height * i / rows - thick / 2f, width - 0.1f, thick, 0.064f);
            }
        }
    }
}

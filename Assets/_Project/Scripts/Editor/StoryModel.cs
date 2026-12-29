namespace ProjectZ.Editor
{
    /// <summary>The things of Story mode as shapes around their own middle on the ground.</summary>
    public static class StoryModel
    {
        /// <summary>A car battery, an antenna, a circuit board and radio tubes.</summary>
        public static TownModel.Model OfPart(int part)
        {
            var model = new TownModel.Model();
            switch (part)
            {
                case 0:
                    model.Of(Look.Rubber).AddBox(0f, 0f, 0f, 0.42f, 0.28f, 0.24f);
                    model.Of(Look.CarBlue).AddBox(0f, 0.28f, 0f, 0.43f, 0.04f, 0.25f);
                    model.Of(Look.Hydrant).AddCylinder(-0.13f, 0.35f, 0f, 0.035f, 0.07f, 1);
                    model.Of(Look.Trim).AddCylinder(0.13f, 0.35f, 0f, 0.035f, 0.07f, 1);
                    break;
                case 1:
                    model.Of(Look.DarkMetal).AddBox(0f, 0f, 0f, 0.34f, 0.08f, 0.34f, (0.08f, 0.08f));
                    model.Of(Look.Trim).AddCylinder(0f, 0.75f, 0f, 0.022f, 1.35f, 1, 6);
                    for (int i = 0; i < 4; i++) model.Of(Look.Trim).AddBox(0f, 0.65f + i * 0.2f, 0f, 0.62f - i * 0.12f, 0.025f, 0.025f);
                    break;
                case 2:
                    model.Of(Look.ArmyGreen).AddBox(0f, 0.05f, 0f, 0.5f, 0.03f, 0.36f);
                    for (int i = 0; i < 6; i++)
                    {
                        model.Of(i % 2 == 0 ? Look.Rubber : Look.Goods).AddBox(-0.16f + i % 3 * 0.16f, 0.08f, i / 3 * 0.16f - 0.08f, 0.09f, 0.04f, 0.09f);
                    }

                    break;
                default:
                    model.Of(Look.Cardboard).AddBox(0f, 0f, 0f, 0.44f, 0.14f, 0.3f);
                    for (int i = 0; i < 3; i++)
                    {
                        model.Of(Look.Trim).AddCylinder(-0.13f + i * 0.13f, 0.22f, 0f, 0.045f, 0.18f, 1);
                        model.Of(Look.Hydrant).AddCylinder(-0.13f + i * 0.13f, 0.15f, 0f, 0.05f, 0.04f, 1);
                    }

                    break;
            }

            return model;
        }

        /// <summary>A big radio on a table. Its front looks south.</summary>
        public static TownModel.Model OfRadio()
        {
            var model = new TownModel.Model();
            model.Of(Look.Planks).AddBox(0f, 0.72f, 0f, 1.7f, 0.07f, 0.75f);
            foreach (float x in new[] { -0.78f, 0.78f })
            {
                foreach (float z in new[] { -0.32f, 0.32f }) model.Of(Look.Bark).AddBox(x, 0f, z, 0.08f, 0.72f, 0.08f);
            }

            model.Of(Look.MetalSheet).AddBox(-0.2f, 0.79f, 0.05f, 1f, 0.5f, 0.5f);
            model.Of(Look.DarkMetal).AddBox(-0.2f, 0.83f, -0.205f, 0.92f, 0.42f, 0.02f);
            model.Of(Look.RoadLine).AddBox(-0.38f, 1.02f, -0.22f, 0.42f, 0.14f, 0.02f);
            for (int i = 0; i < 4; i++) model.Of(Look.Trim).AddCylinder(-0.55f + i * 0.13f, 0.91f, -0.225f, 0.04f, 0.04f, 2);
            model.Of(Look.Rubber).AddCylinder(0.12f, 1.02f, -0.22f, 0.13f, 0.02f, 2, 12);
            model.Of(Look.Rubber).AddBox(0.6f, 0.79f, -0.08f, 0.16f, 0.05f, 0.16f);
            model.Of(Look.DarkMetal).AddCylinder(0.6f, 0.95f, -0.08f, 0.02f, 0.26f, 1, 6);
            model.Of(Look.DarkMetal).AddBox(0.6f, 1.06f, -0.1f, 0.07f, 0.12f, 0.09f);
            return model;
        }

        /// <summary>A white H in a circle.</summary>
        public static TownModel.Model OfLandingPlace()
        {
            const float y = 0.045f;
            const int pieces = 24;
            var model = new TownModel.Model();
            MeshShape paint = model.Of(Look.Trim);
            for (int i = 0; i < pieces; i++)
            {
                double from = i * 2.0 * System.Math.PI / pieces, to = (i + 0.7) * 2.0 * System.Math.PI / pieces;
                paint.AddFace((0f, 1f, 0f), At(from, 3.6f), At(to, 3.6f), At(to, 3.25f), At(from, 3.25f));
            }

            foreach (float side in new[] { -1f, 1f }) paint.AddFlat(side * 1.1f, y, 0f, 0.4f, 3f);
            paint.AddFlat(0f, y, 0f, 1.8f, 0.4f);
            return model;

            (float, float, float) At(double angle, float radius) =>
                ((float)System.Math.Sin(angle) * radius, y, (float)System.Math.Cos(angle) * radius);
        }

        /// <summary>A transport helicopter that looks north, without its rotors.</summary>
        public static TownModel.Model OfHelicopter()
        {
            var model = new TownModel.Model();
            MeshShape hull = model.Of(Look.ArmyGreen);
            hull.AddBox(0f, 0.55f, 0f, 2f, 1.75f, 4.2f, (0.22f, 0.25f));
            hull.AddBox(0f, 0.6f, 2.55f, 1.7f, 0.75f, 1.3f, (0.2f, 0.12f));
            model.Of(Look.Glass).AddBox(0f, 1.35f, 2.35f, 1.6f, 0.78f, 1.1f, (0.25f, 0.42f));
            // Doors with windows on both sides.
            model.Of(Look.DarkMetal).AddBox(0f, 0.75f, -0.1f, 2.06f, 1.2f, 1.5f, (0.14f, 0f));
            model.Of(Look.Glass).AddBox(0f, 1.3f, -0.1f, 2.02f, 0.5f, 1.1f, (0.06f, 0f));
            hull.AddBox(0f, 2.3f, -0.2f, 1.1f, 0.42f, 2.2f, (0.2f, 0.35f));
            model.Of(Look.DarkMetal).AddCylinder(0f, 2.85f, 0f, 0.13f, 0.5f, 1, 8);
            // The tail gets thinner.
            hull.AddBox(0f, 1.35f, -3.4f, 0.75f, 0.75f, 3f, (0.12f, 0f));
            hull.AddBox(0f, 1.5f, -5.6f, 0.42f, 0.45f, 1.9f, (0.06f, 0f));
            hull.AddBox(0f, 1.6f, -6.3f, 0.16f, 1.5f, 0.75f, (0f, 0.2f));
            hull.AddBox(0f, 1.7f, -5.7f, 2f, 0.08f, 0.5f);
            model.Of(Look.Hydrant).AddBox(0f, 3.1f, -6.3f, 0.12f, 0.12f, 0.12f);
            foreach (float side in new[] { -1f, 1f })
            {
                model.Of(Look.DarkMetal).AddCylinder(side * 1.15f, 0.08f, 0.2f, 0.07f, 4.4f, 2, 6);
                foreach (float z in new[] { -0.9f, 1.3f }) model.Of(Look.DarkMetal).AddBox(side * 1.05f, 0.08f, z, 0.08f, 0.6f, 0.08f);
                // A white cross on each side.
                model.Of(Look.Trim).AddBox(side * 0.93f, 1.05f, -1.45f, 0.04f, 0.6f, 0.18f);
                model.Of(Look.Trim).AddBox(side * 0.93f, 1.26f, -1.45f, 0.04f, 0.18f, 0.6f);
            }

            return model;
        }

        /// <summary>Around its axle. The large one turns flat, and the small one at the tail upright.</summary>
        public static TownModel.Model OfRotor(bool isLarge)
        {
            var model = new TownModel.Model();
            MeshShape blade = model.Of(Look.Rubber);
            if (isLarge)
            {
                blade.AddBox(0f, 0f, 0f, 10.6f, 0.05f, 0.3f);
                blade.AddBox(0f, 0.01f, 0f, 0.3f, 0.05f, 10.6f);
                model.Of(Look.DarkMetal).AddCylinder(0f, 0.04f, 0f, 0.24f, 0.16f, 1);
            }
            else
            {
                blade.AddBox(0f, -0.75f, 0f, 0.05f, 1.5f, 0.14f);
                blade.AddBox(0f, -0.07f, 0f, 0.05f, 0.14f, 1.5f);
            }

            return model;
        }
    }
}

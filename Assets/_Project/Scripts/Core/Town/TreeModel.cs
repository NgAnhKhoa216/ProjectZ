using System;

namespace ProjectZ.TownPlan
{
    public enum TreeSpecies
    {
        Oak,
        Birch,
        Pine,
        Dead
    }

    /// <summary>Trees around their own foot. Each species has a few shapes, which the whole town shares.</summary>
    public static class TreeModel
    {
        public const int Variants = 4;

        /// <summary>Pines in the outer woods, birches in groups, and mostly oaks between the houses.</summary>
        public static TreeSpecies SpeciesAt(float x, float z)
        {
            int own = (int)(x * 37f + z * 91f);
            float roll = MeshShape.Noise(own + 3);
            if (roll < 0.07f) return TreeSpecies.Dead;
            const float region = 26f;
            float group = MeshShape.Noise((int)Math.Floor(x / region) * 131 + (int)Math.Floor(z / region) * 17 + 9000);
            bool isOuter = Math.Max(Math.Abs(x), Math.Abs(z)) > 84f;
            float pines = isOuter ? 0.55f : 0.16f;
            // Now and then another one stands among them.
            if (roll > 0.88f) return roll > 0.94f ? TreeSpecies.Birch : TreeSpecies.Pine;
            return group < pines ? TreeSpecies.Pine : group < pines + 0.2f ? TreeSpecies.Birch : TreeSpecies.Oak;
        }

        public static int VariantAt(float x, float z) => Math.Abs((int)(x * 53f + z * 29f)) % Variants;

        public static TownModel.Model Of(TreeSpecies species, int variant, float x = 0f, float z = 0f)
        {
            var model = new TownModel.Model();
            int seed = (int)species * 100 + variant * 11 + 5;
            float size = 0.88f + 0.09f * variant;
            switch (species)
            {
                case TreeSpecies.Oak: AddOak(model, x, z, size, seed); break;
                case TreeSpecies.Birch: AddBirch(model, x, z, size, seed); break;
                case TreeSpecies.Pine: AddPine(model, x, z, size, seed); break;
                default: AddDead(model, x, z, size, seed); break;
            }

            return model;
        }

        private static void AddOak(TownModel.Model model, float x, float z, float size, int seed)
        {
            MeshShape bark = model.Of(Look.Bark);
            AddRoots(bark, x, z, 0.3f * size, seed);
            bark.AddCone(x, 0f, z, 0.27f * size, 0.17f * size, 2.9f * size, 7);
            Look look = seed % 3 == 0 ? Look.LeavesDry : seed % 3 == 1 ? Look.Leaves : Look.LeavesLight;
            MeshShape leaves = model.Of(look), shade = model.Of(Look.Leaves);
            const int boughs = 5;
            for (int i = 0; i < boughs; i++)
            {
                float angle = (i + 0.7f * MeshShape.Noise(seed + i)) * 2f * (float)Math.PI / boughs;
                float reach = (1f + 0.55f * MeshShape.Noise(seed + i + 20)) * size;
                float dx = (float)Math.Sin(angle) * reach, dz = (float)Math.Cos(angle) * reach;
                float low = (1.9f + 0.7f * MeshShape.Noise(seed + i + 40)) * size, up = (1f + 0.5f * MeshShape.Noise(seed + i + 60)) * size;
                bark.AddCone(x, low, z, 0.1f * size, 0.045f * size, up, 5, dx * 0.85f, dz * 0.85f);
                (i % 2 == 0 ? leaves : shade).AddBlob(x + dx, low + up + 0.25f, z + dz, 1.02f * size, 0.8f * size, seed + i);
            }

            leaves.AddBlob(x, 4.15f * size, z, 1.35f * size, 1.15f * size, seed + 7);
            shade.AddBlob(x + 0.35f * size, 3.2f * size, z - 0.3f * size, 1.3f * size, 0.75f * size, seed + 8);
        }

        private static void AddBirch(TownModel.Model model, float x, float z, float size, int seed)
        {
            MeshShape bark = model.Of(Look.BirchBark), marks = model.Of(Look.DarkMetal);
            float lean = (MeshShape.Noise(seed) - 0.5f) * 0.5f;
            bark.AddCone(x, 0f, z, 0.15f * size, 0.06f * size, 5.1f * size, 6, lean, lean * 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float y = (0.35f + i * 0.5f) * size, share = y / (5.1f * size);
                float radius = (0.15f - 0.09f * share) * size, angle = MeshShape.Noise(seed + i) * 6.28f;
                marks.AddBox(x + lean * share + (float)Math.Sin(angle) * radius * 0.7f, y, z + lean * 0.5f * share + (float)Math.Cos(angle) * radius * 0.7f,
                    radius, 0.05f, radius);
            }

            MeshShape leaves = model.Of(seed % 2 == 0 ? Look.LeavesLight : Look.LeavesGold);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 2.4f + MeshShape.Noise(seed + i) * 0.8f, out_ = (i == 5 ? 0f : 0.5f + 0.2f * MeshShape.Noise(seed + i + 9)) * size;
                float y = (2.5f + i * 0.53f) * size, share = y / (5.1f * size);
                leaves.AddBlob(x + lean * share + (float)Math.Sin(angle) * out_, y, z + lean * 0.5f * share + (float)Math.Cos(angle) * out_,
                    (0.82f - i * 0.05f) * size, 0.72f * size, seed + i);
            }
        }

        private static void AddPine(TownModel.Model model, float x, float z, float size, int seed)
        {
            const int layers = 6;
            float height = (6.3f + MeshShape.Noise(seed) * 0.9f) * size;
            model.Of(Look.Bark).AddCone(x, 0f, z, 0.2f * size, 0.05f * size, height * 0.9f, 6);
            MeshShape needles = model.Of(Look.Needles), light = model.Of(Look.Leaves);
            for (int i = 0; i < layers; i++)
            {
                float share = i / (float)layers;
                float bottom = (0.95f + share * 5.1f) * height / 6.8f;
                float radius = (1.55f * (1f - share) + 0.3f) * size * (0.92f + 0.16f * MeshShape.Noise(seed + i));
                // Each layer is turned and moved a little, so that it is not a cone from a toy box.
                float dx = (MeshShape.Noise(seed + i + 30) - 0.5f) * 0.18f, dz = (MeshShape.Noise(seed + i + 50) - 0.5f) * 0.18f;
                (i % 3 == 1 ? light : needles).AddCone(x + dx, bottom, z + dz, radius, 0.02f, 1.75f * size * (1f - share * 0.35f), 8, -dx, -dz, i * 0.4f, 0.16f * size);
            }
        }

        private static void AddDead(TownModel.Model model, float x, float z, float size, int seed)
        {
            MeshShape wood = model.Of(Look.DeadWood);
            AddRoots(wood, x, z, 0.24f * size, seed);
            float lean = (MeshShape.Noise(seed) - 0.5f) * 0.8f;
            wood.AddCone(x, 0f, z, 0.21f * size, 0.06f * size, 4.2f * size, 6, lean, -lean * 0.4f);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 2.2f + MeshShape.Noise(seed + i), reach = (0.7f + 0.7f * MeshShape.Noise(seed + i + 9)) * size;
                float y = (1.6f + i * 0.36f) * size, share = y / (4.2f * size);
                float fromX = x + lean * share, fromZ = z - lean * 0.4f * share;
                float dx = (float)Math.Sin(angle) * reach, dz = (float)Math.Cos(angle) * reach, up = (0.4f + 0.5f * MeshShape.Noise(seed + i + 19)) * size;
                wood.AddCone(fromX, y, fromZ, 0.06f * size, 0.025f * size, up, 4, dx, dz);
                // And a twig at its end.
                wood.AddCone(fromX + dx, y + up, fromZ + dz, 0.025f * size, 0.008f, 0.45f * size, 4, dz * 0.4f, -dx * 0.4f);
            }
        }

        private static void AddRoots(MeshShape shape, float x, float z, float radius, int seed)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 1.57f + MeshShape.Noise(seed + i + 70);
                float dx = (float)Math.Sin(angle), dz = (float)Math.Cos(angle);
                shape.AddCone(x + dx * radius * 1.7f, 0f, z + dz * radius * 1.7f, radius * 0.4f, radius * 0.22f, 0.4f, 4, -dx * radius, -dz * radius);
            }
        }
    }

    /// <summary>What grows on the ground. The game draws thousands of them, so each one is small.</summary>
    public static class GrassModel
    {
        public static readonly string[] Names = { "GrassShort", "GrassTall", "Fern", "Flowers", "Bush" };

        /// <summary>The look of each, in the same order.</summary>
        public static readonly Look[] Looks = { Look.GrassBlade, Look.GrassDry, Look.Leaves, Look.Flower, Look.Leaves };

        public static MeshShape Of(int kind)
        {
            var shape = new MeshShape();
            switch (kind)
            {
                case 0: Blades(10, 0.24f, 0.24f, 0.04f, 1); break;
                case 1: Blades(9, 0.24f, 0.6f, 0.045f, 2); break;
                case 2:
                    for (int i = 0; i < 6; i++)
                    {
                        // A stem that bends down again at its end.
                        float angle = i * 1.05f;
                        float dx = (float)Math.Sin(angle), dz = (float)Math.Cos(angle);
                        Leaf(dx, dz, 0f, 0f, 0.2f, 0.3f, 0.09f);
                        Leaf(dx, dz, 0.2f, 0.3f, 0.46f, 0.2f, 0.09f);
                    }

                    break;
                case 4:
                    shape.AddBlob(0f, 0.3f, 0f, 0.55f, 0.48f, 3);
                    shape.AddBlob(0.42f, 0.2f, 0.2f, 0.38f, 0.34f, 4);
                    shape.AddBlob(-0.3f, 0.18f, 0.34f, 0.34f, 0.3f, 5);
                    break;
                default:
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * 2.4f, far = 0.08f + 0.05f * i;
                        shape.AddBox((float)Math.Sin(angle) * far, 0.16f + 0.05f * (i % 3), (float)Math.Cos(angle) * far, 0.055f, 0.03f, 0.055f);
                    }

                    break;
            }

            return shape;

            void Blades(int count, float spread, float height, float width, int seed)
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2.4f, far = spread * (float)Math.Sqrt((i + 0.5f) / count), turn = MeshShape.Noise(seed * 50 + i) * 6.28f;
                    float x = (float)Math.Sin(angle) * far, z = (float)Math.Cos(angle) * far;
                    float dx = (float)Math.Sin(turn) * width, dz = (float)Math.Cos(turn) * width, tall = height * (0.7f + 0.6f * MeshShape.Noise(seed * 90 + i));
                    shape.AddFace((dz, 0.02f, -dx), (x - dx, 0f, z - dz), (x + x * 0.6f + dz, tall, z + z * 0.6f - dx), (x + dx, 0f, z + dz));
                }
            }

            void Leaf(float dx, float dz, float near, float low, float far, float high, float width) => shape.AddFace((0f, 1f, 0f),
                (dx * near - dz * width, low, dz * near + dx * width), (dx * near + dz * width, low, dz * near - dx * width),
                (dx * far + dz * width * 0.4f, high, dz * far - dx * width * 0.4f), (dx * far - dz * width * 0.4f, high, dz * far + dx * width * 0.4f));
        }
    }
}

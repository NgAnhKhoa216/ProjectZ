using System;
using System.Collections.Generic;

namespace ProjectZ.TownPlan
{
    /// <summary>The broken plane and the ship on the beach. As in ThingModel: the front looks along negative z.</summary>
    internal static class WreckModel
    {
        private const int Sides = 18;
        private static readonly float[] Two = { -1f, 1f };

        /// <summary>One ring of a tube: where it is, how wide, and how high its middle lies.</summary>
        private readonly struct Ring
        {
            public Ring(float z, float radius, float y)
            {
                Z = z;
                Radius = radius;
                Y = y;
            }

            public float Z { get; }
            public float Radius { get; }
            public float Y { get; }
        }

        public static void AddPlaneBody(TownModel.Model model, float w, float d, float h, int seed)
        {
            const int parts = 14;
            float radius = w / 2f, y = h / 2f - 0.12f;
            var rings = new Ring[parts + 1];
            for (int i = 0; i <= parts; i++) rings[i] = new Ring(-d / 2f + d * i / parts, radius, y);
            // Torn at both ends, and with a few holes in between.
            AddHull(model, rings, seed, (part, side) =>
            {
                float toEnd = Math.Min(part, parts - 1 - part), chance = toEnd < 1f ? 0.62f : toEnd < 2f ? 0.3f : IsAbove(side) ? 0.1f : 0.02f;
                return MeshShape.Noise(seed + part * 31 + side * 7) < chance;
            }, part => part < 2 || part > parts - 3);
            AddCabin(model, -d / 2f + 0.5f, d / 2f - 0.5f, y, radius, seed);
            for (int i = 2; i < parts - 2; i++) foreach (float s in Two) AddWindow(model, s, radius, y, -d / 2f + d * (i + 0.5f) / parts, (i + (s < 0f ? 1 : 0)) % 4 == 0);

            // The door of the crew hangs open.
            float door = -d / 2f + d * 0.27f;
            model.Of(Look.Rubber).AddBox(-radius + 0.02f, y - 0.8f, door, 0.12f, 1.65f, 0.85f);
            model.Of(Look.CarWhite).AddBox(-radius - 0.36f, y - 0.75f, door - 0.5f, 0.75f, 1.55f, 0.07f);
            // Where the wings were: ribs, pipes and cables.
            foreach (float s in Two)
            {
                model.Of(Look.Rubber).AddBox(s * (radius - 0.12f), y - 1.05f, 0.6f, 0.4f, 0.5f, 3f);
                for (int i = 0; i < 6; i++) model.Of(i % 2 == 0 ? Look.DarkMetal : Look.CarRust).AddBox(s * (radius + 0.12f + 0.16f * MeshShape.Noise(seed + i)), y - 1f + 0.1f * (i % 3), -0.7f + i * 0.5f, 0.5f, 0.07f, 0.07f);
            }

            foreach (float end in Two) model.Of(Look.Dirt).AddPatch(0f, 0.03f, end * d * 0.5f, w * 0.95f, seed + (int)end);
            model.Of(Look.Dirt).AddPatch(0.6f, 0.035f, 0f, w * 1.15f, seed + 7);
        }

        public static void AddPlaneNose(TownModel.Model model, float w, float d, float h, int seed)
        {
            float radius = w / 2f, y = h / 2f - 0.12f, front = -d / 2f, back = d / 2f;
            var rings = new[]
            {
                new Ring(front, 0.12f, y - 0.42f), new Ring(front + 0.18f, 0.42f, y - 0.4f), new Ring(front + 0.55f, 0.76f, y - 0.32f), new Ring(front + 1.1f, 1.05f, y - 0.2f),
                new Ring(front + 1.75f, 1.3f, y - 0.09f), new Ring(front + 2.5f, radius, y), new Ring(front + 3.4f, radius, y), new Ring(front + 4.3f, radius, y), new Ring(back, radius, y)
            };
            int parts = rings.Length - 1;
            AddHull(model, rings, seed + 60, (part, side) => part >= parts - 2 && MeshShape.Noise(seed + part * 13 + side * 5) < (part == parts - 1 ? 0.6f : 0.25f), part => part > parts - 3);
            AddCabin(model, front + 2.6f, back - 0.3f, y, radius, seed + 3);
            // The windows of the pilots, one of them without glass.
            for (int i = 0; i < 6; i++)
            {
                const float wide = 0.29f, low = 0.2f, high = 0.66f;
                float x = (i - 3) * wide + 0.02f, end = x + wide - 0.04f;
                model.Of(i == 4 ? Look.Rubber : Look.Glass).AddFace(((x + end) / 2f, 0.7f, -1f), On(x, low), On(end, low), On(end * 0.86f, high), On(x * 0.86f, high));
            }

            // The place on the nose at this side and height, a little in front of it.
            (float, float, float) On(float x, float up)
            {
                for (float z = front + 0.1f; z < back; z += 0.02f)
                {
                    int part = 0;
                    while (rings[part + 1].Z < z) part++;
                    float t = (z - rings[part].Z) / (rings[part + 1].Z - rings[part].Z), size = rings[part].Radius + (rings[part + 1].Radius - rings[part].Radius) * t;
                    float middle = rings[part].Y + (rings[part + 1].Y - rings[part].Y) * t, height = y + up - middle;
                    if (x * x + height * height <= size * size) return (x, y + up + 0.02f, z - 0.05f);
                }

                return (x, y + up, back);
            }

            model.Of(Look.Rubber).AddCylinder(0f, y - 0.42f, front - 0.03f, 0.1f, 0.12f, 2, 8);
            foreach (float s in Two) for (int i = 0; i < 2; i++) AddWindow(model, s, radius, y, front + 3f + i * 0.9f, i == 1);
            // It dug itself into the ground.
            model.Of(Look.Dirt).AddBlob(0f, 0f, front + 0.2f, 1.5f, 0.6f, seed);
            model.Of(Look.Dirt).AddBlob(-0.9f, 0f, front + 1f, 1f, 0.45f, seed + 1);
            model.Of(Look.Dirt).AddPatch(0f, 0.03f, back, w * 0.9f, seed + 2);
        }

        public static void AddPlaneTail(TownModel.Model model, float w, float d, float h, int seed)
        {
            float front = -d / 2f, back = d / 2f, y = 1.35f;
            var rings = new[]
            {
                new Ring(front, 1.42f, y), new Ring(front + d * 0.18f, 1.36f, y + 0.03f), new Ring(front + d * 0.36f, 1.2f, y + 0.12f), new Ring(front + d * 0.55f, 0.95f, y + 0.27f),
                new Ring(front + d * 0.74f, 0.66f, y + 0.43f), new Ring(front + d * 0.9f, 0.36f, y + 0.58f), new Ring(back, 0.12f, y + 0.68f)
            };
            AddHull(model, rings, seed + 20, (part, side) => part < 2 && MeshShape.Noise(seed + part * 17 + side * 3) < (part == 0 ? 0.6f : 0.22f), part => part < 2);
            // The fin leans back, with a blue band and what is left of the rudder.
            Fin(Look.CarWhite, 0.09f, front + d * 0.42f, back - 0.12f, y + 0.85f, front + d * 0.72f, back + 0.25f, h);
            Fin(Look.CarBlue, 0.1f, front + d * 0.56f, back + 0.02f, y + (h - y) * 0.62f, front + d * 0.63f, back + 0.12f, y + (h - y) * 0.86f);
            Fin(Look.CarRust, 0.11f, back - 0.42f, back - 0.05f, y + 0.95f, back - 0.36f, back + 0.02f, y + (h - y) * 0.55f);
            // One side of the tail plane is bent, the other one ends in shreds.
            foreach (float s in Two)
            {
                float reach = s < 0f ? w * 0.72f : w * 0.5f, tip = s < 0f ? 0.35f : -0.25f, z0 = front + d * 0.62f;
                Slab(model, Look.CarWhite, (s * 0.4f, y + 0.5f, z0), (s * 0.4f, y + 0.5f, z0 + 1.1f), (s * reach, y + 0.5f + tip, z0 + 1.45f), (s * reach, y + 0.5f + tip, z0 + 0.8f), 0.1f);
                Slab(model, Look.CarBlue, (s * 0.45f, y + 0.515f, z0 + 0.8f), (s * 0.45f, y + 0.515f, z0 + 1.12f), (s * reach * 0.985f, y + 0.515f + tip, z0 + 1.47f), (s * reach * 0.985f, y + 0.515f + tip, z0 + 1.25f), 0.1f);
            }

            for (int i = 0; i < 3; i++) AddWindow(model, i % 2 == 0 ? 1f : -1f, 1.38f, y, front + 0.55f + i * 0.35f, true);
            model.Of(Look.Dirt).AddPatch(0f, 0.03f, front, w * 0.85f, seed);

            void Fin(Look look, float half, float z0, float z1, float low, float z2, float z3, float high)
            {
                foreach (float s in Two) model.Of(look).AddFace((s, 0f, 0f), (s * half, low, z0), (s * half, low, z1), (s * half * 0.6f, high, z3), (s * half * 0.6f, high, z2));
                model.Of(look).AddFace((0f, 0.3f, -1f), (-half, low, z0), (half, low, z0), (half * 0.6f, high, z2), (-half * 0.6f, high, z2));
                model.Of(look).AddFace((0f, 0f, 1f), (-half, low, z1), (half, low, z1), (half * 0.6f, high, z3), (-half * 0.6f, high, z3));
                model.Of(look).AddFace((0f, 1f, 0f), (-half * 0.6f, high, z2), (half * 0.6f, high, z2), (half * 0.6f, high, z3), (-half * 0.6f, high, z3));
            }
        }

        /// <summary>Lies on the ground with its root in front, where it broke off.</summary>
        public static void AddPlaneWing(TownModel.Model model, float w, float d, int seed)
        {
            float front = -d / 2f, back = d / 2f, wide = w / 2f;
            // Thick at the root, thin at the tip, and swept to one side.
            Slab(model, Look.CarWhite, (-wide, 0.42f, front), (wide, 0.42f, front), (wide * 0.95f, 0.36f, front + d * 0.55f), (-wide * 0.35f, 0.36f, front + d * 0.55f), 0.34f);
            Slab(model, Look.CarWhite, (-wide * 0.35f, 0.36f, front + d * 0.55f), (wide * 0.95f, 0.36f, front + d * 0.55f), (wide * 0.95f, 0.42f, back), (wide * 0.3f, 0.42f, back), 0.18f);
            // Flaps, one of which is torn off half.
            Slab(model, Look.MetalSheet, (wide * 0.72f, 0.45f, front + 0.5f), (wide * 1.12f, 0.42f, front + 0.5f), (wide * 1.12f, 0.3f, front + d * 0.42f), (wide * 0.72f, 0.4f, front + d * 0.42f), 0.05f);
            Slab(model, Look.MetalSheet, (wide * 0.72f, 0.4f, front + d * 0.5f), (wide * 1.2f, 0.62f, front + d * 0.52f), (wide * 1.15f, 0.55f, front + d * 0.78f), (wide * 0.72f, 0.4f, front + d * 0.78f), 0.04f);
            model.Of(Look.CarBlue).AddBox(wide * 0.55f, 0.425f, back - 0.5f, w * 0.34f, 0.02f, 0.75f);
            // The number that nobody reads any more.
            for (int i = 0; i < 4; i++) model.Of(Look.DarkMetal).AddBox(-wide * 0.15f + i * 0.05f, 0.4f, front + d * 0.2f + i * 0.42f, 0.55f, 0.016f, i == 1 ? 0.1f : 0.24f);
            // Ribs and pipes out of the broken end.
            model.Of(Look.Rubber).AddBox(0f, 0.1f, front - 0.01f, w * 0.92f, 0.28f, 0.06f);
            for (int i = 0; i < 9; i++)
            {
                float x = -wide * 0.85f + i * w * 0.106f, length = 0.25f + 0.55f * MeshShape.Noise(seed + i);
                model.Of(i % 3 == 0 ? Look.CarRust : i % 3 == 1 ? Look.DarkMetal : Look.MetalSheet).AddBox(x, 0.14f + 0.07f * (i % 3), front - length / 2f, 0.06f, 0.05f, length);
            }

            // The wheels are still out.
            foreach (float s in Two) model.Of(Look.Rubber).AddCylinder(-wide * 0.55f + s * 0.2f, 0.72f, front + d * 0.16f, 0.34f, 0.2f, 0, 12);
            model.Of(Look.MetalSheet).AddCylinder(-wide * 0.55f, 0.72f, front + d * 0.16f, 0.12f, 0.62f, 0, 8);
            model.Of(Look.Dirt).AddPatch(0f, 0.03f, front, w * 0.8f, seed + 3);
        }

        public static void AddPlaneEngine(TownModel.Model model, float w, float d, float h, int seed)
        {
            float radius = h / 2f, front = -d / 2f, y = radius - 0.06f;
            var rings = new[] { new Ring(front, radius * 0.9f, y), new Ring(front + 0.16f, radius, y), new Ring(front + d * 0.45f, radius * 0.98f, y), new Ring(front + d * 0.7f, radius * 0.82f, y), new Ring(front + d * 0.88f, radius * 0.6f, y) };
            AddHull(model, rings, seed + 5, (part, side) => part == 1 && IsAbove(side) && MeshShape.Noise(seed + side) < 0.5f, part => part > 1);
            // The fan, and the pipes that were below the cover.
            model.Of(Look.Rubber).AddCylinder(0f, y, front + 0.3f, radius * 0.86f, 0.04f, 2, Sides);
            for (int i = 0; i < 12; i++)
            {
                float turn = i * (float)Math.PI / 6f, sin = (float)Math.Sin(turn), cos = (float)Math.Cos(turn);
                model.Of(Look.MetalSheet).AddFace((0f, 0f, -1f), (cos * 0.12f, y + sin * 0.12f, front + 0.24f), ((float)Math.Cos(turn + 0.3f) * radius * 0.84f, y + (float)Math.Sin(turn + 0.3f) * radius * 0.84f, front + 0.2f),
                    (cos * radius * 0.84f, y + sin * radius * 0.84f, front + 0.27f));
            }

            model.Of(Look.DarkMetal).AddCone(0f, y - 0.14f, front + 0.16f, 0.14f, 0.1f, 0.28f, 8);
            model.Of(Look.CarRust).AddCylinder(0f, y, front + d * 0.5f, radius * 0.62f, d * 0.62f, 2, 10);
            model.Of(Look.DarkMetal).AddCylinder(0f, y, front + d * 0.95f, radius * 0.4f, d * 0.2f, 2, 10);
            for (int i = 0; i < 4; i++) model.Of(i % 2 == 0 ? Look.MetalSheet : Look.CarRust).AddCylinder(radius * 0.5f * (i - 1.5f) * 0.5f, y + radius * 0.68f, front + d * 0.42f, 0.035f, d * 0.4f, 2, 6);
            model.Of(Look.Dirt).AddPatch(0f, 0.03f, 0.3f, w * 1.3f, seed);
            model.Of(Look.Rubber).AddPatch(0.1f, 0.04f, front + d, w * 0.7f, seed + 1);
        }

        /// <summary>Sheets, suitcases and what was in them. Nobody bumps into it.</summary>
        public static void AddPlaneDebris(TownModel.Model model, float w, int seed)
        {
            model.Of(Look.Dirt).AddPatch(0f, 0.025f, 0f, w * 0.42f, seed);
            if (seed % 2 == 0) model.Of(Look.Rubber).AddPatch(w * 0.1f, 0.032f, w * 0.05f, w * 0.24f, seed + 3);
            for (int i = 0; i < 9; i++)
            {
                float x = (Roll(i) - 0.5f) * w * 0.9f, z = (Roll(i + 20) - 0.5f) * w * 0.9f, size = 0.22f + 0.55f * Roll(i + 40), up = 0.06f + 0.22f * Roll(i + 60), turn = Roll(i + 80) * 6.28f;
                float cos = (float)Math.Cos(turn) * size, sin = (float)Math.Sin(turn) * size;
                Look look = i % 4 == 0 ? Look.MetalSheet : i % 4 == 1 ? Look.CarBlue : Look.CarWhite;
                // Bent, so that one corner stands up.
                Slab(model, look, (x - cos, 0.05f, z - sin), (x + sin * 0.6f, 0.05f, z - cos * 0.6f), (x + cos, up, z + sin), (x - sin * 0.6f, 0.05f + up * 0.4f, z + cos * 0.6f), 0.025f);
            }

            for (int i = 0; i < 2; i++)
            {
                float x = (Roll(i + 100) - 0.5f) * w * 0.7f, z = (Roll(i + 110) - 0.5f) * w * 0.7f;
                Look leather = i == 0 ? Look.BarnRed : Look.ArmyGreen;
                model.Of(leather).AddBox(x, 0.02f, z, 0.5f, 0.17f, 0.34f);
                model.Of(Look.DarkMetal).AddBox(x, 0.08f, z - 0.175f, 0.14f, 0.04f, 0.02f);
                model.Of(i == 0 ? Look.Plaster : Look.Goods).AddBox(x + 0.42f, 0.02f, z + 0.12f, 0.3f, 0.045f, 0.24f, (0.05f, 0.05f));
            }

            float Roll(int i) => MeshShape.Noise(seed * 7 + i);
        }

        // ---- The ship ----

        public static void AddShip(TownModel.Model model, float w, float d, float h, int seed)
        {
            var ship = new TownModel.Model();
            float half = w / 2f, front = -d / 2f, back = d / 2f, deck = h * 0.56f;
            // Cuts through the hull from the bow to the stern: place, half the width above and below, and how high the side is.
            var cuts = new[]
            {
                (Z: front - 0.4f, Top: 0.12f, Low: 0.05f, Rail: deck + 1.75f), (Z: front + 1.1f, Top: half * 0.42f, Low: 0.25f, Rail: deck + 1.5f), (Z: front + 3f, Top: half * 0.74f, Low: half * 0.42f, Rail: deck + 1.2f),
                (Z: front + 5.4f, Top: half * 0.94f, Low: half * 0.72f, Rail: deck + 0.75f), (Z: front + 9f, Top: half, Low: half * 0.84f, Rail: deck + 0.6f), (Z: front + 13f, Top: half, Low: half * 0.86f, Rail: deck + 0.6f),
                (Z: front + 17f, Top: half * 0.98f, Low: half * 0.8f, Rail: deck + 0.65f), (Z: back - 1f, Top: half * 0.88f, Low: half * 0.58f, Rail: deck + 0.9f), (Z: back + 0.3f, Top: half * 0.7f, Low: half * 0.3f, Rail: deck + 1f)
            };
            for (int i = 0; i < cuts.Length - 1; i++)
            {
                var a = cuts[i];
                var b = cuts[i + 1];
                const int planks = 4;
                foreach (float s in Two)
                {
                    // Plates in strips: red below the water line, rust above it, and holes with ribs.
                    for (int j = 0; j < planks; j++)
                    {
                        for (int k = 0; k < planks; k++)
                        {
                            float t0 = k / (float)planks, t1 = (k + 1f) / planks, u0 = j / (float)planks, u1 = (j + 1f) / planks;
                            bool isHole = (i == 3 || i == 4) && s > 0f && (j == 1 || j == 2) && MeshShape.Noise(seed + i * 11 + k * 3 + j) < 0.55f || i == 5 && s < 0f && j == 2 && k < 2;
                            int own = seed + i * 97 + j * 13 + k * 5 + (s > 0f ? 400 : 0);
                            float shade = MeshShape.Noise(own);
                            Look look = isHole ? Look.Rubber : j == 0 ? shade < 0.25f ? Look.Needles : Look.BarnRed : j == 1 && shade < 0.16f ? Look.ArmyGreen : shade < 0.93f || i < 2 ? Look.CarRust : Look.CarRed;
                            float inward = isHole ? 0.28f : 0f;
                            ship.Of(look).AddFace((s, 0.12f, i < 3 ? -0.5f : 0f), Side(a, b, t0, u0), Side(a, b, t1, u0), Side(a, b, t1, u1), Side(a, b, t0, u1));

                            (float, float, float) Side((float Z, float Top, float Low, float Rail) p, (float Z, float Top, float Low, float Rail) q, float t, float u)
                            {
                                float low = p.Low + (q.Low - p.Low) * t, top = p.Top + (q.Top - p.Top) * t;
                                return (s * (low + (top - low) * (float)Math.Sqrt(u) - inward), (deck + 0.02f) * u, p.Z + (q.Z - p.Z) * t);
                            }
                        }
                    }

                    // The rail above the deck, with pieces missing.
                    if (MeshShape.Noise(seed + i * 5 + (s > 0f ? 50 : 0)) < 0.24f && i > 2) continue;
                    float thick = 0.09f;
                    ship.Of(Look.CarRust).AddFace((s, 0f, 0f), (s * a.Top, deck, a.Z), (s * b.Top, deck, b.Z), (s * b.Top, b.Rail, b.Z), (s * a.Top, a.Rail, a.Z));
                    ship.Of(Look.DeadWood).AddFace((-s, 0f, 0f), (s * (a.Top - thick), deck, a.Z), (s * (b.Top - thick), deck, b.Z), (s * (b.Top - thick), b.Rail, b.Z), (s * (a.Top - thick), a.Rail, a.Z));
                    ship.Of(Look.CarRed).AddFace((0f, 1f, 0f), (s * (a.Top + 0.05f), a.Rail, a.Z), (s * (b.Top + 0.05f), b.Rail, b.Z), (s * (b.Top - thick - 0.05f), b.Rail, b.Z), (s * (a.Top - thick - 0.05f), a.Rail, a.Z));
                }

                ship.Of(i % 3 == 1 ? Look.DeadWood : Look.Planks).AddFace((0f, 1f, 0f), (-a.Top, deck, a.Z), (a.Top, deck, a.Z), (b.Top, deck, b.Z), (-b.Top, deck, b.Z));
            }

            var stern = cuts[cuts.Length - 1];
            ship.Of(Look.CarRust).AddFace((0f, 0f, 1f), (-stern.Low, 0f, stern.Z), (stern.Low, 0f, stern.Z), (stern.Top, stern.Rail, stern.Z), (-stern.Top, stern.Rail, stern.Z));
            AddHolds(ship, front, deck, half, seed);
            AddBridge(ship, back, deck, half, seed);
            AddRigging(ship, front, deck, half);
            // Old tyres along the sides, and the anchor.
            foreach (float s in Two)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = front + 7f + i * 4.6f + (s > 0f ? 1.2f : 0f);
                    ship.Of(Look.Rubber).AddCylinder(s * (half + 0.12f), deck - 0.55f, z, 0.52f, 0.26f, 0, 14);
                    ship.Of(Look.CarRust).AddCylinder(s * (half + 0.13f), deck - 0.55f, z, 0.26f, 0.27f, 0, 10);
                    ship.Of(Look.DarkMetal).AddBox(s * (half + 0.03f), deck - 0.1f, z, 0.04f, 0.75f, 0.05f);
                }

                ship.Of(Look.Rubber).AddCylinder(s * half * 0.62f, deck + 0.35f, front + 2.2f, 0.2f, 0.16f, 0, 10);
            }

            ship.Of(Look.DarkMetal).AddBox(-half * 0.72f, deck - 1.15f, front + 2.1f, 0.14f, 1.3f, 0.14f);
            ship.Of(Look.DarkMetal).AddBox(-half * 0.74f, deck - 1.25f, front + 2.1f, 0.2f, 0.18f, 1f);
            Tilt(ship, 7f, -2.5f);
            foreach (KeyValuePair<Look, MeshShape> part in ship) Join(model.Of(part.Key), part.Value);

            // The sand that the bow has pushed up, and what fell out of the hole.
            model.Of(Look.Sand).AddBlob(-0.8f, 0f, front + 0.4f, 2.4f, 0.75f, seed);
            model.Of(Look.Sand).AddBlob(1.6f, 0f, front + 2f, 2.3f, 0.6f, seed + 1);
            model.Of(Look.Sand).AddBlob(-half * 0.95f, 0f, front + 6f, 2f, 0.5f, seed + 2);
            for (int i = 0; i < 5; i++)
            {
                float x = half + 0.5f + 0.9f * MeshShape.Noise(seed + i + 70), z = front + 7.5f + i * 1.25f;
                model.Of(i % 2 == 0 ? Look.Planks : Look.CarRust).AddBox(x, 0f, z, 0.55f + 0.2f * (i % 3), 0.35f + 0.15f * (i % 2), 0.55f);
            }
        }

        /// <summary>Two openings in the deck: one is dark and deep, and planks cover half of the other.</summary>
        private static void AddHolds(TownModel.Model ship, float front, float deck, float half, int seed)
        {
            foreach ((float z, float length, bool isCovered) in new[] { (front + 7.4f, 3f, false), (front + 12f, 3.2f, true) })
            {
                float wide = half * 1.15f;
                ship.Of(Look.Rubber).AddBox(0f, deck, z, wide, 0.03f, length);
                foreach (float s in Two)
                {
                    ship.Of(Look.CarRust).AddBox(s * wide / 2f, deck, z, 0.12f, 0.38f, length + 0.12f);
                    ship.Of(Look.CarRust).AddBox(0f, deck, z + s * length / 2f, wide, 0.38f, 0.12f);
                }

                for (int i = 0; i < 7; i++)
                {
                    // Below the open one the ribs can be seen.
                    if (!isCovered) ship.Of(Look.DarkMetal).AddBox(0f, deck + 0.03f, z - length / 2f + 0.3f + i * length / 7.5f, wide - 0.2f, 0.02f, 0.05f);
                    else if (MeshShape.Noise(seed + i + 30) > 0.3f) ship.Of(i % 2 == 0 ? Look.Planks : Look.DeadWood).AddBox(0.2f * (i % 3 - 1), deck + 0.38f + 0.02f * (i % 2), z - length / 2f + 0.25f + i * length / 7.2f, wide + 0.15f, 0.06f, length / 8f);
                }
            }

            // Boxes and barrels that slid to the side.
            for (int i = 0; i < 4; i++) ship.Of(i % 2 == 0 ? Look.Planks : Look.ArmyGreen).AddBox(half * 0.75f - 0.1f * i, deck, front + 9.4f + i * 0.72f, 0.62f, 0.45f + 0.12f * (i % 3), 0.6f);
            foreach (float z in new[] { front + 5.2f, front + 9.6f }) ship.Of(Look.CarBlue).AddCylinder(-half * 0.72f, deck + 0.3f, z, 0.29f, 0.85f, 2, 10);
        }

        private static void AddBridge(TownModel.Model ship, float back, float deck, float half, int seed)
        {
            float z = back - 4.1f, wide = half * 1.5f;
            ship.Of(Look.CarWhite).AddBox(0f, deck, z, wide, 1.9f, 3.6f);
            ship.Of(Look.DeadWood).AddBox(0f, deck + 1.9f, z, wide + 0.7f, 0.1f, 4.2f);
            ship.Of(Look.CarWhite).AddBox(0f, deck + 2f, z + 0.35f, wide * 0.78f, 1.55f, 2.3f);
            ship.Of(Look.CarRust).AddBox(0f, deck + 3.55f, z + 0.35f, wide * 0.78f + 0.5f, 0.1f, 2.8f);
            // Windows of the bridge, some with glass.
            for (int i = 0; i < 5; i++) ship.Of(i % 3 == 1 ? Look.Rubber : Look.Glass).AddBox((i - 2) * wide * 0.148f, deck + 2.65f, z - 0.81f, wide * 0.12f, 0.6f, 0.04f);
            foreach (float s in Two)
            {
                ship.Of(Look.Glass).AddBox(s * wide * 0.391f, deck + 2.65f, z + 0.1f, 0.04f, 0.6f, 0.9f);
                for (int i = 0; i < 3; i++)
                {
                    ship.Of(Look.DarkMetal).AddCylinder(s * wide * 0.501f, deck + 1.15f, z - 1.1f + i * 1.1f, 0.24f, 0.05f, 0, 12);
                    ship.Of(i == 1 ? Look.Rubber : Look.Glass).AddCylinder(s * wide * 0.503f, deck + 1.15f, z - 1.1f + i * 1.1f, 0.17f, 0.06f, 0, 12);
                }

                // Rust that runs down from the edge.
                for (int i = 0; i < 5; i++) ship.Of(Look.CarRust).AddBox(s * (wide * 0.5f + 0.008f), deck + 1.9f - 0.5f - 0.5f * MeshShape.Noise(seed + i), z - 1.6f + i * 0.78f, 0.02f, 0.5f + 0.5f * MeshShape.Noise(seed + i), 0.16f);
            }

            for (int i = 0; i < 4; i++) ship.Of(Look.CarRust).AddBox(-wide * 0.36f + i * wide * 0.25f, deck + 1.05f - 0.2f * (i % 2), z - 1.81f, 0.17f, 0.85f + 0.2f * (i % 2), 0.02f);
            ship.Of(Look.Rubber).AddBox(-wide * 0.12f, deck, z - 1.81f, 0.8f, 1.65f, 0.05f);
            ship.Of(Look.CarRust).AddBox(wide * 0.02f, deck + 0.02f, z - 2.15f, 0.06f, 1.6f, 0.75f);
            // A ring to save somebody.
            ship.Of(Look.Hydrant).AddCylinder(wide * 0.3f, deck + 1.1f, z - 1.84f, 0.3f, 0.09f, 2, 14);
            ship.Of(Look.CarWhite).AddCylinder(wide * 0.3f, deck + 1.1f, z - 1.85f, 0.17f, 0.1f, 2, 12);
            // The funnel, with a band.
            ship.Of(Look.CarRed).AddCylinder(0f, deck + 3.1f, back - 1.45f, 0.62f, 2.5f, 1, 14);
            ship.Of(Look.CarWhite).AddCylinder(0f, deck + 3.55f, back - 1.45f, 0.635f, 0.4f, 1, 14);
            ship.Of(Look.Rubber).AddCylinder(0f, deck + 4.32f, back - 1.45f, 0.5f, 0.1f, 1, 14);
            // Railing around the upper deck.
            foreach (float s in Two)
            {
                for (int i = 0; i < 5; i++) if (i != 3 || s > 0f) ship.Of(Look.DarkMetal).AddBox(s * (wide / 2f + 0.28f), deck + 2f, z - 1.95f + i * 0.97f, 0.05f, 0.85f, 0.05f);
                foreach (float y in new[] { 0.42f, 0.82f }) ship.Of(Look.DarkMetal).AddBox(s * (wide / 2f + 0.28f), deck + 2f + y, z - (s > 0f ? 0f : 0.65f), 0.04f, 0.04f, s > 0f ? 3.95f : 2.6f);
            }
        }

        /// <summary>The mast with its boom, and cables that still hold it.</summary>
        private static void AddRigging(TownModel.Model ship, float front, float deck, float half)
        {
            float z = front + 9.75f, top = deck + 6.2f;
            MeshShape steel = ship.Of(Look.CarRust);
            steel.AddCylinder(0f, deck + 3.1f, z, 0.17f, 6.2f, 1, 8);
            steel.AddBox(0f, top - 1.1f, z, 2.6f, 0.14f, 0.14f);
            foreach (float s in Two) steel.AddBox(s * 1.2f, top - 1.5f, z, 0.1f, 0.5f, 0.1f);
            ship.Of(Look.DarkMetal).AddCylinder(0f, top + 0.35f, z, 0.05f, 0.9f, 1, 6);
            Bar(ship.Of(Look.CarRust), (0f, deck + 0.9f, z - 0.2f), (1.2f, deck + 4.3f, z - 5.1f), 0.12f);
            Bar(ship.Of(Look.DarkMetal), (0f, top - 0.4f, z), (1.2f, deck + 4.3f, z - 5.1f), 0.03f);
            Bar(ship.Of(Look.DarkMetal), (1.2f, deck + 4.3f, z - 5.1f), (1.2f, deck + 1.7f, z - 5.1f), 0.03f);
            ship.Of(Look.DarkMetal).AddBox(1.2f, deck + 1.45f, z - 5.1f, 0.2f, 0.3f, 0.12f);
            foreach (float s in Two)
            {
                Bar(ship.Of(Look.DarkMetal), (0f, top - 0.6f, z), (s * half * 0.95f, deck + 0.6f, z + 1.6f), 0.03f);
                Bar(ship.Of(Look.DarkMetal), (0f, top - 0.6f, z), (s * half * 0.95f, deck + 0.6f, z - 1.4f), 0.03f);
            }

            Bar(ship.Of(Look.DarkMetal), (0f, top - 0.2f, z), (0f, deck + 1.7f, front + 0.4f), 0.03f);
            // The winch between the holds.
            ship.Of(Look.DarkMetal).AddBox(0f, deck, z + 0.55f, 1.5f, 0.3f, 0.6f);
            ship.Of(Look.CarRust).AddCylinder(0f, deck + 0.5f, z + 0.55f, 0.28f, 1.1f, 0, 10);
        }

        // ---- Parts ----

        private static bool IsAbove(int side) => side > Sides * 0.08f && side < Sides * 0.42f;

        /// <summary>A tube of plates around rings: white and dirty outside with a blue band, and dark with ribs inside.</summary>
        private static void AddHull(TownModel.Model model, Ring[] rings, int seed, Func<int, int, bool> isMissing, Func<int, bool> isBurnt)
        {
            for (int part = 0; part < rings.Length - 1; part++)
            {
                Ring a = rings[part], b = rings[part + 1];
                for (int side = 0; side < Sides; side++)
                {
                    if (isMissing(part, side)) continue;
                    float middle = (side + 0.5f) * 2f * (float)Math.PI / Sides, x = (float)Math.Cos(middle), y = (float)Math.Sin(middle), dirt = MeshShape.Noise(seed + part * 53 + side * 11);
                    bool isBand = y < -0.05f && y > -0.45f;
                    Look look = isBurnt(part) && dirt < 0.4f ? dirt < 0.18f ? Look.Rubber : Look.DarkMetal : isBand ? dirt < 0.85f ? Look.CarBlue : Look.CarRust : dirt > 0.93f ? Look.CarRust : dirt > 0.82f ? Look.Concrete : Look.CarWhite;
                    model.Of(look).AddFace((x, y, 0f), At(a, side, 1f), At(b, side, 1f), At(b, side + 1, 1f), At(a, side + 1, 1f));
                    model.Of(Look.DarkMetal).AddFace((-x, -y, 0f), At(a, side, 0.965f), At(b, side, 0.965f), At(b, side + 1, 0.965f), At(a, side + 1, 0.965f));
                }

                // Ribs stay where the plates are gone.
                for (int side = 0; side < Sides; side++)
                {
                    float turn = (side + 0.5f) * 2f * (float)Math.PI / Sides, x = (float)Math.Cos(turn), y = (float)Math.Sin(turn);
                    if (part > 0 || !isMissing(0, side)) foreach (float way in Two) Rib(a, side, x * way, y * way, way > 0f ? 0.955f : 0.89f);
                }
            }

            void Rib(Ring at, int side, float x, float y, float share)
            {
                var back = new Ring(at.Z + 0.07f, at.Radius, at.Y);
                model.Of(Look.CarRust).AddFace((x, y, 0f), At(at, side, share), At(back, side, share), At(back, side + 1, share), At(at, side + 1, share));
            }

            (float, float, float) At(Ring ring, int side, float share)
            {
                float turn = side * 2f * (float)Math.PI / Sides;
                return ((float)Math.Cos(turn) * ring.Radius * share, ring.Y + (float)Math.Sin(turn) * ring.Radius * share, ring.Z);
            }
        }

        /// <summary>The floor inside, and seats that are seen through the holes.</summary>
        private static void AddCabin(TownModel.Model model, float from, float to, float y, float radius, int seed)
        {
            float floor = y - radius * 0.5f;
            model.Of(Look.Rubber).AddBox(0f, floor - 0.05f, (from + to) / 2f, radius * 1.66f, 0.05f, to - from);
            for (float z = from + 0.4f; z < to - 0.3f; z += 0.95f)
            {
                foreach (float s in Two)
                {
                    if (MeshShape.Noise(seed + (int)(z * 10f) + (int)s) < 0.25f) continue;
                    model.Of(Look.CarBlue).AddBox(s * radius * 0.48f, floor, z, radius * 0.56f, 0.42f, 0.45f);
                    model.Of(Look.CarBlue).AddBox(s * radius * 0.48f, floor + 0.42f, z + 0.2f, radius * 0.56f, 0.6f, 0.13f);
                    model.Of(Look.Plaster).AddBox(s * radius * 0.48f, floor + 0.82f, z + 0.13f, radius * 0.42f, 0.18f, 0.02f);
                }
            }
        }

        private static void AddWindow(TownModel.Model model, float side, float radius, float y, float z, bool isBroken)
        {
            const float up = 0.32f, half = 0.13f, high = 0.19f;
            float At(float height) => side * ((float)Math.Sqrt(radius * radius - (height - y) * (height - y)) + 0.012f);
            float low = y + up - high, top = y + up + high;
            model.Of(isBroken ? Look.Rubber : Look.Glass).AddFace((side, 0.2f, 0f), (At(low), low, z - half), (At(low), low, z + half), (At(top), top, z + half), (At(top), top, z - half));
        }

        /// <summary>A plate between four corners that lie around it in order, with this thickness below them.</summary>
        private static void Slab(TownModel.Model model, Look look, (float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c, (float X, float Y, float Z) d, float thick)
        {
            MeshShape shape = model.Of(look);
            var corners = new[] { a, b, c, d };
            shape.AddFace((0f, 1f, 0f), a, b, c, d);
            shape.AddFace((0f, -1f, 0f), Below(a), Below(b), Below(c), Below(d));
            float middleX = (a.X + b.X + c.X + d.X) / 4f, middleZ = (a.Z + b.Z + c.Z + d.Z) / 4f;
            for (int i = 0; i < 4; i++)
            {
                (float X, float Y, float Z) from = corners[i], to = corners[(i + 1) % 4];
                shape.AddFace(((from.X + to.X) / 2f - middleX, 0f, (from.Z + to.Z) / 2f - middleZ), from, to, Below(to), Below(from));
            }

            (float, float, float) Below((float X, float Y, float Z) p) => (p.X, p.Y - thick, p.Z);
        }

        /// <summary>A thin beam from one place to another.</summary>
        private static void Bar(MeshShape shape, (float X, float Y, float Z) from, (float X, float Y, float Z) to, float thick)
        {
            float dx = to.X - from.X, dy = to.Y - from.Y, dz = to.Z - from.Z, length = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            (dx, dy, dz) = (dx / length, dy / length, dz / length);
            // Two directions across it. A beam that stands needs another one to start from.
            (float X, float Y, float Z) side = Math.Abs(dy) > 0.95f ? (1f, 0f, 0f) : Unit(dz, 0f, -dx);
            (float X, float Y, float Z) up = (side.Y * dz - side.Z * dy, side.Z * dx - side.X * dz, side.X * dy - side.Y * dx);
            foreach (((float X, float Y, float Z) face, (float X, float Y, float Z) across) in new[] { (side, up), (up, side) })
            {
                foreach (float s in Two)
                {
                    shape.AddFace((face.X * s, face.Y * s, face.Z * s), Corner(from, face, across, s, -1f), Corner(from, face, across, s, 1f), Corner(to, face, across, s, 1f), Corner(to, face, across, s, -1f));
                }
            }

            (float, float, float) Corner((float X, float Y, float Z) at, (float X, float Y, float Z) face, (float X, float Y, float Z) across, float s, float t)
            {
                float half = thick / 2f;
                return (at.X + (face.X * s + across.X * t) * half, at.Y + (face.Y * s + across.Y * t) * half, at.Z + (face.Z * s + across.Z * t) * half);
            }

            (float, float, float) Unit(float x, float y, float z)
            {
                float size = (float)Math.Sqrt(x * x + y * y + z * z);
                return (x / size, y / size, z / size);
            }
        }

        /// <summary>Leans to one side and lowers the stern, in degrees.</summary>
        private static void Tilt(TownModel.Model model, float roll, float pitch)
        {
            const float toRadians = (float)Math.PI / 180f;
            float cos = (float)Math.Cos(roll * toRadians), sin = (float)Math.Sin(roll * toRadians), slope = (float)Math.Tan(pitch * toRadians);
            foreach (MeshShape shape in model.Values)
            {
                for (int i = 0; i < shape.Positions.Count; i += 3)
                {
                    float x = shape.Positions[i], y = shape.Positions[i + 1];
                    shape.Positions[i] = x * cos + y * sin;
                    shape.Positions[i + 1] = -x * sin + y * cos + slope * shape.Positions[i + 2];
                }
            }
        }

        private static void Join(MeshShape into, MeshShape shape)
        {
            int first = into.Positions.Count / 3;
            into.Positions.AddRange(shape.Positions);
            into.Uvs.AddRange(shape.Uvs);
            foreach (int corner in shape.Triangles) into.Triangles.Add(first + corner);
        }
    }
}

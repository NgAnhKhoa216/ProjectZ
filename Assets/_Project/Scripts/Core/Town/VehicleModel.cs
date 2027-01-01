using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;

namespace ProjectZ.TownPlan
{
    /// <summary>Everything that can be driven, around its own middle on the ground, and looking along z.</summary>
    public static class VehicleModel
    {
        private static readonly float[] Sides = { -1f, 1f };

        /// <param name="kind">Which one.</param>
        /// <param name="paint">Of the body.</param>
        public static TownModel.Model Of(VehicleKind kind, Look paint)
        {
            switch (kind)
            {
                case VehicleKind.Sedan: return new Builder(kind, paint).Car(0, true);
                case VehicleKind.Pickup: return new Builder(kind, paint).Pickup();
                case VehicleKind.Van: return new Builder(kind, paint).Van();
                case VehicleKind.Truck: return new Builder(kind, paint).Truck();
                case VehicleKind.Motorbike: return new Builder(kind, paint).Motorbike();
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>A car at the side of the road that nobody drives any more.</summary>
        public static TownModel.Model Abandoned(Look paint, int seed) => new Builder(VehicleKind.Sedan, paint).Car(seed % 3, seed % 5 > 1);

        private sealed class Builder
        {
            private readonly TownModel.Model model = new TownModel.Model();
            private readonly Look paint;
            private readonly MeshShape body, dark, steel, rubber;

            /// <summary>Half the width, and half the length.</summary>
            private readonly float half, front;

            // Where the body begins to get narrower towards its ends, and by how much. The same above and below.
            private float straight = 1.45f, nose = 0.17f, waist = 0.62f, tuck = 0.16f;

            public Builder(VehicleKind kind, Look paint)
            {
                this.paint = paint;
                body = model.Of(paint);
                dark = model.Of(Look.DarkMetal);
                steel = model.Of(Look.MetalSheet);
                rubber = model.Of(Look.Rubber);
                VehicleSpec spec = VehicleSpec.Of(kind);
                half = spec.Width / 2f;
                front = spec.Length / 2f;
            }

            /// <summary>The outer side of the body at a place.</summary>
            private float Side(float z, float y)
            {
                float end = Math.Max(0f, (Math.Abs(z) - straight) / (front - straight)), away = y - waist;
                return half - 0.015f - nose * end * end - tuck * away * away * (away > 0f ? 1f : 0.7f);
            }

            private static Func<float, float, float> Flat(float x) => (z, y) => x;

            private Func<float, float, float> Out(float more) => (z, y) => Side(z, y) + more;

            /// <summary>A plate on both sides that follows the body.</summary>
            private void Plate(MeshShape shape, float more, params (float, float)[] outline) => shape.AddProfile(outline, Out(more), Out(more - 0.04f));

            /// <summary>A straight piece between two points, seen from the side.</summary>
            private static (float, float)[] Beam(float z0, float y0, float z1, float y1, float thick)
            {
                float dz = z1 - z0, dy = y1 - y0, length = (float)Math.Sqrt(dz * dz + dy * dy);
                (float Z, float Y) n = (-dy / length * thick / 2f, dz / length * thick / 2f);
                return new[] { (z0 - n.Z, y0 - n.Y), (z1 - n.Z, y1 - n.Y), (z1 + n.Z, y1 + n.Y), (z0 + n.Z, y0 + n.Y) };
            }

            private static IEnumerable<(float, float)> Arc(float z, float y, float radius, float fromDegrees, float toDegrees, int steps)
            {
                for (int i = 0; i <= steps; i++)
                {
                    double angle = (fromDegrees + (toDegrees - fromDegrees) * i / steps) * Math.PI / 180.0;
                    yield return (z + radius * (float)Math.Cos(angle), y + radius * (float)Math.Sin(angle));
                }
            }

            /// <summary>The lower edge from the back to the front, with a round opening for every wheel.</summary>
            private static IEnumerable<(float, float)> Sill(float back, float ahead, float bottom, float radius, float height, params float[] wheels)
            {
                yield return (back, bottom);
                float lower = (float)(Math.Asin(Math.Max(-1f, (bottom - height) / radius)) * 180.0 / Math.PI);
                foreach (float wheel in wheels.OrderBy(z => z)) foreach ((float, float) point in Arc(wheel, height, radius, 180f - lower, lower, 10)) yield return point;
                yield return (ahead, bottom);
            }

            /// <summary>Tyres, rims with spokes, and the dark inside of the arches.</summary>
            private void Wheels(float radius, float wide, float arch, int spokes, params float[] places)
            {
                float x = half - 0.05f;
                foreach (float z in places)
                {
                    foreach (float side in Sides)
                    {
                        float middle = side * (x - wide / 2f);
                        rubber.AddCylinder(middle, radius, z, radius, wide * 0.72f, 0, 20);
                        // The shoulders are rounder than the tread.
                        rubber.AddCylinder(middle, radius, z, radius * 0.93f, wide, 0, 20);
                        steel.AddCylinder(middle, radius, z, radius * 0.66f, wide + 0.006f, 0, 16);
                        dark.AddCylinder(middle, radius, z, radius * 0.57f, wide + 0.012f, 0, 16);
                        steel.AddCylinder(middle, radius, z, radius * 0.17f, wide + 0.04f, 0, 8);
                    }

                    for (int i = 0; i < spokes; i++)
                    {
                        double angle = i * 2.0 * Math.PI / spokes + 0.3;
                        float dz = (float)Math.Cos(angle), dy = (float)Math.Sin(angle);
                        steel.AddProfile(Beam(z + dz * radius * 0.1f, radius + dy * radius * 0.1f, z + dz * radius * 0.6f, radius + dy * radius * 0.6f, radius * 0.17f), Flat(x + 0.014f), Flat(x));
                    }

                    dark.AddBox(0f, radius * 0.7f, z, (x - wide) * 2f, arch, arch * 2.1f);
                }
            }

            /// <summary>A lip around the arch of a wheel.</summary>
            private void Flare(MeshShape shape, float z, float height, float radius, float thick, float more) =>
                Plate(shape, more, Arc(z, height, radius + thick, -8f, 188f, 12).Concat(Arc(z, height, radius, 188f, -8f, 12)).ToArray());

            /// <summary>Glass with pillars and a roof.</summary>
            /// <param name="low">Height of its lower edge.</param>
            /// <param name="high">Height of its upper edge.</param>
            /// <param name="z">Front below, front above, back above and back below.</param>
            /// <param name="pillars">Lower and upper place of those between the doors.</param>
            private void Cabin(float low, float high, (float A, float B, float C, float D) z, params (float Low, float High)[] pillars)
            {
                const float lean = 0.34f;
                float wide = half - 0.1f;
                Func<float, float, float> glassSide = (_, y) => wide - (y - low) * lean;
                Func<float, float, float> Over(float more) => (a, y) => glassSide(a, y) + more;
                model.Of(Look.Glass).AddProfile(new[] { (z.A, low - 0.04f), (z.B, high), (z.C, high), (z.D, low - 0.04f) }, glassSide);
                // The roof is thin at its edges and a little round.
                float length = z.B - z.C;
                body.AddProfile(new[] { (z.B + 0.05f, high - 0.035f), (z.B - 0.04f, high + 0.012f), (z.B - length * 0.3f, high + 0.045f), (z.C + length * 0.3f, high + 0.045f), (z.C + 0.03f, high + 0.01f), (z.C - 0.06f, high - 0.035f) },
                    (a, y) => glassSide(a, high) + 0.014f - Math.Max(0f, y - high) * 1.6f);
                Pillar(z.A + 0.03f, z.B + 0.02f, 0.075f);
                Pillar(z.D - 0.03f, z.C - 0.02f, 0.13f);
                foreach ((float a, float b) in pillars) Pillar(a, b, 0.07f);
                // Rubber below the windows, and wipers.
                dark.AddProfile(new[] { (z.A - 0.06f, low - 0.022f), (z.A - 0.06f, low + 0.006f), (z.D + 0.06f, low + 0.006f), (z.D + 0.06f, low - 0.022f) }, Over(0.02f), Over(-0.03f));
                foreach (float side in Sides) dark.AddBox(side * 0.3f - 0.1f, low - 0.005f, z.A + 0.01f, 0.5f, 0.016f, 0.02f);

                void Pillar(float below, float above, float thick)
                {
                    body.AddProfile(new[] { (below - thick / 2f, low - 0.05f), (below + thick / 2f, low - 0.05f), (above + thick / 2f, high - 0.01f), (above - thick / 2f, high - 0.01f) }, Over(0.013f), Over(-0.05f));
                }
            }

            private void Mirrors(float z, float y)
            {
                foreach (float side in Sides)
                {
                    dark.AddBox(side * (half - 0.05f), y + 0.02f, z, 0.1f, 0.03f, 0.05f);
                    body.AddBox(side * (half + 0.055f), y, z + 0.01f, 0.13f, 0.11f, 0.09f, (0.01f, 0.018f));
                    model.Of(Look.Glass).AddBox(side * (half + 0.055f), y + 0.015f, z - 0.038f, 0.105f, 0.08f, 0.01f);
                }
            }

            /// <summary>The gaps around a door, and its handle.</summary>
            private void Door(float back, float ahead, float bottom, float top, float handle)
            {
                const float gap = 0.014f;
                Plate(dark, 0.003f, Beam(back, bottom, back, top, gap));
                Plate(dark, 0.003f, Beam(ahead, bottom, ahead, top, gap));
                Plate(dark, 0.003f, Beam(back, bottom, ahead, bottom, gap));
                Plate(steel, 0.022f, Beam(handle - 0.07f, top - 0.12f, handle + 0.07f, top - 0.12f, 0.026f));
            }

            /// <summary>A part of the face or the back: as wide as the body there.</summary>
            private void Across(MeshShape shape, float end, float bottom, float height, float narrower, float thick = 0.05f) =>
                shape.AddBox(0f, bottom, end, (Side(end, bottom) - narrower) * 2f, height, thick);

            private void NumberPlate(float end, float y) => model.Of(Look.RoadLine).AddBox(0f, y, end, 0.46f, 0.11f, 0.02f);

            /// <param name="shape">0 has a boot, 1 a steep tail, and 2 a long roof.</param>
            /// <param name="isWhole">Otherwise it was left with its bonnet open and a wheel missing.</param>
            public TownModel.Model Car(int shape, bool isWhole)
            {
                const float arch = 0.4f, radius = 0.33f, axle = 1.36f;
                float deck = shape == 0 ? 0.93f : 0.95f;
                body.AddProfile(Sill(-2.1f, 2.1f, 0.25f, arch, radius, -axle, axle).Concat(new[]
                {
                    (2.17f, 0.32f), (2.19f, 0.5f), (2.15f, 0.62f), (2.06f, 0.7f), (1.85f, 0.765f), (1.45f, 0.83f), (1.02f, 0.885f),
                    (0.4f, 0.9f), (-0.5f, 0.91f), (-1.4f, 0.92f), (-1.6f, deck), (-2f, deck - 0.015f), (-2.12f, 0.87f), (-2.16f, 0.7f), (-2.19f, 0.52f), (-2.17f, 0.32f)
                }).ToArray(), Side);
                if (shape == 0) Cabin(0.9f, 1.4f, (1.03f, 0.3f, -0.82f, -1.52f), (-0.2f, -0.22f));
                else if (shape == 1) Cabin(0.9f, 1.42f, (1.03f, 0.3f, -1.42f, -1.92f), (-0.2f, -0.22f), (-1.12f, -1.1f));
                else Cabin(0.9f, 1.42f, (1.03f, 0.3f, -1.86f, -2.08f), (-0.2f, -0.22f), (-1.12f, -1.1f));
                if (shape == 2) foreach (float side in Sides) dark.AddBox(side * 0.5f, 1.47f, -0.75f, 0.035f, 0.04f, 1.9f, (0f, 0.06f));
                foreach (float z in new[] { -axle, axle }) Flare(body, z, radius, arch, 0.035f, 0.018f);
                Door(-0.18f, 0.9f, 0.34f, 0.9f, -0.03f);
                Door(-1.04f, -0.2f, 0.34f, 0.9f, -0.9f);
                // A line along the side, and black sills.
                Plate(dark, 0.012f, (-0.92f, 0.52f), (0.92f, 0.52f), (0.92f, 0.56f), (-0.92f, 0.56f));
                Plate(dark, 0.006f, (-0.92f, 0.245f), (0.92f, 0.245f), (0.92f, 0.31f), (-0.92f, 0.31f));
                // The bonnet and the boot lid.
                dark.AddProfile(new[] { (1.03f, 0.888f), (1.06f, 0.886f), (1.06f, 0.87f), (1.03f, 0.87f) }, (z, y) => Side(z, y) - 0.03f);
                (float Z, float Y)[] edge = { (1.05f, 0.884f), (1.45f, 0.833f), (1.85f, 0.768f), (2.04f, 0.71f) };
                for (int i = 0; i < 3; i++) dark.AddProfile(Beam(edge[i].Z, edge[i].Y, edge[i + 1].Z, edge[i + 1].Y, 0.01f), (z, y) => 0.8f - (z - 1f) * 0.1f, (z, y) => 0.788f - (z - 1f) * 0.1f);
                Face(0.55f, 0.13f, 0.4f);
                // The tail: lamps around the corners, a lid and an exhaust.
                model.Of(Look.Hydrant).AddProfile(new[] { (-1.98f, 0.66f), (-2.168f, 0.66f), (-2.145f, 0.83f), (-2f, 0.83f) }, Out(0.006f), Flat(0.42f));
                model.Of(Look.Trim).AddProfile(new[] { (-2.1f, 0.7f), (-2.172f, 0.7f), (-2.168f, 0.74f), (-2.1f, 0.74f) }, Flat(0.52f), Flat(0.43f));
                NumberPlate(-2.17f, 0.69f);
                Bumper(-1f, 0.34f, 0.18f);
                steel.AddCylinder(0.5f, 0.24f, -2.15f, 0.035f, 0.2f, 2, 8);
                Mirrors(0.74f, 0.93f);
                dark.AddProfile(Beam(-0.7f, 1.42f, -0.95f, 1.62f, 0.014f), Flat(0.007f));
                dark.AddBox(0f, 0.2f, 0f, 1.2f, 0.2f, 3.9f);
                if (isWhole)
                {
                    Wheels(radius, 0.21f, 0.36f, 5, axle, -axle);
                    return model;
                }

                Wheels(radius, 0.21f, 0.36f, 5, axle);
                foreach (float z in new[] { -axle })
                {
                    rubber.AddCylinder(half - 0.15f, radius, z, radius, 0.2f, 0, 18);
                    steel.AddCylinder(half - 0.15f, radius, z, radius * 0.62f, 0.215f, 0, 12);
                    steel.AddCylinder(-half + 0.2f, radius, z, 0.13f, 0.06f, 0, 10);
                    dark.AddBox(-half + 0.35f, 0f, z + 0.1f, 0.3f, 0.28f, 0.3f);
                    dark.AddBox(0f, 0.23f, z, 1.3f, 0.36f, 0.75f);
                }

                // The engine was of no use to anybody.
                body.AddProfile(Beam(1.06f, 0.9f, 1.5f, 1.72f, 0.03f), Flat(0.74f));
                dark.AddProfile(Beam(1.5f, 0.84f, 1.36f, 1.44f, 0.015f), Flat(0.6f), Flat(0.585f));
                dark.AddBox(0f, 0.8f, 1.5f, 1.3f, 0.04f, 0.75f);
                steel.AddBox(0.1f, 0.83f, 1.48f, 0.5f, 0.07f, 0.45f, (0.04f, 0.04f));
                rubber.AddBox(-0.45f, 0.83f, 1.3f, 0.2f, 0.1f, 0.26f);
                return model;
            }

            /// <summary>Lamps around the corners, a grille with bars, a bumper and a number.</summary>
            private void Face(float lamps, float height, float inner)
            {
                float end = front - 0.03f;
                model.Of(Look.Trim).AddProfile(new[] { (end - 0.25f, lamps + 0.01f), (end, lamps), (end - 0.035f, lamps + height), (end - 0.2f, lamps + height) }, Out(0.006f), Flat(inner));
                dark.AddProfile(new[] { (end - 0.25f, lamps - 0.012f), (end + 0.008f, lamps - 0.012f), (end + 0.008f, lamps + 0.004f), (end - 0.25f, lamps + 0.004f) }, Out(0.01f), Flat(inner - 0.02f));
                foreach (float side in Sides) steel.AddCylinder(side * (inner + 0.13f), lamps + height * 0.5f, end - 0.012f, height * 0.36f, 0.03f, 2, 12);
                dark.AddBox(0f, lamps + 0.005f, end - 0.03f, inner * 2f - 0.03f, height, 0.07f, (0f, 0.02f));
                for (int i = 0; i < 3; i++) steel.AddBox(0f, lamps + 0.02f + i * height * 0.33f, end + 0.005f - i * 0.006f, inner * 2f - 0.06f, 0.014f, 0.02f);
                Bumper(1f, lamps - 0.21f, 0.17f);
                NumberPlate(end + 0.06f, lamps - 0.17f);
            }

            /// <summary>Goes around both corners.</summary>
            private void Bumper(float end, float bottom, float height)
            {
                float z = front - 0.02f;
                (float, float)[] outline = { (z - 0.42f, bottom + 0.03f), (z - 0.02f, bottom), (z + 0.035f, bottom + height * 0.3f), (z + 0.03f, bottom + height * 0.85f), (z - 0.03f, bottom + height), (z - 0.42f, bottom + height - 0.02f) };
                dark.AddProfile(outline.Select(point => (point.Item1 * end, point.Item2)).ToArray(), Out(0.014f));
            }

            public TownModel.Model Pickup()
            {
                const float arch = 0.49f, radius = 0.4f, ahead = 1.62f, back = -1.55f, cab = -0.72f;
                straight = 1.7f;
                nose = 0.13f;
                waist = 0.8f;
                body.AddProfile(Sill(cab, 2.42f, 0.42f, arch, radius, ahead).Concat(new[]
                {
                    (2.5f, 0.5f), (2.52f, 0.72f), (2.48f, 0.93f), (2.38f, 1f), (1.9f, 1.05f), (1.1f, 1.09f), (cab, 1.11f)
                }).ToArray(), Side);
                Cabin(1.09f, 1.66f, (1.14f, 0.55f, -0.5f, -0.68f), (-0.1f, -0.1f));
                // The bed: two sides with an arch, a floor, a tailgate and a rail.
                body.AddProfile(Sill(-2.48f, cab - 0.03f, 0.5f, arch, radius, back).Concat(new[] { (cab - 0.03f, 1.08f), (-2.48f, 1.08f) }).ToArray(), Side, Out(-0.1f));
                dark.AddProfile(new[] { (-2.5f, 1.075f), (cab - 0.03f, 1.075f), (cab - 0.03f, 1.1f), (-2.5f, 1.1f) }, Out(0.01f), Out(-0.11f));
                dark.AddBox(0f, 0.72f, -1.6f, 1.72f, 0.04f, 1.75f);
                for (int i = 0; i < 7; i++) steel.AddBox(-0.66f + i * 0.22f, 0.755f, -1.6f, 0.05f, 0.014f, 1.7f);
                foreach (float side in Sides) dark.AddBox(side * 0.74f, 0.74f, back, 0.26f, 0.2f, 0.95f, (0.03f, 0.2f));
                Across(body, -2.48f, 0.55f, 0.53f, 0f, 0.07f);
                Across(dark, -2.52f, 0.92f, 0.05f, 0.62f, 0.02f);
                model.Of(Look.Hydrant).AddProfile(new[] { (-2.3f, 0.72f), (-2.525f, 0.72f), (-2.525f, 1.02f), (-2.3f, 1.02f) }, Out(0.008f), Out(-0.1f));
                // Something was left in it.
                model.Of(Look.Planks).AddBox(0.4f, 0.77f, -1.95f, 0.55f, 0.36f, 0.55f);
                rubber.AddCylinder(-0.4f, 0.88f, -1.85f, 0.36f, 0.22f, 1, 18);
                steel.AddCylinder(-0.4f, 0.885f, -1.85f, 0.22f, 0.225f, 1, 12);
                // A bar with lamps behind the cabin.
                foreach (float side in Sides) dark.AddCylinder(side * 0.74f, 1.42f, -0.84f, 0.035f, 0.72f, 1, 8);
                dark.AddCylinder(0f, 1.76f, -0.84f, 0.035f, 1.54f, 0, 8);
                foreach (float x in new[] { -0.45f, -0.15f, 0.15f, 0.45f })
                {
                    dark.AddCylinder(x, 1.84f, -0.83f, 0.075f, 0.08f, 2, 10);
                    model.Of(Look.Trim).AddCylinder(x, 1.84f, -0.8f, 0.06f, 0.06f, 2, 10);
                }

                Flare(dark, ahead, radius, arch, 0.07f, 0.035f);
                Flare(dark, back, radius, arch, 0.07f, 0.035f);
                Door(-0.66f, 0.98f, 0.52f, 1.09f, -0.5f);
                Face(0.72f, 0.2f, 0.55f);
                // Bars in front of the grille.
                foreach (float x in new[] { -0.42f, 0.42f }) dark.AddBox(x, 0.5f, 2.58f, 0.05f, 0.5f, 0.06f);
                foreach (float y in new[] { 0.66f, 0.94f }) dark.AddCylinder(0f, y, 2.59f, 0.025f, 1.1f, 0, 8);
                Bumper(-1f, 0.48f, 0.16f);
                NumberPlate(-2.57f, 0.5f);
                foreach (float side in Sides) dark.AddBox(side * 0.94f, 0.38f, 0.1f, 0.2f, 0.05f, 1.7f);
                steel.AddCylinder(0.62f, 0.38f, -2.35f, 0.04f, 0.4f, 2, 8);
                dark.AddProfile(Beam(0.9f, 1.09f, 0.75f, 1.9f, 0.014f), Flat(0.82f), Flat(0.806f));
                dark.AddBox(0f, 0.36f, 0f, 1.1f, 0.24f, 4.6f);
                Mirrors(0.86f, 1.16f);
                Wheels(radius, 0.27f, 0.42f, 6, ahead, back);
                return model;
            }

            public TownModel.Model Van()
            {
                const float arch = 0.45f, radius = 0.36f, ahead = 1.62f, back = -1.58f;
                straight = 1.9f;
                nose = 0.14f;
                waist = 1f;
                tuck = 0.1f;
                body.AddProfile(Sill(-2.46f, 2.4f, 0.32f, arch, radius, ahead, back).Concat(new[]
                {
                    (2.5f, 0.42f), (2.52f, 0.66f), (2.48f, 0.84f), (2.34f, 0.98f), (1.9f, 1.13f), (1.72f, 1.18f), (1.16f, 1.95f), (1.02f, 2.06f), (0.7f, 2.11f),
                    (-2.1f, 2.11f), (-2.36f, 2.06f), (-2.46f, 1.9f), (-2.52f, 1.1f), (-2.52f, 0.42f)
                }).ToArray(), Side);
                MeshShape glass = model.Of(Look.Glass);
                glass.AddProfile(new[] { (1.74f, 1.185f), (1.19f, 1.94f), (1.14f, 1.92f), (1.68f, 1.16f) }, (z, y) => Side(z, y) - 0.09f);
                dark.AddProfile(new[] { (1.76f, 1.15f), (1.735f, 1.2f), (1.7f, 1.18f), (1.72f, 1.14f) }, (z, y) => Side(z, y) - 0.05f);
                foreach (float side in Sides) dark.AddBox(side * 0.32f - 0.1f, 1.2f, 1.735f, 0.6f, 0.016f, 0.02f);
                // Windows of the doors, rails of the sliding door, and the folds of the sheet metal.
                Plate(glass, 0.006f, (1.52f, 1.2f), (1.05f, 1.84f), (0.42f, 1.84f), (0.42f, 1.2f));
                Plate(dark, 0.011f, Beam(1.2f, 1.2f, 1.2f, 1.63f, 0.025f));
                Door(0.34f, 1.56f, 0.42f, 1.2f, 0.5f);
                Door(-1.02f, 0.3f, 0.42f, 1.95f, 0.14f);
                Plate(dark, 0.01f, Beam(-2.3f, 1.22f, 0.3f, 1.22f, 0.035f));
                Plate(body, 0.014f, (-2.3f, 1.34f), (-1.14f, 1.34f), (-1.14f, 1.84f), (-2.3f, 1.84f));
                Plate(body, 0.014f, (-0.92f, 1.34f), (0.2f, 1.34f), (0.2f, 1.84f), (-0.92f, 1.84f));
                Plate(dark, 0.014f, Beam(-1.08f, 0.62f, 1.1f, 0.62f, 0.07f));
                foreach (float z in new[] { ahead, back }) Flare(body, z, radius, arch, 0.045f, 0.022f);
                Face(0.66f, 0.19f, 0.52f);
                // Two doors in the back with windows, hinges and a ladder.
                Across(dark, -2.515f, 0.5f, 1.45f, 0.995f, 0.03f);
                foreach (float side in Sides)
                {
                    glass.AddBox(side * 0.45f, 1.3f, -2.5f, 0.6f, 0.48f, 0.05f);
                    foreach (float y in new[] { 0.7f, 1.15f, 1.8f }) steel.AddBox(side * 0.88f, y, -2.52f, 0.07f, 0.06f, 0.04f);
                    model.Of(Look.Hydrant).AddBox(side * 0.88f, 0.85f, -2.515f, 0.1f, 0.28f, 0.04f);
                }

                foreach (float x in new[] { 0.3f, 0.62f }) steel.AddCylinder(x, 1.45f, -2.6f, 0.016f, 1.35f, 1, 6);
                for (int i = 0; i < 5; i++) steel.AddCylinder(0.46f, 0.9f + i * 0.27f, -2.6f, 0.014f, 0.32f, 0, 6);
                steel.AddBox(-0.12f, 1f, -2.535f, 0.03f, 0.18f, 0.03f);
                Bumper(-1f, 0.36f, 0.17f);
                NumberPlate(-2.535f, 0.57f);
                // A rack with a few planks.
                foreach (float z in new[] { -1.9f, -0.9f, 0.1f })
                {
                    dark.AddBox(0f, 2.17f, z, 1.6f, 0.035f, 0.05f);
                    foreach (float side in Sides) dark.AddBox(side * 0.76f, 2.09f, z, 0.05f, 0.1f, 0.07f);
                }

                for (int i = 0; i < 3; i++) model.Of(Look.Planks).AddBox(-0.45f + i * 0.17f, 2.205f, -0.9f + i * 0.06f, 0.15f, 0.04f, 2.6f);
                dark.AddBox(0f, 0.28f, 0f, 1.2f, 0.22f, 4.5f);
                steel.AddCylinder(0.6f, 0.3f, -2.45f, 0.04f, 0.3f, 2, 8);
                Mirrors(1.34f, 1.3f);
                Wheels(radius, 0.23f, 0.4f, 7, ahead, back);
                return model;
            }

            public TownModel.Model Truck()
            {
                const float radius = 0.5f, ahead = 2.55f;
                // Only the cabin gets narrower in front.
                straight = 3.2f;
                nose = 0.1f;
                waist = 1.3f;
                tuck = 0.03f;
                MeshShape glass = model.Of(Look.Glass);
                body.AddProfile(Sill(1.72f, 3.42f, 0.62f, 0.62f, radius, ahead).Concat(new[]
                {
                    (3.56f, 0.7f), (3.58f, 1.2f), (3.55f, 1.5f), (3.38f, 2.28f), (3.22f, 2.42f), (2.9f, 2.48f), (1.9f, 2.48f), (1.74f, 2.4f), (1.72f, 2.2f)
                }).ToArray(), Side);
                glass.AddProfile(new[] { (3.565f, 1.5f), (3.405f, 2.24f), (3.35f, 2.23f), (3.5f, 1.48f) }, (z, y) => Side(z, y) - 0.12f);
                dark.AddBox(0f, 1.48f, 3.555f, 0.05f, 0.78f, 0.05f, (0f, 0f));
                foreach (float side in Sides) dark.AddBox(side * 0.45f, 1.5f, 3.585f, 0.7f, 0.018f, 0.02f);
                Plate(glass, 0.006f, (3.32f, 1.5f), (3.2f, 2.16f), (2.3f, 2.16f), (2.3f, 1.5f));
                Plate(dark, 0.012f, Beam(3.02f, 1.5f, 3.02f, 2.16f, 0.03f));
                Door(2.2f, 3.4f, 1.14f, 1.5f, 2.38f);
                Plate(dark, 0.003f, Beam(2.2f, 1.5f, 2.2f, 2.3f, 0.014f));
                // A grille with bars, round lamps, a heavy bumper and steps.
                dark.AddBox(0f, 0.95f, 3.57f, 1.2f, 0.46f, 0.05f);
                for (int i = 0; i < 6; i++) steel.AddBox(0f, 0.98f + i * 0.075f, 3.6f, 1.14f, 0.022f, 0.02f);
                foreach (float side in Sides)
                {
                    dark.AddBox(side * 0.88f, 0.95f, 3.555f, 0.42f, 0.32f, 0.06f);
                    steel.AddCylinder(side * 0.88f, 1.11f, 3.58f, 0.145f, 0.05f, 2, 16);
                    model.Of(Look.Trim).AddCylinder(side * 0.88f, 1.11f, 3.6f, 0.12f, 0.04f, 2, 16);
                    model.Of(Look.RoadLine).AddBox(side * 1.1f, 1.3f, 3.5f, 0.1f, 0.07f, 0.1f);
                    dark.AddBox(side * 1.08f, 0.52f, 1.86f, 0.2f, 0.05f, 0.36f);
                    dark.AddBox(side * 1.08f, 0.8f, 1.86f, 0.2f, 0.05f, 0.36f);
                    dark.AddProfile(Beam(3.3f, 1.9f, 3.62f, 2.02f, 0.03f), Flat(1.16f), Flat(1.13f));
                    dark.AddBox(side * 1.26f, 1.6f, 3.6f, 0.17f, 0.42f, 0.06f, (0.02f, 0.01f));
                    // Mudguards behind, and flaps.
                    dark.AddProfile(Arc(-1.5f, radius, 0.58f, 20f, 160f, 8).Concat(Arc(-1.5f, radius, 0.55f, 160f, 20f, 8)).ToArray(), Flat(1.18f), Flat(0.6f));
                    dark.AddProfile(Arc(-2.75f, radius, 0.58f, 20f, 160f, 8).Concat(Arc(-2.75f, radius, 0.55f, 160f, 20f, 8)).ToArray(), Flat(1.18f), Flat(0.6f));
                    rubber.AddBox(side * 0.9f, 0.18f, -3.38f, 0.5f, 0.5f, 0.02f);
                    model.Of(Look.Hydrant).AddBox(side * 0.95f, 0.72f, -3.58f, 0.34f, 0.12f, 0.05f);
                }

                dark.AddBox(0f, 0.55f, 3.56f, 2.24f, 0.3f, 0.2f, (0.02f, 0.03f));
                foreach (float x in new[] { -0.6f, 0.6f }) dark.AddBox(x, 0.5f, 3.7f, 0.08f, 0.5f, 0.06f);
                NumberPlate(3.67f, 0.6f);
                foreach (float x in new[] { -0.7f, -0.35f, 0f, 0.35f, 0.7f }) model.Of(Look.RoadLine).AddBox(x, 2.46f, 3.12f, 0.12f, 0.06f, 0.08f, (0.01f, 0.02f));
                // The frame with what hangs on it: tank, battery box, spare wheel and a tall exhaust.
                foreach (float side in Sides) dark.AddBox(side * 0.42f, 0.66f, -0.6f, 0.1f, 0.22f, 5.7f);
                for (int i = 0; i < 6; i++) dark.AddBox(0f, 0.7f, 1.6f - i * 0.95f, 0.8f, 0.14f, 0.1f);
                steel.AddCylinder(-0.94f, 0.6f, 0.72f, 0.28f, 1.05f, 2, 16);
                foreach (float z in new[] { 0.4f, 1.04f }) dark.AddCylinder(-0.94f, 0.6f, z, 0.29f, 0.05f, 2, 16);
                dark.AddBox(0.92f, 0.42f, 0.4f, 0.42f, 0.4f, 0.7f);
                steel.AddCylinder(1.02f, 1.7f, 1.55f, 0.075f, 2.1f, 1, 10);
                dark.AddCylinder(1.02f, 1.7f, 1.55f, 0.11f, 0.9f, 1, 10);
                dark.AddCylinder(0f, 0.72f, -3.35f, 0.07f, 0.7f, 0, 8);
                Load();
                Wheels(radius, 0.3f, 0.5f, 8, ahead, -1.5f, -2.75f);
                // The second tyre of every pair behind.
                foreach (float z in new[] { -1.5f, -2.75f }) foreach (float side in Sides) rubber.AddCylinder(side * 0.66f, radius, z, radius, 0.26f, 0, 16);
                return model;
            }

            /// <summary>Boards, and canvas over round hoops.</summary>
            private void Load()
            {
                const float middle = -1.1f, length = 4.9f, side = 1.17f, low = 1f, high = 1.95f;
                MeshShape planks = model.Of(Look.Planks);
                planks.AddBox(0f, 0.9f, middle, 2.38f, 0.1f, length);
                foreach (float x in Sides)
                {
                    for (int i = 0; i < 3; i++) planks.AddBox(x * side, low + 0.01f + i * 0.17f, middle, 0.045f, 0.155f, length);
                    for (int i = 0; i < 5; i++) dark.AddBox(x * (side + 0.012f), 0.92f, middle - 2.3f + i * 1.15f, 0.05f, 0.62f, 0.07f);
                }

                for (int i = 0; i < 3; i++) planks.AddBox(0f, low + 0.01f + i * 0.17f, middle - length / 2f, 2.3f, 0.155f, 0.045f);
                MeshShape canvas = model.Of(paint == Look.ArmyGreen ? Look.ArmyGreen : Look.Goods);
                var arch = new List<(float X, float Y)> { (1.14f, low + 0.5f), (1.14f, high) };
                for (int i = 1; i < 6; i++) arch.Add((1.14f * (float)Math.Cos(i * Math.PI / 12.0), high + 0.62f * (float)Math.Sin(i * Math.PI / 12.0)));
                arch.Add((0f, high + 0.64f));
                foreach (float x in Sides)
                {
                    for (int i = 0; i < arch.Count - 1; i++)
                    {
                        (float X, float Y) a = arch[i], b = arch[i + 1];
                        // Between two hoops it hangs down a little.
                        const int parts = 8;
                        for (int k = 0; k < parts; k++)
                        {
                            float z0 = middle - length / 2f + k * length / parts, z1 = z0 + length / parts;
                            float s0 = k % 2 == 0 ? 1f : 0.965f, s1 = k % 2 == 0 ? 0.965f : 1f;
                            canvas.AddFace((x * (b.Y - a.Y), a.X - b.X + 0.001f, 0f), (x * a.X * s0, Sag(a.Y, s0), z0), (x * b.X * s0, Sag(b.Y, s0), z0), (x * b.X * s1, Sag(b.Y, s1), z1), (x * a.X * s1, Sag(a.Y, s1), z1));
                        }
                    }

                    foreach (float end in Sides)
                    {
                        for (int i = 0; i < arch.Count - 1; i++) (end > 0f ? canvas : dark).AddFace((0f, 0f, end), (0f, low + 0.5f, middle + end * length / 2f), (x * arch[i].X, arch[i].Y, middle + end * length / 2f), (x * arch[i + 1].X, arch[i + 1].Y, middle + end * length / 2f));
                    }
                }

                float Sag(float y, float share) => y <= high ? y : high + (y - high) * (1f - (1f - share) * 3f);
            }

            /// <summary>A flat ring around the axle of a wheel.</summary>
            private static void Ring(MeshShape shape, float z, float y, float inner, float outer, float thick, int parts)
            {
                for (int i = 0; i < parts; i++)
                {
                    float from = i * 360f / parts, to = (i + 1) * 360f / parts;
                    shape.AddProfile(Arc(z, y, outer, from, to, 1).Concat(Arc(z, y, inner, to, from, 1)).ToArray(), Flat(thick));
                }
            }

            public TownModel.Model Motorbike()
            {
                const float radius = 0.33f, ahead = 0.74f, back = -0.7f;
                foreach (float z in new[] { ahead, back })
                {
                    float thick = z > 0f ? 0.05f : 0.068f;
                    Ring(rubber, z, radius, 0.235f, radius, thick, 20);
                    Ring(steel, z, radius, 0.21f, 0.238f, thick * 0.75f, 20);
                    steel.AddCylinder(0f, radius, z, 0.045f, 0.16f, 0, 10);
                    Ring(steel, z, radius, 0.08f, 0.13f, 0.062f, 12);
                    for (int i = 0; i < 10; i++)
                    {
                        double angle = i * Math.PI / 5.0;
                        steel.AddProfile(Beam(z, radius, z + 0.22f * (float)Math.Cos(angle), radius + 0.22f * (float)Math.Sin(angle), 0.012f), Flat(0.014f));
                    }

                    // A mudguard close to the tyre.
                    body.AddProfile(Arc(z, radius, 0.385f, z > 0f ? 50f : 35f, z > 0f ? 160f : 130f, 7).Concat(Arc(z, radius, 0.36f, z > 0f ? 160f : 130f, z > 0f ? 50f : 35f, 7)).ToArray(), Flat(0.085f));
                }

                // The frame, the engine with cooling fins, and a chain.
                dark.AddProfile(Beam(0.42f, 0.84f, 0.3f, 0.3f, 0.045f), Flat(0.05f));
                dark.AddProfile(Beam(0.3f, 0.3f, -0.28f, 0.28f, 0.045f), Flat(0.07f), Flat(0.03f));
                dark.AddProfile(Beam(0.42f, 0.8f, -0.4f, 0.64f, 0.05f), Flat(0.05f));
                dark.AddProfile(Beam(-0.22f, 0.34f, back, radius, 0.05f), Flat(0.12f), Flat(0.085f));
                dark.AddProfile(Beam(-0.28f, 0.28f, -0.4f, 0.64f, 0.045f), Flat(0.07f), Flat(0.03f));
                steel.AddProfile(Beam(-0.5f, 0.66f, -0.64f, 0.36f, 0.05f), Flat(0.135f), Flat(0.09f));
                dark.AddProfile(new[] { (0.2f, 0.26f), (0.25f, 0.4f), (0.1f, 0.5f), (-0.2f, 0.46f), (-0.24f, 0.3f), (-0.1f, 0.22f) }, Flat(0.13f));
                steel.AddCylinder(0f, 0.36f, -0.06f, 0.105f, 0.3f, 0, 14);
                for (int i = 0; i < 6; i++) steel.AddProfile(Beam(0.02f + i * 0.012f, 0.47f + i * 0.033f, 0.2f + i * 0.012f, 0.43f + i * 0.033f, 0.016f), Flat(0.1f));
                dark.AddProfile(new[] { (0.07f, 0.48f), (0.18f, 0.455f), (0.23f, 0.64f), (0.12f, 0.665f) }, Flat(0.075f));
                dark.AddProfile(Beam(-0.1f, 0.4f, back, 0.37f, 0.02f), Flat(0.098f), Flat(0.085f));
                // Two pipes from the engine to the back.
                steel.AddProfile(Beam(0.2f, 0.56f, 0.34f, 0.44f, 0.04f), Flat(0.1f), Flat(0.06f));
                steel.AddProfile(Beam(0.34f, 0.45f, 0.24f, 0.22f, 0.04f), Flat(0.12f), Flat(0.08f));
                steel.AddProfile(Beam(0.25f, 0.22f, -0.3f, 0.25f, 0.04f), Flat(0.16f), Flat(0.12f));
                foreach (float side in Sides) steel.AddCylinder(side * 0.17f, 0.285f, -0.62f, 0.045f, 0.66f, 2, 10);
                // Tank, seat and tail.
                body.AddProfile(new[] { (0.46f, 0.78f), (0.44f, 0.88f), (0.3f, 0.94f), (0.05f, 0.9f), (-0.12f, 0.78f), (-0.1f, 0.7f), (0.3f, 0.72f) }, (z, y) => 0.075f + 0.09f * Math.Max(0f, 1f - Math.Abs(y - 0.82f) * 6f));
                steel.AddCylinder(0f, 0.935f, 0.22f, 0.035f, 0.03f, 1, 10);
                rubber.AddProfile(new[] { (-0.08f, 0.74f), (-0.14f, 0.81f), (-0.4f, 0.765f), (-0.52f, 0.83f), (-0.82f, 0.85f), (-0.84f, 0.79f), (-0.5f, 0.72f) }, (z, y) => z < -0.45f ? 0.11f : 0.13f);
                body.AddProfile(new[] { (-0.3f, 0.7f), (-0.84f, 0.79f), (-0.96f, 0.8f), (-0.94f, 0.74f), (-0.5f, 0.62f), (-0.3f, 0.64f) }, Flat(0.085f));
                model.Of(Look.Hydrant).AddBox(0f, 0.73f, -0.97f, 0.11f, 0.06f, 0.04f);
                NumberPlate2(-1.02f, 0.56f);
                // The fork, handlebars, mirrors, clocks and the lamp.
                steel.AddProfile(Beam(ahead, radius, 0.46f, 0.93f, 0.036f), Flat(0.115f), Flat(0.08f));
                dark.AddProfile(Beam(ahead - 0.01f, radius + 0.02f, 0.62f, 0.6f, 0.052f), Flat(0.122f), Flat(0.073f));
                dark.AddBox(0f, 0.78f, 0.53f, 0.24f, 0.035f, 0.08f);
                dark.AddBox(0f, 0.93f, 0.46f, 0.24f, 0.03f, 0.08f);
                foreach (float side in Sides)
                {
                    steel.AddCylinder(side * 0.2f, 1f, 0.41f, 0.014f, 0.26f, 0, 8);
                    steel.AddProfile(Beam(0.46f, 0.94f, 0.41f, 1f, 0.026f), Flat(0.09f), Flat(0.065f));
                    rubber.AddCylinder(side * 0.3f, 1f, 0.4f, 0.021f, 0.12f, 0, 8);
                    dark.AddProfile(Beam(0.42f, 1f, 0.46f, 1.12f, 0.01f), Flat(0.24f), Flat(0.23f));
                    dark.AddCylinder(side * 0.255f, 1.13f, 0.465f, 0.045f, 0.015f, 2, 10);
                    model.Of(Look.RoadLine).AddCylinder(side * 0.16f, 0.84f, 0.57f, 0.024f, 0.05f, 2, 8);
                    dark.AddCylinder(side * 0.17f, 0.3f, -0.16f, 0.014f, 0.14f, 0, 6);
                }

                foreach (float side in Sides) dark.AddCylinder(side * 0.045f, 1f, 0.5f, 0.038f, 0.04f, 1, 12);
                dark.AddCylinder(0f, 0.86f, 0.6f, 0.095f, 0.11f, 2, 16);
                steel.AddCylinder(0f, 0.86f, 0.655f, 0.1f, 0.02f, 2, 16);
                model.Of(Look.Trim).AddCylinder(0f, 0.86f, 0.665f, 0.084f, 0.02f, 2, 16);
                return model;

                void NumberPlate2(float z, float y)
                {
                    dark.AddProfile(Beam(-0.93f, 0.75f, z, y + 0.12f, 0.02f), Flat(0.03f));
                    model.Of(Look.RoadLine).AddBox(0f, y, z, 0.17f, 0.13f, 0.012f);
                }
            }
        }
    }
}

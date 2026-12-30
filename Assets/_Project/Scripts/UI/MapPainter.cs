using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ProjectZ.Gameplay;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>
    /// Paints a map of the open scene. The town is drawn from its plan by TownMap, and any other scene from the
    /// shapes it is built of. So a changed town has the right map without any work.
    /// </summary>
    internal sealed class MapPainter
    {
        private const int PixelsPerMetre = 3;
        private const float Brightness = 1.15f;

        private static readonly Color Roof = new Color(0.52f, 0.47f, 0.42f);
        private static readonly Color RoofEdge = new Color(0.24f, 0.21f, 0.19f);

        private readonly Color32[] pixels;
        private readonly float[] heights;
        private readonly int width;
        private readonly int height;

        public MapPainter(Transform world)
        {
            if (world.GetComponent<TownView>() != null)
            {
                Area = new Bounds(Vector3.zero, new Vector3(TownLand.HalfWidth * 2f, 1f, TownLand.HalfDepth * 2f));
                width = (int)Area.size.x * PixelsPerMetre;
                height = (int)Area.size.z * PixelsPerMetre;
                pixels = TownMap.Paint(TownView.Layout, PixelsPerMetre, Names);
                Texture = Finish();
                return;
            }

            Bounds[] roofs = BuildingRoof.Buildings.ToArray();
            Renderer[] parts = world.GetComponentsInChildren<Renderer>()
                .Where(part => part.GetComponentInParent<LootContainer>() == null
                    && part.GetComponentInParent<BuildingRoof>() == null
                    // Nobody sees what is below a roof.
                    && !roofs.Any(roof => IsInside(roof, part.bounds.min) && IsInside(roof, part.bounds.max)))
                .ToArray();
            // The ground is the largest part.
            Area = parts.Select(part => part.bounds).OrderByDescending(bounds => bounds.size.x * bounds.size.z).First();
            width = Mathf.CeilToInt(Area.size.x * PixelsPerMetre);
            height = Mathf.CeilToInt(Area.size.z * PixelsPerMetre);
            pixels = new Color32[width * height];
            heights = new float[pixels.Length];
            for (int i = 0; i < heights.Length; i++) heights[i] = float.NegativeInfinity;

            foreach (Renderer part in parts)
            {
                Fill(part.GetComponent<MeshFilter>(), part.sharedMaterials);
            }

            LootContainer[] boxes = world.GetComponentsInChildren<LootContainer>();
            foreach (Bounds roof in roofs)
            {
                Fill(roof, 0, RoofEdge);
                Fill(roof, 2, Roof);
                LootContainer inside = boxes.FirstOrDefault(box => IsInside(roof, box.transform.position));
                if (inside != null) Names.Add(new MapName(NameFrom(inside.name), roof.center, 1));
            }

            Texture = Finish();
        }

        private Texture2D Finish()
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>What the texture covers. North, which is z, is up.</summary>
        public Bounds Area { get; }

        public Texture2D Texture { get; }

        /// <summary>The buildings, called after the loot in them.</summary>
        public List<MapName> Names { get; } = new List<MapName>();

        private static bool IsInside(Bounds roof, Vector3 position) =>
            Mathf.Abs(position.x - roof.center.x) < roof.extents.x
            && Mathf.Abs(position.z - roof.center.z) < roof.extents.z;

        // "GasStation Loot" becomes "Gas Station".
        private static string NameFrom(string box) => Regex.Replace(box.Replace(" Loot", ""), "(?<=[a-z])(?=[A-Z])", " ");

        /// <summary>Draws the triangles that can be seen from above, the highest on top.</summary>
        private void Fill(MeshFilter shape, Material[] looks)
        {
            if (shape == null || shape.sharedMesh == null) return;
            Vector3[] corners = shape.sharedMesh.vertices;
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = shape.transform.TransformPoint(corners[i]) - Area.min;
                corners[i] = new Vector3(corners[i].x * PixelsPerMetre, corners[i].y, corners[i].z * PixelsPerMetre);
            }

            for (int part = 0; part < shape.sharedMesh.subMeshCount; part++)
            {
                Color color = looks[part].color * Brightness;
                color.a = 1f;
                int[] triangles = shape.sharedMesh.GetTriangles(part);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Fill(corners[triangles[i]], corners[triangles[i + 1]], corners[triangles[i + 2]], color);
                }
            }
        }

        private void Fill(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            // Clockwise is seen from above.
            float area = (c.x - a.x) * (b.z - a.z) - (b.x - a.x) * (c.z - a.z);
            if (area < 0.01f) return;
            int left = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.x, b.x, c.x) - 0.5f));
            int right = Mathf.Min(width - 1, Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) - 0.5f));
            int bottom = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.z, b.z, c.z) - 0.5f));
            int top = Mathf.Min(height - 1, Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) - 0.5f));
            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    // How close the pixel is to b and c, from 0 to 1.
                    float toB = ((c.x - a.x) * (py - a.z) - (px - a.x) * (c.z - a.z)) / area;
                    float toC = ((px - a.x) * (b.z - a.z) - (b.x - a.x) * (py - a.z)) / area;
                    if (toB < 0f || toC < 0f || toB + toC > 1f) continue;
                    float at = a.y + toB * (b.y - a.y) + toC * (c.y - a.y);
                    if (at < heights[y * width + x]) continue;
                    heights[y * width + x] = at;
                    pixels[y * width + x] = color;
                }
            }
        }

        private void Fill(Bounds box, int inset, Color32 color)
        {
            int left = Mathf.Max(0, ToPixel(box.min.x - Area.min.x) + inset);
            int right = Mathf.Min(width, ToPixel(box.max.x - Area.min.x) - inset);
            int bottom = Mathf.Max(0, ToPixel(box.min.z - Area.min.z) + inset);
            int top = Mathf.Min(height, ToPixel(box.max.z - Area.min.z) - inset);
            for (int y = bottom; y < top; y++)
            {
                for (int x = left; x < right; x++) pixels[y * width + x] = color;
            }
        }

        private static int ToPixel(float metres) => Mathf.RoundToInt(metres * PixelsPerMetre);
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ProjectZ.Gameplay;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>
    /// Paints a map of the open scene, seen from above, from the boxes it is built of. So a changed town
    /// has the right map without any work.
    /// </summary>
    internal sealed class MapPainter
    {
        private const int PixelsPerMetre = 4;
        private const float Brightness = 1.8f;

        private static readonly Color Roof = new Color(0.52f, 0.47f, 0.42f);
        private static readonly Color RoofEdge = new Color(0.24f, 0.21f, 0.19f);

        private readonly Color32[] pixels;
        private readonly int width;
        private readonly int height;

        public MapPainter(Transform world)
        {
            Renderer[] parts = world.GetComponentsInChildren<Renderer>()
                .Where(part => part.GetComponent<LootContainer>() == null && part.GetComponentInParent<BuildingRoof>() == null)
                .OrderBy(part => part.bounds.max.y).ToArray();
            // The ground is the largest.
            Area = parts.Select(part => part.bounds).OrderByDescending(bounds => bounds.size.x * bounds.size.z).First();
            width = Mathf.CeilToInt(Area.size.x * PixelsPerMetre);
            height = Mathf.CeilToInt(Area.size.z * PixelsPerMetre);
            pixels = new Color32[width * height];

            foreach (Renderer part in parts)
            {
                Color color = part.sharedMaterial.color * Brightness;
                color.a = 1f;
                Fill(part.bounds, 0, color);
            }

            LootContainer[] boxes = world.GetComponentsInChildren<LootContainer>();
            foreach (Bounds roof in BuildingRoof.Buildings)
            {
                Fill(roof, 0, RoofEdge);
                Fill(roof, 2, Roof);
                LootContainer inside = boxes.FirstOrDefault(box => IsInside(roof, box.transform.position));
                if (inside != null) Names.Add((NameFrom(inside.name), roof.center));
            }

            Texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Texture.SetPixels32(pixels);
            Texture.Apply();
        }

        /// <summary>What the texture covers. North, which is z, is up.</summary>
        public Bounds Area { get; }

        public Texture2D Texture { get; }

        /// <summary>The buildings, called after the loot in them.</summary>
        public List<(string Name, Vector3 Position)> Names { get; } = new List<(string, Vector3)>();

        private static bool IsInside(Bounds roof, Vector3 position) =>
            Mathf.Abs(position.x - roof.center.x) < roof.extents.x
            && Mathf.Abs(position.z - roof.center.z) < roof.extents.z;

        // "GasStation Loot" becomes "Gas Station".
        private static string NameFrom(string box) => Regex.Replace(box.Replace(" Loot", ""), "(?<=[a-z])(?=[A-Z])", " ");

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

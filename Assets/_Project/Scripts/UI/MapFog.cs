using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>Blank paper over everything on the map that the player has not seen yet. Both maps share it.</summary>
    internal sealed class MapFog
    {
        private static readonly Color32 Paper = new Color32(172, 160, 132, 255);

        /// <summary>Metres around the player that go onto the map.</summary>
        private const float SeenRadius = 36f;

        private readonly Explored explored;
        private readonly Color32[] pixels;
        private readonly int columns, rows, firstColumn, firstRow;
        private int shown = -1;

        /// <param name="explored">What was seen.</param>
        /// <param name="area">Of the map.</param>
        public MapFog(Explored explored, Bounds area)
        {
            this.explored = explored;
            firstColumn = Explored.ColumnOf(area.min.x);
            firstRow = Explored.RowOf(area.min.z);
            columns = Mathf.Max(1, Mathf.RoundToInt(area.size.x / Explored.Cell));
            rows = Mathf.Max(1, Mathf.RoundToInt(area.size.z / Explored.Cell));
            pixels = new Color32[columns * rows];
            // One pixel for each square. The screen makes soft edges of it.
            Texture = new Texture2D(columns, rows, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        public Texture2D Texture { get; }

        /// <summary>Call often. It only paints when there is something new.</summary>
        public void Refresh(Vector3 player)
        {
            explored.Visit(player.x, player.z, SeenRadius);
            if (shown == explored.Version) return;
            shown = explored.Version;
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Paper;
                if (explored.Has(firstColumn + i % columns, firstRow + i / columns)) pixels[i].a = 0;
            }

            Texture.SetPixels32(pixels);
            Texture.Apply();
        }

        public bool IsSeen(Vector3 place) => explored.Has(place.x, place.z);
    }
}

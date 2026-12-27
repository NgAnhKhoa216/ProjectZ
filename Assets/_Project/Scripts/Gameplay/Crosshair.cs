using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Swaps the mouse pointer for a crosshair: white with a dark edge, to show on any ground.</summary>
    public static class Crosshair
    {
        private const int Size = 32;
        private const float Middle = (Size - 1) / 2f;
        private const float ArmStart = 5f;
        private const float ArmEnd = 13f;

        private static readonly Color32 Edge = new Color32(0, 0, 0, 200);

        private static Texture2D texture;

        public static void Show()
        {
            if (texture == null) texture = Draw();
            Cursor.SetCursor(texture, new Vector2(Size / 2f, Size / 2f), CursorMode.Auto);
        }

        /// <summary>Brings the normal pointer back.</summary>
        public static void Hide() => Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        private static Texture2D Draw()
        {
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = Mathf.Abs(i % Size - Middle);
                float y = Mathf.Abs(i / Size - Middle);
                if (IsOnShape(x, y, 0f)) pixels[i] = Color.white;
                else if (IsOnShape(x, y, 1f)) pixels[i] = Edge;
            }

            // Pointers need this format, without mipmaps.
            var result = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            result.SetPixels32(pixels);
            result.Apply();
            return result;
        }

        /// <summary>Four arms and a centre dot, each 2 pixels thick, grown by a margin.</summary>
        private static bool IsOnShape(float x, float y, float margin)
        {
            float across = Mathf.Min(x, y);
            float along = Mathf.Max(x, y);
            bool isArm = along > ArmStart - margin && along < ArmEnd + margin;
            bool isDot = along < 1f + margin;
            return across < 1f + margin && (isArm || isDot);
        }
    }
}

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
        private const float ReferenceHeight = 1080f;

        private static readonly Color32 Edge = new Color32(0, 0, 0, 200);

        private static Texture2D texture;

        /// <summary>
        /// Hides the normal pointer and keeps the mouse inside the window. Draw must then be called from OnGUI.
        /// </summary>
        public static void Show()
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Confined;
        }

        /// <summary>Brings the normal pointer back and lets the mouse go.</summary>
        public static void Hide()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        /// <summary>
        /// Draws it by hand, because Linux desktops can ignore an image given to Cursor.SetCursor.
        /// The position is in screen pixels, counted from the bottom.
        /// </summary>
        public static void Draw(Vector2 position)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (texture == null) texture = CreateTexture();
            float size = Size * Mathf.Max(1f, Screen.height / ReferenceHeight);
            GUI.DrawTexture(new Rect(position.x - size / 2f, Screen.height - position.y - size / 2f, size, size), texture);
        }

        private static Texture2D CreateTexture()
        {
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = Mathf.Abs(i % Size - Middle);
                float y = Mathf.Abs(i / Size - Middle);
                if (IsOnShape(x, y, 0f)) pixels[i] = Color.white;
                else if (IsOnShape(x, y, 1f)) pixels[i] = Edge;
            }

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

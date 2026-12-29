using System;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>A body whose parts are coloured by their wounds.</summary>
    internal sealed class BodyView : VisualElement
    {
        private const int PixelsPerUnit = 2;

        private static readonly Color Healthy = new Color(0.27f, 0.31f, 0.3f);
        private static readonly Color Scratch = new Color(0.72f, 0.6f, 0.25f);
        private static readonly Color Cut = new Color(0.8f, 0.42f, 0.13f);
        private static readonly Color Bite = new Color(0.78f, 0.13f, 0.1f);
        private static readonly Color Fracture = new Color(0.52f, 0.3f, 0.68f);
        private static readonly Color Bandage = new Color(0.82f, 0.78f, 0.7f);
        private static readonly Color DirtyBandage = new Color(0.45f, 0.36f, 0.25f);
        private static readonly Color Infection = new Color(0.45f, 0.62f, 0.15f);

        // Drawn once, because every pixel is calculated. The last one is the outline.
        private static Texture2D[] pictures;

        private readonly VisualElement[] parts = new VisualElement[Wounds.PartCount];

        /// <param name="scale">Size of one unit of the shape on the screen.</param>
        /// <param name="onClick">Called with the part under the mouse. Null ignores the mouse.</param>
        public BodyView(float scale, Action<BodyPart> onClick)
        {
            if (pictures == null || pictures[0] == null) pictures = Draw();
            style.width = BodyShape.Width * scale;
            style.height = BodyShape.Height * scale;
            pickingMode = onClick == null ? PickingMode.Ignore : PickingMode.Position;
            for (int i = 0; i < parts.Length; i++) parts[i] = AddLayer(pictures[i]);
            AddLayer(pictures[parts.Length]);
            if (onClick == null) return;
            RegisterCallback<PointerDownEvent>(click =>
            {
                BodyPart? part = BodyShape.PartAt(click.localPosition.x / scale, click.localPosition.y / scale);
                if (part.HasValue) onClick(part.Value);
            });
        }

        public void Refresh(Wounds wounds)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < parts.Length; i++)
            {
                Wound wound = wounds.Parts[i];
                Color color = ColorOf(wound);
                if (wound.isBleeding) color = Color.Lerp(color, Bite, pulse);
                if (wounds.IsInfected((BodyPart)i)) color = Color.Lerp(color, Infection, pulse);
                parts[i].style.unityBackgroundImageTintColor = color;
            }
        }

        private static Color ColorOf(in Wound wound)
        {
            if (wound.isBandaged) return wound.isDirty ? DirtyBandage : Bandage;
            switch (wound.kind)
            {
                case WoundKind.Scratch: return Scratch;
                case WoundKind.Cut: return Cut;
                case WoundKind.Bite: return Bite;
                case WoundKind.Fracture: return wound.isSplinted ? Color.Lerp(Fracture, Bandage, 0.5f) : Fracture;
                default: return Healthy;
            }
        }

        private VisualElement AddLayer(Texture2D picture)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.right = layer.style.top = layer.style.bottom = 0f;
            layer.style.backgroundImage = new StyleBackground(picture);
            Add(layer);
            return layer;
        }

        private static Texture2D[] Draw()
        {
            const int width = BodyShape.Width * PixelsPerUnit, height = BodyShape.Height * PixelsPerUnit;
            var pixels = new Color32[Wounds.PartCount + 1][];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32[width * height];
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    float x = (column + 0.5f) / PixelsPerUnit, y = (row + 0.5f) / PixelsPerUnit;
                    // Textures begin at the bottom.
                    int at = (height - 1 - row) * width + column;
                    float nearest = float.PositiveInfinity;
                    for (int i = 0; i < Wounds.PartCount; i++)
                    {
                        float distance = BodyShape.Distance((BodyPart)i, x, y);
                        nearest = Mathf.Min(nearest, distance);
                        // A thin gap between two parts.
                        pixels[i][at] = White(0.5f - (distance + 0.7f) * PixelsPerUnit);
                    }

                    pixels[Wounds.PartCount][at] = White(1f - Mathf.Abs(nearest - 0.9f) * 1.4f);
                }
            }

            var result = new Texture2D[pixels.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                result[i].SetPixels32(pixels[i]);
                result[i].Apply();
            }

            return result;
        }

        private static Color32 White(float alpha) => new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
    }
}

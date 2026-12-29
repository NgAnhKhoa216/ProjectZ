using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Colours and building blocks shared by the menu and the HUD, so they look like one game.</summary>
    internal static class UiStyle
    {
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.08f, 0.82f);
        public static readonly Color Button = new Color(0.24f, 0.26f, 0.25f);
        public static readonly Color Accent = new Color(0.55f, 0.2f, 0.13f);
        public static readonly Color Text = new Color(0.88f, 0.86f, 0.8f);
        public static readonly Color Faint = new Color(0.6f, 0.59f, 0.55f);
        public static readonly Color Warning = new Color(0.95f, 0.7f, 0.35f);
        public static readonly Color InputText = new Color(0.1f, 0.1f, 0.1f);

        public static Label CreateText(string text, int size, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = Text;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = align;
            // The theme's own spacing pushes text out of small boxes such as inventory slots.
            label.style.marginTop = label.style.marginBottom = 0f;
            label.style.paddingTop = label.style.paddingBottom = 0f;
            return label;
        }

        public static Button CreateButton(string text, Action onClick, bool isAccent = false)
        {
            var button = new Button(onClick) { text = text };
            button.style.height = 40f;
            button.style.fontSize = 18;
            button.style.marginTop = 6f;
            button.style.color = Text;
            button.style.backgroundColor = isAccent ? Accent : Button;
            return button;
        }

        public static TextField CreateField(string label, string value, int maxLength)
        {
            var field = new TextField(label) { value = value, maxLength = maxLength };
            field.style.fontSize = 17;
            field.style.marginTop = 4f;
            field.labelElement.style.color = Text;
            // The theme's input box is light, so the menu's light text would be unreadable in it.
            field.Q(TextField.textInputUssName).style.color = InputText;
            return field;
        }

        public static VisualElement CreatePanel(float padding)
        {
            var panel = new VisualElement();
            panel.style.backgroundColor = Panel;
            panel.style.paddingTop = panel.style.paddingBottom = padding;
            panel.style.paddingLeft = panel.style.paddingRight = padding;
            SetCorners(panel, 4f);
            return panel;
        }

        public static void SetCorners(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }

        public static void SetBorder(VisualElement element, float width, Color color)
        {
            element.style.borderTopWidth = element.style.borderBottomWidth = width;
            element.style.borderLeftWidth = element.style.borderRightWidth = width;
            element.style.borderTopColor = element.style.borderBottomColor = color;
            element.style.borderLeftColor = element.style.borderRightColor = color;
        }

        /// <summary>A square that shows the picture of an item.</summary>
        public static VisualElement CreatePicture(float size)
        {
            var picture = new VisualElement { pickingMode = PickingMode.Ignore };
            picture.style.width = picture.style.height = size;
            picture.style.flexShrink = 0f;
            return picture;
        }

        /// <param name="picture">Made by CreatePicture.</param>
        /// <param name="image">Null shows nothing.</param>
        public static void SetPicture(VisualElement picture, Texture2D image) =>
            picture.style.backgroundImage = new StyleBackground(image);

        /// <summary>Ends the program, or play mode in the editor, where Unity ignores a normal exit.</summary>
        public static void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public static void Show(VisualElement element, bool isVisible) =>
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    /// <summary>A named bar with a number, such as health.</summary>
    internal sealed class StatBar : VisualElement
    {
        private const float LowShare = 0.25f;

        private readonly VisualElement fill = new VisualElement();
        private readonly Label nameLabel;
        private readonly Label valueLabel;
        private readonly string title;
        private readonly Color color;

        public StatBar(string title, Color color, float height)
        {
            this.title = title;
            this.color = color;
            style.height = height;
            style.marginTop = 4f;
            style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            style.justifyContent = Justify.Center;
            style.overflow = Overflow.Hidden;
            UiStyle.SetCorners(this, 3f);

            fill.style.position = Position.Absolute;
            fill.style.left = fill.style.top = fill.style.bottom = 0f;
            Add(fill);

            int size = Mathf.RoundToInt(height * 0.62f);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.paddingLeft = row.style.paddingRight = 6f;
            row.Add(nameLabel = UiStyle.CreateText(title, size, TextAnchor.MiddleLeft));
            row.Add(valueLabel = UiStyle.CreateText("", size, TextAnchor.MiddleRight));
            Add(row);
        }

        /// <summary>A bar whose name changes and that never pulses, such as experience.</summary>
        public void SetPlain(string newTitle, int current, int max)
        {
            float share = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;
            fill.style.width = new Length(share * 100f, LengthUnit.Percent);
            fill.style.backgroundColor = color;
            nameLabel.text = newTitle;
            valueLabel.text = $"{current} / {max}";
        }

        /// <param name="current">Shown value.</param>
        /// <param name="max">Value of a full bar.</param>
        /// <param name="note">Extra word next to the name, or null.</param>
        public void Set(float current, float max, string note = null)
        {
            float share = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            fill.style.width = new Length(share * 100f, LengthUnit.Percent);
            // A low bar pulses.
            float pulse = share <= LowShare ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 1f;
            fill.style.backgroundColor = new Color(color.r * pulse, color.g * pulse, color.b * pulse);
            nameLabel.text = note == null ? title : $"{title}  {note}";
            valueLabel.text = Mathf.CeilToInt(current).ToString();
        }
    }
}

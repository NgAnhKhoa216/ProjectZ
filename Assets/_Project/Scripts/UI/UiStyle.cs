using System;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// Colours and building blocks shared by the menu and the HUD, so they look like one game: nearly black
    /// panels with thin lines, and orange only for what matters. Fonts and hover colours are in RuntimeTheme.tss.
    /// </summary>
    internal static class UiStyle
    {
        public static readonly Color Panel = new Color(0.035f, 0.04f, 0.04f, 0.84f);

        /// <summary>Behind a whole open screen.</summary>
        public static readonly Color Cover = new Color(0.02f, 0.024f, 0.024f, 0.8f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.1f);
        public static readonly Color Selected = new Color(0.91f, 0.59f, 0.24f, 0.18f);
        public static readonly Color Accent = new Color(0.91f, 0.59f, 0.24f);
        public static readonly Color Text = new Color(0.9f, 0.89f, 0.85f);
        public static readonly Color Faint = new Color(0.58f, 0.58f, 0.55f);
        public static readonly Color Warning = new Color(0.95f, 0.7f, 0.35f);
        public static readonly Color Good = new Color(0.55f, 0.76f, 0.42f);
        public static readonly Color Bad = new Color(0.9f, 0.3f, 0.22f);

        private const string HeadClass = "z-head";

        public static Label CreateText(string text, int size, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = Text;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = align;
            // The theme's own spacing pushes text out of small boxes such as inventory slots.
            label.style.marginTop = label.style.marginBottom = label.style.marginLeft = label.style.marginRight = 0f;
            label.style.paddingTop = label.style.paddingBottom = label.style.paddingLeft = label.style.paddingRight = 0f;
            return label;
        }

        /// <summary>Narrow and strong, for titles and large numbers.</summary>
        public static Label CreateHead(string text, int size, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Label label = CreateText(text, size, align);
            label.AddToClassList(HeadClass);
            label.style.whiteSpace = WhiteSpace.NoWrap;
            return label;
        }

        public static Label CreateFaint(string text, int size, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Label label = CreateText(text, size, align);
            label.style.color = Faint;
            return label;
        }

        /// <summary>A key as it looks on a keyboard.</summary>
        public static Label CreateKey(string key)
        {
            Label cap = CreateText(key, 12);
            cap.style.whiteSpace = WhiteSpace.NoWrap;
            cap.style.minWidth = 20f;
            cap.style.height = 19f;
            cap.style.flexShrink = 0f;
            cap.style.paddingLeft = cap.style.paddingRight = 5f;
            cap.style.backgroundColor = new Color(1f, 1f, 1f, 0.09f);
            SetBorder(cap, 1f, new Color(1f, 1f, 1f, 0.2f));
            SetCorners(cap, 3f);
            return cap;
        }

        /// <summary>Keys with what they do, in a line.</summary>
        public static VisualElement CreateKeys(params (string Key, string Meaning)[] keys)
        {
            VisualElement line = CreateLine();
            line.style.flexWrap = Wrap.Wrap;
            foreach ((string key, string meaning) in keys)
            {
                VisualElement pair = CreateLine();
                pair.style.marginRight = 14f;
                pair.style.marginTop = pair.style.marginBottom = 2f;
                pair.Add(CreateKey(key));
                Label text = CreateFaint(meaning, 13);
                text.style.marginLeft = 6f;
                pair.Add(text);
                line.Add(pair);
            }

            return line;
        }

        /// <summary>Things next to each other, in the middle of the line.</summary>
        public static VisualElement CreateLine()
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.flexDirection = FlexDirection.Row;
            line.style.alignItems = Align.Center;
            return line;
        }

        public static Button CreateButton(string text, Action onClick, bool isAccent = false)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("z-button");
            if (isAccent) button.AddToClassList("z-button--accent");
            return button;
        }

        public static TextField CreateField(string label, string value, int maxLength)
        {
            var field = new TextField(label) { value = value, maxLength = maxLength };
            field.style.fontSize = 16;
            field.style.marginTop = 6f;
            field.style.marginLeft = field.style.marginRight = 0f;
            field.labelElement.style.color = Faint;
            VisualElement input = field.Q(TextField.textInputUssName);
            input.style.color = Text;
            input.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
            SetBorder(input, 1f, new Color(1f, 1f, 1f, 0.16f));
            SetCorners(input, 1f);
            return field;
        }

        public static VisualElement CreatePanel(float padding)
        {
            var panel = new VisualElement();
            panel.style.backgroundColor = Panel;
            panel.style.paddingTop = panel.style.paddingBottom = padding;
            panel.style.paddingLeft = panel.style.paddingRight = padding;
            SetBorder(panel, 1f, Line);
            SetCorners(panel, 2f);
            return panel;
        }

        /// <summary>A part of a screen, with its title at the top.</summary>
        /// <param name="title">Written in capital letters.</param>
        /// <param name="side">Text at the right end of the title.</param>
        public static VisualElement CreateSection(string title, out Label side)
        {
            VisualElement section = CreatePanel(12f);
            section.style.marginLeft = section.style.marginRight = 5f;
            section.style.overflow = Overflow.Hidden;
            section.Add(CreateTitle(title, out side));
            return section;
        }

        public static VisualElement CreateTitle(string title, out Label side)
        {
            VisualElement line = CreateLine();
            line.style.marginBottom = 8f;
            line.style.flexShrink = 0f;
            var tick = new VisualElement();
            tick.style.width = 3f;
            tick.style.height = 15f;
            tick.style.marginRight = 8f;
            tick.style.backgroundColor = Accent;
            line.Add(tick);
            Label head = CreateHead(title.ToUpperInvariant(), 19);
            head.style.flexGrow = 1f;
            line.Add(head);
            line.Add(side = CreateFaint("", 13, TextAnchor.MiddleRight));
            return line;
        }

        /// <summary>Fills its parent.</summary>
        public static void Fill(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0f;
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

    /// <summary>A small name and number above a thin line that shows how full it is, such as health.</summary>
    internal sealed class StatBar : VisualElement
    {
        private const float LowShare = 0.25f;
        private const float MiddleShare = 0.5f;

        private readonly VisualElement fill = new VisualElement();
        private readonly Label nameLabel;
        private readonly Label valueLabel;
        private readonly string title;

        /// <param name="title">What it is.</param>
        /// <param name="isLarge">For the one that matters most.</param>
        public StatBar(string title, bool isLarge = false)
        {
            this.title = title;
            pickingMode = PickingMode.Ignore;
            VisualElement line = UiStyle.CreateLine();
            line.style.justifyContent = Justify.SpaceBetween;
            nameLabel = isLarge ? UiStyle.CreateHead(title, 18) : UiStyle.CreateFaint(title, 12);
            nameLabel.style.whiteSpace = WhiteSpace.NoWrap;
            valueLabel = isLarge ? UiStyle.CreateHead("", 20, TextAnchor.MiddleRight) : UiStyle.CreateText("", 12, TextAnchor.MiddleRight);
            line.Add(nameLabel);
            line.Add(valueLabel);
            Add(line);

            var track = new VisualElement();
            track.style.height = isLarge ? 4f : 3f;
            track.style.marginTop = 2f;
            track.style.backgroundColor = new Color(1f, 1f, 1f, 0.14f);
            fill.style.height = new Length(100f, LengthUnit.Percent);
            track.Add(fill);
            Add(track);
        }

        /// <summary>A bar whose name changes and that never pulses, such as experience.</summary>
        public void SetPlain(string newTitle, int current, int max)
        {
            ShowShare(max > 0 ? Mathf.Clamp01(current / (float)max) : 0f, UiStyle.Accent);
            nameLabel.text = newTitle;
            valueLabel.text = $"{current} / {max}";
        }

        /// <param name="current">Shown value.</param>
        /// <param name="max">Value of a full bar.</param>
        /// <param name="note">Extra word next to the name, or null.</param>
        public void Set(float current, float max, string note = null)
        {
            float share = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            Color color = share <= LowShare ? UiStyle.Bad : share <= MiddleShare ? UiStyle.Warning : UiStyle.Good;
            // A low bar pulses.
            if (share <= LowShare) color = Color.Lerp(color, Color.white, 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
            ShowShare(share, color);
            valueLabel.style.color = color;
            nameLabel.text = note == null ? title : $"{title}  {note}";
            valueLabel.text = Mathf.CeilToInt(current).ToString();
        }

        private void ShowShare(float share, Color color)
        {
            fill.style.width = new Length(share * 100f, LengthUnit.Percent);
            fill.style.backgroundColor = color;
        }
    }

    /// <summary>Health, stamina, food and water of a player.</summary>
    internal sealed class VitalsView : VisualElement
    {
        private readonly PlayerCharacter player;
        private readonly StatBar health = new StatBar("HEALTH", true);
        private readonly StatBar stamina = new StatBar("Stamina");
        private readonly StatBar hunger = new StatBar("Food");
        private readonly StatBar thirst = new StatBar("Water");

        public VitalsView(PlayerCharacter player)
        {
            this.player = player;
            pickingMode = PickingMode.Ignore;
            Add(health);
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.flexDirection = FlexDirection.Row;
            line.style.marginTop = 7f;
            foreach (StatBar bar in new[] { stamina, hunger, thirst })
            {
                bar.style.flexGrow = 1f;
                bar.style.flexBasis = 0f;
                if (bar != stamina) bar.style.marginLeft = 12f;
                line.Add(bar);
            }

            Add(line);
        }

        public void Refresh()
        {
            health.Set(player.Health.Current, player.Health.Max);
            stamina.Set(player.Stamina.Current, player.Stamina.Max);
            hunger.Set(player.Hunger.Current, player.Hunger.Max);
            thirst.Set(player.Thirst.Current, player.Thirst.Max);
        }
    }
}

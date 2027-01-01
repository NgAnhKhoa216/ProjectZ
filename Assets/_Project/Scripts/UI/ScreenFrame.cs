using System.Collections.Generic;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// Around every open screen of the game: tabs at the top to go to another one, and its keys at the bottom.
    /// </summary>
    internal sealed class ScreenFrame : VisualElement
    {
        private const float BarHeight = 46f;

        private static readonly (GamePanel Panel, string Title, string Key)[] Tabs =
        {
            (GamePanel.Bag, "INVENTORY", "I"), (GamePanel.Health, "HEALTH", "H"), (GamePanel.Crafting, "CRAFTING", "T"), (GamePanel.Map, "MAP", "M"), (GamePanel.Book, "GUIDE", "G")
        };

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly Dictionary<GamePanel, (VisualElement Screen, VisualElement Keys)> screens =
            new Dictionary<GamePanel, (VisualElement, VisualElement)>();
        private readonly List<(GamePanel Panel, VisualElement Tab, Label Title)> tabs = new List<(GamePanel, VisualElement, Label)>();
        private readonly VisualElement body = new VisualElement();
        private readonly VisualElement keyBar = CreateBar();
        private readonly Label survivor;
        private readonly Label day;
        private readonly Label time;

        public ScreenFrame(GameSession session, PlayerCharacter player, LocalPlayerInput input)
        {
            this.session = session;
            this.player = player;
            this.input = input;
            UiStyle.Fill(this);
            style.backgroundColor = UiStyle.Cover;

            VisualElement top = CreateBar();
            top.style.height = BarHeight;
            top.style.borderBottomWidth = 1f;
            top.style.borderBottomColor = UiStyle.Line;
            // Both ends have the same width, so that the tabs are in the middle.
            VisualElement left = CreateEnd(Justify.FlexStart);
            left.Add(survivor = UiStyle.CreateHead("", 18));
            left.Add(day = UiStyle.CreateFaint("", 13));
            day.style.marginLeft = 10f;
            top.Add(left);
            foreach ((GamePanel panel, string title, string key) in Tabs) top.Add(CreateTab(panel, title, key));
            VisualElement right = CreateEnd(Justify.FlexEnd);
            right.Add(time = UiStyle.CreateFaint("", 13));
            time.style.marginRight = 14f;
            right.Add(UiStyle.CreateKey("Esc"));
            Label close = UiStyle.CreateFaint("Close", 13);
            close.style.marginLeft = 6f;
            right.Add(close);
            top.Add(right);
            Add(top);

            body.style.flexGrow = 1f;
            body.style.flexShrink = 1f;
            body.style.paddingTop = body.style.paddingBottom = 8f;
            body.style.paddingLeft = body.style.paddingRight = 5f;
            Add(body);

            keyBar.style.height = 32f;
            keyBar.style.borderTopWidth = 1f;
            keyBar.style.borderTopColor = UiStyle.Line;
            Add(keyBar);
        }

        /// <summary>Puts a screen into it. It is shown while its panel is open.</summary>
        public void AddScreen(GamePanel panel, VisualElement screen, params (string, string)[] keys)
        {
            screen.style.flexGrow = 1f;
            screen.style.flexShrink = 1f;
            body.Add(screen);
            VisualElement line = UiStyle.CreateKeys(keys);
            keyBar.Add(line);
            screens.Add(panel, (screen, line));
        }

        /// <param name="open">None hides it.</param>
        public void Refresh(GamePanel open)
        {
            UiStyle.Show(this, open != GamePanel.None);
            if (open == GamePanel.None) return;
            foreach (KeyValuePair<GamePanel, (VisualElement Screen, VisualElement Keys)> entry in screens)
            {
                UiStyle.Show(entry.Value.Screen, entry.Key == open);
                UiStyle.Show(entry.Value.Keys, entry.Key == open);
            }

            foreach ((GamePanel panel, VisualElement tab, Label title) in tabs)
            {
                title.style.color = panel == open ? Color.white : UiStyle.Faint;
                tab.style.borderBottomColor = panel == open ? UiStyle.Accent : Color.clear;
            }

            int minutes = Mathf.FloorToInt(session.Clock.Hour * 60f);
            survivor.text = player.DisplayName;
            day.text = $"Day {session.Clock.Day}     Level {player.Experience.Level}";
            time.text = $"{minutes / 60:00}:{minutes % 60:00}     {Mathf.RoundToInt(session.Weather.Temperature(session.Clock.Hour))} °C";
        }

        private VisualElement CreateTab(GamePanel panel, string title, string key)
        {
            var tab = new VisualElement();
            tab.AddToClassList("z-row");
            tab.style.flexDirection = FlexDirection.Row;
            tab.style.alignItems = Align.Center;
            tab.style.height = BarHeight - 1f;
            tab.style.paddingLeft = tab.style.paddingRight = 14f;
            tab.style.borderBottomWidth = 2f;
            Label text = UiStyle.CreateHead(title, 19);
            text.style.marginRight = 8f;
            tab.Add(text);
            tab.Add(UiStyle.CreateKey(key));
            tab.RegisterCallback<PointerDownEvent>(_ => input.Open(panel));
            tabs.Add((panel, tab, text));
            return tab;
        }

        private static VisualElement CreateBar()
        {
            VisualElement bar = UiStyle.CreateLine();
            bar.style.flexShrink = 0f;
            bar.style.paddingLeft = bar.style.paddingRight = 14f;
            bar.style.backgroundColor = new Color(0.015f, 0.018f, 0.018f, 0.92f);
            return bar;
        }

        private static VisualElement CreateEnd(Justify justify)
        {
            VisualElement end = UiStyle.CreateLine();
            end.style.flexGrow = 1f;
            end.style.flexBasis = 0f;
            end.style.justifyContent = justify;
            return end;
        }
    }
}

using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>What the player learned, with a plus for every point that is left.</summary>
    internal sealed class SkillsPanel : VisualElement
    {
        /// <summary>In the order of Skill. The numbers are those of Skills.</summary>
        private static readonly (string Name, string Gain)[] Texts =
        {
            ("Health", "+8 health"), ("Stamina", "+10 stamina"), ("Strength", "+8% melee damage"), ("Speed", "+2.5% speed"),
            ("Handling", "reload +7%, guns +4%"), ("Endurance", "-6% hunger, thirst")
        };

        private readonly PlayerCharacter player;
        private readonly Label points;
        private readonly List<(VisualElement[] Pips, Button Plus)> rows = new List<(VisualElement[], Button)>();

        public SkillsPanel(PlayerCharacter player, LocalPlayerInput input)
        {
            this.player = player;
            VisualElement title = UiStyle.CreateTitle("Skills", out points);
            points.style.color = UiStyle.Accent;
            Add(title);
            for (int i = 0; i < Texts.Length; i++)
            {
                var skill = (Skill)i;
                VisualElement row = UiStyle.CreateLine();
                row.style.height = 34f;
                row.style.alignItems = Align.Center;
                row.style.borderBottomWidth = 1f;
                row.style.borderBottomColor = new Color(1f, 1f, 1f, 0.05f);
                var words = new VisualElement();
                words.style.width = 124f;
                words.Add(UiStyle.CreateText(Texts[i].Name, 14, TextAnchor.MiddleLeft));
                words.Add(UiStyle.CreateFaint(Texts[i].Gain, 10));
                row.Add(words);
                var pips = new VisualElement[Skills.MaxLevel];
                for (int pip = 0; pip < pips.Length; pip++)
                {
                    row.Add(pips[pip] = new VisualElement());
                    pips[pip].style.width = 11f;
                    pips[pip].style.height = 11f;
                    pips[pip].style.marginRight = 3f;
                }

                var plus = new Button(() => input.RequestSkill(skill)) { text = "+" };
                plus.AddToClassList("z-plus");
                row.Add(plus);
                Add(row);
                rows.Add((pips, plus));
            }
        }

        public void Refresh()
        {
            int free = player.FreePoints;
            points.text = free > 0 ? $"{free} {(free == 1 ? "point" : "points")}" : $"Level {player.Experience.Level}";
            points.style.color = free > 0 ? UiStyle.Accent : UiStyle.Faint;
            for (int i = 0; i < rows.Count; i++)
            {
                int level = player.Skills[(Skill)i];
                for (int pip = 0; pip < rows[i].Pips.Length; pip++) rows[i].Pips[pip].style.backgroundColor = pip < level ? UiStyle.Accent : new Color(1f, 1f, 1f, 0.1f);
                // It keeps its place, so that nothing jumps.
                rows[i].Plus.style.visibility = free > 0 && level < Skills.MaxLevel ? Visibility.Visible : Visibility.Hidden;
            }
        }
    }
}

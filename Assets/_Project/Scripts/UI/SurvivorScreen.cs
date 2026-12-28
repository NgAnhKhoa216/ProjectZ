using System.Collections.Generic;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>The bag and the numbers of the local player, side by side.</summary>
    internal sealed class SurvivorScreen : VisualElement
    {
        private const int Columns = 4;

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly List<SlotView> slots = new List<SlotView>();
        private readonly Dictionary<string, Label> values = new Dictionary<string, Label>();
        private readonly VisualElement stats = new VisualElement();
        private readonly VisualElement grid = new VisualElement();
        private readonly Label bagTitle;
        private readonly Label nextBag;

        public SurvivorScreen(GameSession session, PlayerCharacter player, LocalPlayerInput input)
        {
            this.session = session;
            this.player = player;
            this.input = input;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            VisualElement panel = UiStyle.CreatePanel(18f);
            panel.style.flexDirection = FlexDirection.Row;
            Add(panel);

            stats.style.width = 270f;
            stats.style.marginRight = 24f;
            stats.Add(UiStyle.CreateText("Survivor", 22, TextAnchor.MiddleLeft));
            panel.Add(stats);

            var bag = new VisualElement();
            bag.style.width = Columns * 97f;
            bag.Add(bagTitle = UiStyle.CreateText("", 22, TextAnchor.MiddleLeft));
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.marginTop = 8f;
            bag.Add(grid);
            bag.Add(nextBag = CreateHint());
            Label keys = CreateHint();
            keys.text = "Click  use     Right click  throw away     I  close";
            bag.Add(keys);
            panel.Add(bag);
        }

        public void Refresh()
        {
            ShowStats();
            while (slots.Count < player.Inventory.Slots.Count) AddSlot();
            for (int i = 0; i < slots.Count; i++) slots[i].Set(player.Inventory.Slots[i]);

            bagTitle.text = $"{player.BagName}   {slots.Count} slots";
            RecipeConfig next = player.Recipes.Where((recipe, i) => recipe.Result.BagSlots > 0 && player.CanLearn(i))
                .FirstOrDefault();
            nextBag.text = next == null ? "" : $"Next: {next.Result.DisplayName}, {next.Result.BagSlots} slots.  " +
                string.Join(", ", next.Ingredients.Select(part =>
                    $"{part.item.DisplayName} {player.Inventory.Count(part.item)}/{part.count}")) + "  (E to craft)";
        }

        private void AddSlot()
        {
            int index = slots.Count;
            var slot = new SlotView(index < LocalPlayerInput.NumberKeys ? $"{index + 1}" : "");
            slot.style.marginTop = 4f;
            // On press, so that it answers like a key does.
            slot.RegisterCallback<PointerDownEvent>(click =>
            {
                if (click.button == 0) input.RequestUse(index);
                else if (click.button == 1) input.RequestDiscard(index);
            });
            slots.Add(slot);
            grid.Add(slot);
        }

        private void ShowStats()
        {
            WeaponConfig weapon = player.Weapons.Current.Config;
            float bonus = player.DamageBonus;
            string pellets = weapon.Pellets > 1 && weapon.Kind == WeaponKind.Gun ? $" x {weapon.Pellets}" : "";
            Show("Level", $"{player.Experience.Level}");
            Show("Experience", $"{player.Experience.Points} / {player.Experience.PointsToNextLevel}");
            Show("Health", $"{Mathf.CeilToInt(player.Health.Current)} / {Mathf.CeilToInt(player.Health.Max)}");
            Show("Stamina", $"{Mathf.CeilToInt(player.Stamina.Current)} / {Mathf.CeilToInt(player.Stamina.Max)}");
            Show("Food", $"{Mathf.CeilToInt(player.Hunger.Current)} / {Mathf.CeilToInt(player.Hunger.Max)}");
            Show("Water", $"{Mathf.CeilToInt(player.Thirst.Current)} / {Mathf.CeilToInt(player.Thirst.Max)}");
            Show("Walking", $"{player.WalkSpeed:0.0} m/s");
            Show("Sprinting", $"{player.SprintSpeed:0.0} m/s");
            Show("Damage bonus", $"+{bonus * 100f:0}%");
            Show("Weapon", weapon.DisplayName);
            Show("Weapon damage", $"{weapon.Damage * (1f + bonus):0}{pellets}");
            Show("Attacks", $"{1f / Mathf.Max(0.01f, weapon.SecondsBetweenShots):0.0} per second");
            Show("Sneak attack", weapon.Kind == WeaponKind.Melee ? $"x {weapon.SneakMultiplier:0.#}" : "melee only");
            Show("Kills", $"{session.Kills}");
            Show("Day", $"{session.Clock.Day}");
        }

        private void Show(string title, string value)
        {
            if (!values.TryGetValue(title, out Label label))
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                row.style.marginTop = 6f;
                Label name = UiStyle.CreateText(title, 15, TextAnchor.MiddleLeft);
                name.style.color = UiStyle.Faint;
                row.Add(name);
                row.Add(label = UiStyle.CreateText("", 15, TextAnchor.MiddleRight));
                stats.Add(row);
                values.Add(title, label);
            }

            label.text = value;
        }

        private static Label CreateHint()
        {
            Label hint = UiStyle.CreateText("", 13, TextAnchor.MiddleLeft);
            hint.style.color = UiStyle.Faint;
            hint.style.marginTop = 10f;
            return hint;
        }
    }
}

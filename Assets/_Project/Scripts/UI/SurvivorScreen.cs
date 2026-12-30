using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>What the local player wears, carries and can do, side by side.</summary>
    internal sealed class SurvivorScreen : VisualElement
    {
        private const float TileSize = 88f;

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly List<SlotRow> slots = new List<SlotRow>();
        private readonly Dictionary<string, Label> values = new Dictionary<string, Label>();
        private readonly VisualElement stats;
        private readonly VisualElement bag;
        private readonly VisualElement list = new VisualElement();
        private readonly Label bagState;
        private readonly Label nextBag;
        private readonly BodyView body;
        private readonly VitalsView vitals;
        private readonly Tile head, torso, back, hands;

        /// <summary>One place of the equipment.</summary>
        private sealed class Tile
        {
            public VisualElement Root;
            public VisualElement Picture;
            public Label Name;
        }

        public SurvivorScreen(GameSession session, PlayerCharacter player, LocalPlayerInput input)
        {
            this.session = session;
            this.player = player;
            this.input = input;
            style.flexDirection = FlexDirection.Row;

            VisualElement gear = UiStyle.CreateSection("Equipment", out _);
            gear.style.width = 350f;
            var places = new VisualElement();
            places.style.flexDirection = FlexDirection.Row;
            places.style.justifyContent = Justify.SpaceBetween;
            places.style.alignItems = Align.Center;
            places.style.flexGrow = 1f;
            places.Add(CreateColumn(head = CreateTile("Head"), torso = CreateTile("Torso")));
            places.Add(body = new BodyView(1.3f, null));
            places.Add(CreateColumn(back = CreateTile("Back"), hands = CreateTile("Hands")));
            gear.Add(places);
            gear.Add(vitals = new VitalsView(player));
            Add(gear);

            Add(bag = UiStyle.CreateSection("Inventory", out bagState));
            bag.style.flexGrow = 1f;
            bag.style.flexBasis = 0f;
            bag.Add(list);
            bag.Add(nextBag = UiStyle.CreateFaint("", 13));
            nextBag.style.marginTop = 8f;

            Add(stats = UiStyle.CreateSection("Survivor", out _));
            stats.style.width = 250f;
        }

        public void Refresh()
        {
            vitals.Refresh();
            body.Refresh(player.Wounds);
            ShowStats();
            ShowGear();
            while (slots.Count < player.Inventory.Slots.Count) AddSlot();
            for (int i = 0; i < slots.Count; i++) slots[i].Set(player.Inventory.Slots[i], input.IsNew(i));

            int used = player.Inventory.Slots.Count(slot => !slot.IsEmpty);
            bagState.text = $"{player.BagName}     {used} / {slots.Count}";
            RecipeConfig next = player.Recipes.Where((recipe, i) => recipe.Result.BagSlots > 0 && player.CanLearn(i))
                .FirstOrDefault();
            nextBag.text = next == null ? "" : $"Next: {next.Result.DisplayName}, {next.Result.BagSlots} slots.  " +
                string.Join(", ", next.Ingredients.Select(part =>
                    $"{part.item.DisplayName} {player.Inventory.Count(part.item)}/{part.count}"));
        }

        private void AddSlot()
        {
            int index = slots.Count;
            var slot = new SlotRow(index < LocalPlayerInput.NumberKeys ? $"{index + 1}" : "", session.Catalog);
            // On press, so that it answers like a key does.
            slot.RegisterCallback<PointerDownEvent>(click =>
            {
                if (click.button == 0) input.RequestUse(index);
                else if (click.button == 1) input.RequestDiscard(index);
            });
            slots.Add(slot);
            list.Add(slot);
        }

        private void ShowGear()
        {
            WeaponConfig weapon = player.Weapons.Current.Config;
            Show(head, (player.Worn & Gear.Helmet) != 0, item => (item.Wears & Gear.Helmet) != 0);
            Show(torso, (player.Worn & Gear.Vest) != 0, item => (item.Wears & Gear.Vest) != 0);
            Show(back, player.BagLevel > 0, item => item.BagSlots > 0 && item.BagSlots == player.Inventory.Slots.Count);
            Show(hands, true, item => item.Weapon == weapon);
            // Some weapons never were an item.
            hands.Name.text = weapon.DisplayName;
        }

        private void Show(Tile tile, bool isWorn, Func<ItemConfig, bool> isIt)
        {
            ItemConfig found = null;
            for (byte id = 1; isWorn && found == null && session.Catalog.ItemAt(id) != null; id++)
            {
                if (isIt(session.Catalog.ItemAt(id))) found = session.Catalog.ItemAt(id);
            }

            UiStyle.SetPicture(tile.Picture, found == null ? null : found.Picture);
            tile.Name.text = found == null ? "" : found.DisplayName;
            tile.Root.style.opacity = isWorn ? 1f : 0.55f;
        }

        private static VisualElement CreateColumn(params Tile[] tiles)
        {
            var column = new VisualElement();
            foreach (Tile tile in tiles) column.Add(tile.Root);
            return column;
        }

        private static Tile CreateTile(string title)
        {
            var tile = new Tile { Root = new VisualElement() };
            tile.Root.style.width = TileSize;
            tile.Root.style.height = TileSize + 26f;
            tile.Root.style.marginTop = tile.Root.style.marginBottom = 8f;
            tile.Root.style.paddingLeft = tile.Root.style.paddingRight = 4f;
            tile.Root.style.paddingTop = 3f;
            tile.Root.style.alignItems = Align.Center;
            tile.Root.style.justifyContent = Justify.SpaceBetween;
            tile.Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            UiStyle.SetBorder(tile.Root, 1f, UiStyle.Line);
            Label place = UiStyle.CreateFaint(title.ToUpperInvariant(), 10);
            place.style.alignSelf = Align.FlexStart;
            tile.Root.Add(place);
            tile.Root.Add(tile.Picture = UiStyle.CreatePicture(56f));
            tile.Root.Add(tile.Name = UiStyle.CreateText("", 11));
            tile.Name.style.height = 28f;
            return tile;
        }

        private void ShowStats()
        {
            WeaponConfig weapon = player.Weapons.Current.Config;
            float bonus = player.DamageBonus;
            string pellets = weapon.Pellets > 1 && weapon.Kind == WeaponKind.Gun ? $" x {weapon.Pellets}" : "";
            Show("Level", $"{player.Experience.Level}");
            Show("Experience", $"{player.Experience.Points} / {player.Experience.PointsToNextLevel}");
            Show("Kills", $"{session.Kills}");
            Show("Walking", $"{player.WalkSpeed:0.0} m/s");
            Show("Sprinting", $"{player.SprintSpeed:0.0} m/s");
            Show("Damage bonus", $"+{bonus * 100f:0}%");
            Show("Protection", $"{(1f - Armor.DamageFactor(player.Worn)) * 100f:0}%");
            Show("Weapon", weapon.DisplayName);
            Show("Weapon damage", $"{weapon.Damage * (1f + bonus):0}{pellets}");
            Show("Attacks", $"{1f / Mathf.Max(0.01f, weapon.SecondsBetweenShots):0.0} per second");
            Show("Zombies hear it", weapon.IsLoud ? $"{weapon.NoiseRange:0} m away" : "no");
            Show("Sneak attack", weapon.Kind == WeaponKind.Melee ? $"x {weapon.SneakMultiplier:0.#}" : "melee only");
        }

        private void Show(string title, string value)
        {
            if (!values.TryGetValue(title, out Label label))
            {
                VisualElement row = UiStyle.CreateLine();
                row.style.justifyContent = Justify.SpaceBetween;
                row.style.height = 28f;
                row.style.borderBottomWidth = 1f;
                row.style.borderBottomColor = new Color(1f, 1f, 1f, 0.05f);
                row.Add(UiStyle.CreateFaint(title, 14));
                row.Add(label = UiStyle.CreateText("", 14, TextAnchor.MiddleRight));
                stats.Add(row);
                values.Add(title, label);
            }

            label.text = value;
        }
    }
}

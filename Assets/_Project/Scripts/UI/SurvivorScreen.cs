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

        // What lies below the bag: the open box, or the ground.
        private readonly List<SlotRow> found = new List<SlotRow>();
        private readonly VisualElement below = new VisualElement();
        private readonly VisualElement foundList = new VisualElement();
        private readonly Label belowTitle;
        private readonly Label belowHint;
        private readonly Button takeAll;

        // The stack that the pointer holds.
        private readonly VisualElement ghost;
        private int held = -1;
        private bool isFromBox;
        private bool isDragging;
        private Vector2 pressedAt;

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
            nextBag.style.marginTop = 6f;
            nextBag.style.flexShrink = 0f;
            InTwoColumns(list);
            InTwoColumns(foundList);

            below.style.flexGrow = 1f;
            below.style.marginTop = 10f;
            below.style.paddingLeft = below.style.paddingRight = 10f;
            below.style.paddingTop = 8f;
            below.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            VisualElement title = UiStyle.CreateLine();
            title.style.justifyContent = Justify.SpaceBetween;
            title.style.height = 30f;
            title.style.flexShrink = 0f;
            title.Add(belowTitle = UiStyle.CreateHead("", 17));
            title.Add(takeAll = UiStyle.CreateButton("Take all   (F)", () => input.RequestTake(PlayerIntent.TakeAll)));
            takeAll.style.height = 26f;
            takeAll.style.marginTop = takeAll.style.marginBottom = 0f;
            below.Add(title);
            below.Add(foundList);
            below.Add(belowHint = UiStyle.CreateFaint("", 14, TextAnchor.MiddleCenter));
            belowHint.style.flexGrow = 1f;
            bag.Add(below);

            Add(stats = UiStyle.CreateSection("Survivor", out _));
            stats.style.width = 250f;

            Add(ghost = UiStyle.CreatePicture(46f));
            ghost.style.position = Position.Absolute;
            ghost.pickingMode = PickingMode.Ignore;
            UiStyle.Show(ghost, false);
            // Here and not on the rows, because the pointer leaves them while it drags.
            RegisterCallback<PointerMoveEvent>(move => Drag(move.position));
            RegisterCallback<PointerUpEvent>(up =>
            {
                if (up.button != 0) return;
                // First, because letting go of the pointer also lets go of the stack.
                Drop(up.position);
                if (this.HasPointerCapture(up.pointerId)) this.ReleasePointer(up.pointerId);
            });
            // Another window took the pointer away.
            RegisterCallback<PointerCaptureOutEvent>(_ => LetGo());
        }

        public void Refresh()
        {
            vitals.Refresh();
            body.Refresh(player.Wounds);
            ShowStats();
            ShowGear();
            while (slots.Count < player.Inventory.Slots.Count) AddSlot();
            for (int i = 0; i < slots.Count; i++) slots[i].Set(player.Inventory.Slots[i]);
            ShowBelow();

            int used = player.Inventory.Slots.Count(slot => !slot.IsEmpty);
            bagState.text = $"{player.BagName}     {used} / {slots.Count}";
            RecipeConfig next = player.Recipes.Where((recipe, i) => recipe.Result.BagSlots > 0 && player.CanLearn(i))
                .FirstOrDefault();
            nextBag.text = next == null ? "" : $"Next: {next.Result.DisplayName}, {next.Result.BagSlots} slots.  " +
                string.Join(", ", next.Ingredients.Select(part =>
                    $"{part.item.DisplayName} {player.Inventory.Count(part.item)}/{part.count}"));
        }

        private static void InTwoColumns(VisualElement rows)
        {
            rows.style.flexDirection = FlexDirection.Row;
            rows.style.flexWrap = Wrap.Wrap;
            rows.style.flexShrink = 0f;
        }

        private void ShowBelow()
        {
            IReadOnlyList<ItemStack<ItemConfig>> box = player.OpenBox;
            belowTitle.text = box == null ? "GROUND" : $"IN THE {input.BoxName.ToUpperInvariant()}";
            int count = 0;
            for (int i = 0; box != null && i < box.Count; i++)
            {
                if (i == found.Count) found.Add(CreateRow(foundList, "", i, true));
                found[i].Set(box[i]);
                if (!box[i].IsEmpty) count++;
            }

            // A box has many empty slots, which nobody needs to see.
            for (int i = 0; i < found.Count; i++) UiStyle.Show(found[i], box != null && i < box.Count && !box[i].IsEmpty);
            for (int i = 0; i < found.Count; i++) found[i].style.width = new Length(count > 6 ? 50f : 100f, LengthUnit.Percent);
            UiStyle.Show(takeAll, count > 0);
            belowHint.text = box == null ? "Drag something here to drop it" : count > 0 ? "" : "Nothing left. Drag something here to leave it";
            below.style.borderTopColor = below.style.borderBottomColor = below.style.borderLeftColor = below.style.borderRightColor = isDragging && !isFromBox ? UiStyle.Accent : UiStyle.Line;
            below.style.borderTopWidth = below.style.borderBottomWidth = below.style.borderLeftWidth = below.style.borderRightWidth = 1f;
            // Something can have taken it in the meantime.
            if (held >= 0 && HeldStack.IsEmpty) LetGo();
        }

        private ItemStack<ItemConfig> HeldStack
        {
            get
            {
                IReadOnlyList<ItemStack<ItemConfig>> from = isFromBox ? player.OpenBox : player.Inventory.Slots;
                return from != null && held < from.Count ? from[held] : default;
            }
        }

        private void AddSlot()
        {
            int index = slots.Count;
            slots.Add(CreateRow(list, index < LocalPlayerInput.NumberKeys ? $"{index + 1}" : "", index, false));
            // A large bag would not leave any room below it.
            const int oneColumn = 8;
            foreach (SlotRow row in slots) row.style.width = new Length(slots.Count > oneColumn ? 50f : 100f, LengthUnit.Percent);
        }

        private SlotRow CreateRow(VisualElement parent, string number, int index, bool isBox)
        {
            var row = new SlotRow(number, session.Catalog);
            row.RegisterCallback<PointerDownEvent>(press =>
            {
                if (press.button == 1 && !isBox) input.RequestDiscard(index);
                if (press.button != 0) return;
                held = index;
                isFromBox = isBox;
                isDragging = false;
                pressedAt = press.position;
                if (HeldStack.IsEmpty) held = -1;
                else this.CapturePointer(press.pointerId);
            });
            parent.Add(row);
            return row;
        }

        private void Drag(Vector2 pointer)
        {
            const float minWay = 6f;
            if (held < 0) return;
            if (!isDragging && (pointer - pressedAt).magnitude < minWay) return;
            if (!isDragging)
            {
                isDragging = true;
                UiStyle.SetPicture(ghost, HeldStack.Item.Picture);
                UiStyle.Show(ghost, true);
            }

            Vector2 place = this.WorldToLocal(pointer);
            ghost.style.left = place.x - 23f;
            ghost.style.top = place.y - 23f;
        }

        private void Drop(Vector2 pointer)
        {
            int index = held;
            bool wasDragging = isDragging, wasFromBox = isFromBox;
            LetGo();
            if (index < 0) return;
            bool isBoxOpen = player.OpenBox != null;
            if (!wasDragging)
            {
                // A click moves it to the other side, or uses it when there is none.
                if (wasFromBox) input.RequestTake(index);
                else if (isBoxOpen) input.RequestStore(index);
                else input.RequestUse(index);
                return;
            }

            if (below.worldBound.Contains(pointer))
            {
                if (wasFromBox) return;
                if (isBoxOpen) input.RequestStore(index);
                else input.RequestDiscard(index);
                return;
            }

            if (bag.worldBound.Contains(pointer))
            {
                if (wasFromBox) input.RequestTake(index);
                else for (int i = 0; i < slots.Count; i++) if (slots[i].worldBound.Contains(pointer)) input.RequestMove(index, i);
                return;
            }

            // Out of everything: thrown away.
            if (!wasFromBox) input.RequestDiscard(index);
        }

        private void LetGo()
        {
            held = -1;
            isDragging = false;
            UiStyle.Show(ghost, false);
        }

        /// <summary>Called while it is not shown.</summary>
        public void Close() => LetGo();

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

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
        private const float TileSize = 82f, BagWidth = 8f * (SlotTile.Size + 6f) + 34f;

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly List<SlotTile> slots = new List<SlotTile>();
        private readonly VisualElement bag, gear;
        private readonly VisualElement list = new VisualElement();
        private readonly Label bagState;
        private readonly Label nextBag;
        private readonly BodyView body;
        private readonly VitalsView vitals;
        private readonly SkillsPanel skills;
        private readonly Tile head, torso, back;
        private readonly Tile[] weapons = new Tile[PlayerWeapons.SlotCount];

        // The tabs above the bag. They only make other things faint, so that nothing changes its place.
        private readonly List<(ItemInfo.Group Group, Button Tab)> tabs = new List<(ItemInfo.Group, Button)>();
        private ItemInfo.Group shown;

        // What lies below the bag: the open box, or the ground.
        private readonly List<SlotTile> found = new List<SlotTile>();
        private readonly VisualElement below = new VisualElement();
        private readonly VisualElement foundList = new VisualElement();
        private readonly Label belowTitle;
        private readonly Label belowHint;
        private readonly Button takeAll;

        // What was clicked last, and what the pointer is on, which wins.
        private readonly VisualElement details;
        private readonly VisualElement detailPicture;
        private readonly Label detailName, detailKind, detailText;
        private readonly List<(VisualElement Row, Label Name, Label Value)> numbers = new List<(VisualElement, Label, Label)>();
        private readonly Button use, move, drop;
        // All of these are an ItemPlace, or -1.
        private int picked = -1, hovered = -1;
        private float clickedAt = -1f;

        // The stack that the pointer holds.
        private readonly VisualElement ghost;
        private int held = -1;
        private VisualElement target;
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

            gear = UiStyle.CreateSection("Equipment", out _);
            gear.style.width = 312f;
            var places = new VisualElement();
            places.style.flexDirection = FlexDirection.Row;
            places.style.justifyContent = Justify.SpaceBetween;
            places.style.alignItems = Align.Center;
            places.style.flexGrow = 1f;
            places.Add(body = new BodyView(1.12f, null));
            places.Add(CreateColumn(head = CreateTile("Head"), torso = CreateTile("Torso"), back = CreateTile("Back")));
            Watch(head.Root, ItemPlace.Head);
            Watch(torso.Root, ItemPlace.Torso);
            gear.Add(places);
            VisualElement ready = UiStyle.CreateLine();
            ready.style.justifyContent = Justify.SpaceBetween;
            ready.style.marginBottom = 10f;
            for (int i = 0; i < weapons.Length; i++)
            {
                weapons[i] = CreateTile(i == 0 ? "Weapon 1" : "Weapon 2");
                weapons[i].Root.style.width = 141f;
                Watch(weapons[i].Root, ItemPlace.Weapon + i);
                ready.Add(weapons[i].Root);
            }

            gear.Add(ready);
            gear.Add(vitals = new VitalsView(player));
            Add(gear);

            Add(bag = UiStyle.CreateSection("Inventory", out bagState));
            bag.style.width = BagWidth;
            bag.style.flexGrow = 1f;
            VisualElement line = UiStyle.CreateLine();
            line.style.marginBottom = 8f;
            line.style.flexShrink = 0f;
            foreach (ItemInfo.Group group in Enum.GetValues(typeof(ItemInfo.Group)))
            {
                var tab = new Button(() => shown = group) { text = group.ToString().ToUpperInvariant() };
                tab.AddToClassList("z-filter");
                tabs.Add((group, tab));
                line.Add(tab);
            }

            bag.Add(line);
            bag.Add(list);
            bag.Add(nextBag = UiStyle.CreateFaint("", 13));
            nextBag.style.marginTop = 4f;
            nextBag.style.flexShrink = 0f;
            InRows(list);
            InRows(foundList);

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

            VisualElement side = UiStyle.CreateSection("Details", out _);
            side.style.width = 300f;
            Add(side);
            details = new VisualElement();
            details.style.height = 306f;
            details.style.flexShrink = 0f;
            VisualElement top = UiStyle.CreateLine();
            top.style.marginBottom = 8f;
            var frame = new VisualElement();
            frame.AddToClassList("z-tile");
            frame.AddToClassList("z-tile--picked");
            frame.style.width = frame.style.height = 78f;
            frame.style.alignItems = Align.Center;
            frame.style.justifyContent = Justify.Center;
            frame.Add(detailPicture = UiStyle.CreatePicture(64f));
            top.Add(frame);
            var names = new VisualElement();
            names.style.marginLeft = 6f;
            names.style.flexGrow = names.style.flexShrink = 1f;
            names.Add(detailName = UiStyle.CreateHead("", 21));
            detailName.style.whiteSpace = WhiteSpace.Normal;
            names.Add(detailKind = UiStyle.CreateFaint("", 13));
            top.Add(names);
            details.Add(top);
            const int rows = 4;
            for (int i = 0; i < rows; i++)
            {
                VisualElement row = UiStyle.CreateLine();
                row.style.justifyContent = Justify.SpaceBetween;
                row.style.height = 23f;
                Label name = UiStyle.CreateFaint("", 13), value = UiStyle.CreateText("", 13, TextAnchor.MiddleRight);
                row.Add(name);
                row.Add(value);
                details.Add(row);
                numbers.Add((row, name, value));
            }

            details.Add(detailText = UiStyle.CreateFaint("", 12, TextAnchor.UpperLeft));
            detailText.style.whiteSpace = WhiteSpace.Normal;
            detailText.style.marginTop = 6f;
            detailText.style.flexGrow = 1f;
            details.Add(use = UiStyle.CreateButton("", UsePicked, true));
            VisualElement others = UiStyle.CreateLine();
            others.Add(move = UiStyle.CreateButton("", MovePicked));
            others.Add(drop = UiStyle.CreateButton("Drop", DropPicked));
            move.style.flexGrow = drop.style.flexGrow = 1f;
            move.style.flexBasis = drop.style.flexBasis = 0f;
            drop.style.marginLeft = 6f;
            details.Add(others);
            side.Add(details);
            side.Add(skills = new SkillsPanel(player, input));
            skills.style.marginTop = 12f;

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
            skills.Refresh();
            body.Refresh(player.Wounds);
            ShowGear();
            while (slots.Count < player.Inventory.Slots.Count) AddSlot();
            // Another box, or none: what was picked in it is gone.
            if (StackAt(picked).IsEmpty) picked = -1;
            for (int i = 0; i < slots.Count; i++) slots[i].Set(player.Inventory.Slots[i], picked == i, IsOther(player.Inventory.Slots[i]));
            foreach ((ItemInfo.Group group, Button tab) in tabs) tab.EnableInClassList("z-filter--picked", group == shown);
            ShowBelow();
            ShowDetails();

            int used = player.Inventory.Slots.Count(slot => !slot.IsEmpty);
            bagState.text = $"{player.BagName}     {used} / {slots.Count}";
            RecipeConfig next = player.Recipes.Where((recipe, i) => recipe.Result.BagSlots > 0 && player.CanLearn(i))
                .FirstOrDefault();
            nextBag.text = next == null ? "" : $"Next: {next.Result.DisplayName}, {next.Result.BagSlots} slots.  " +
                string.Join(", ", next.Ingredients.Select(part =>
                    $"{part.item.DisplayName} {player.Inventory.Count(part.item)}/{part.count}"));
        }

        private bool IsOther(in ItemStack<ItemConfig> stack) =>
            shown != ItemInfo.Group.All && !stack.IsEmpty && ItemInfo.GroupOf(stack.Item, session.Catalog) != shown;

        private static void InRows(VisualElement tiles)
        {
            tiles.style.flexDirection = FlexDirection.Row;
            tiles.style.flexWrap = Wrap.Wrap;
            tiles.style.flexShrink = 0f;
        }

        private ItemStack<ItemConfig> StackAt(int place)
        {
            if (ItemPlace.IsWorn(place)) return player.WornAt(place) is ItemConfig worn ? new ItemStack<ItemConfig>(worn, 1) : default;
            IReadOnlyList<ItemStack<ItemConfig>> from = ItemPlace.IsBox(place) ? player.OpenBox : ItemPlace.IsBag(place) ? player.Inventory.Slots : null;
            int index = ItemPlace.IsBox(place) ? place - ItemPlace.Box : place;
            return from != null && index < from.Count ? from[index] : default;
        }

        /// <summary>Where something is worn, or null. A weapon goes into a free slot, or takes the place of the one in the hand.</summary>
        private int? WearPlaceOf(ItemConfig item)
        {
            if (item.Wears != Gear.None) return item.Wears == Gear.Helmet ? ItemPlace.Head : ItemPlace.Torso;
            if (item.Weapon == null) return null;
            for (int i = 0; i < weapons.Length; i++) if (player.Weapons.InSlot(i) == null) return ItemPlace.Weapon + i;
            return ItemPlace.Weapon + (player.Weapons.Current == player.Weapons.InSlot(1) ? 1 : 0);
        }

        private void ShowDetails()
        {
            ItemStack<ItemConfig> hover = StackAt(hovered), pick = StackAt(picked);
            ItemConfig item = !hover.IsEmpty ? hover.Item : pick.IsEmpty ? null : pick.Item;
            UiStyle.SetPicture(detailPicture, item == null ? null : item.Picture);
            detailName.text = item == null ? "Nothing chosen" : item.DisplayName;
            detailKind.text = item == null ? "" : ItemInfo.KindOf(item, session.Catalog);
            detailText.text = item == null ? "Click on something in the bag. Two clicks use it at once." : ItemInfo.TextOf(item, session.Catalog);
            (string Name, string Value)[] lines = item == null ? new (string, string)[0] : ItemInfo.NumbersOf(item).ToArray();
            for (int i = 0; i < numbers.Count; i++)
            {
                UiStyle.Show(numbers[i].Row, i < lines.Length);
                if (i >= lines.Length) continue;
                numbers[i].Name.text = lines[i].Name;
                numbers[i].Value.text = lines[i].Value;
            }

            // The buttons are for what was clicked, because the pointer has to leave it on the way to them.
            bool isBox = ItemPlace.IsBox(picked), isWorn = ItemPlace.IsWorn(picked), isBoxOpen = player.OpenBox != null;
            string action = pick.IsEmpty ? null : isWorn ? "Put into the bag" : isBox && pick.Item.Throws != ThrowKind.None ? null : ItemInfo.ActionOf(pick.Item);
            use.text = action ?? "";
            use.style.visibility = action != null ? Visibility.Visible : Visibility.Hidden;
            move.text = isBox ? "Take" : "Put away";
            UiStyle.Show(move, !pick.IsEmpty && isBoxOpen);
            UiStyle.Show(drop, !pick.IsEmpty && !isBox && !(isWorn && isBoxOpen));
            drop.style.marginLeft = isBoxOpen ? 6f : 0f;
        }

        private void UsePicked()
        {
            ItemStack<ItemConfig> stack = StackAt(picked);
            if (stack.IsEmpty) return;
            if (ItemPlace.IsWorn(picked)) input.RequestMove(picked, ItemPlace.AnyInBag);
            else if (ItemPlace.IsBox(picked) && WearPlaceOf(stack.Item) is int place) input.RequestMove(picked, place);
            else input.RequestUse(picked);
        }

        private void MovePicked()
        {
            if (ItemPlace.IsBox(picked)) input.RequestTake(picked - ItemPlace.Box);
            else if (ItemPlace.IsBag(picked)) input.RequestStore(picked);
            else if (ItemPlace.IsWorn(picked)) input.RequestMove(picked, ItemPlace.Below);
        }

        private void DropPicked()
        {
            if (ItemPlace.IsBag(picked)) input.RequestDiscard(picked);
            else if (ItemPlace.IsWorn(picked)) input.RequestMove(picked, ItemPlace.Below);
        }

        private void ShowBelow()
        {
            IReadOnlyList<ItemStack<ItemConfig>> box = player.OpenBox;
            belowTitle.text = box == null ? "GROUND" : $"IN THE {input.BoxName.ToUpperInvariant()}";
            int count = 0;
            for (int i = 0; box != null && i < box.Count; i++)
            {
                if (i == found.Count) found.Add(CreateSlot(foundList, "", ItemPlace.Box + i));
                found[i].Set(box[i], picked == ItemPlace.Box + i, IsOther(box[i]));
                if (!box[i].IsEmpty) count++;
            }

            // A box has many empty slots, which nobody needs to see.
            for (int i = 0; i < found.Count; i++) UiStyle.Show(found[i], box != null && i < box.Count && !box[i].IsEmpty);
            UiStyle.Show(takeAll, count > 0);
            belowHint.text = box == null ? "Drag something here to drop it" : count > 0 ? "" : "Nothing left. Drag something here to leave it";
            below.style.borderTopColor = below.style.borderBottomColor = below.style.borderLeftColor = below.style.borderRightColor = isDragging && !ItemPlace.IsBox(held) ? UiStyle.Accent : UiStyle.Line;
            below.style.borderTopWidth = below.style.borderBottomWidth = below.style.borderLeftWidth = below.style.borderRightWidth = 1f;
            // Something can have taken it in the meantime.
            if (held >= 0 && HeldStack.IsEmpty) LetGo();
        }

        private ItemStack<ItemConfig> HeldStack => StackAt(held);

        private void AddSlot() => slots.Add(CreateSlot(list, slots.Count < LocalPlayerInput.NumberKeys ? $"{slots.Count + 1}" : "", slots.Count));

        private SlotTile CreateSlot(VisualElement parent, string number, int place)
        {
            var tile = new SlotTile(number);
            Watch(tile, place);
            parent.Add(tile);
            return tile;
        }

        /// <summary>Lets the pointer look at a place, pick it and drag from it.</summary>
        private void Watch(VisualElement tile, int place)
        {
            tile.RegisterCallback<PointerEnterEvent>(_ => hovered = place);
            tile.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (hovered == place) hovered = -1;
            });
            tile.RegisterCallback<PointerDownEvent>(press =>
            {
                if (StackAt(place).IsEmpty) return;
                if (press.button == 1 && ItemPlace.IsBag(place)) input.RequestDiscard(place);
                if (press.button != 0) return;
                held = place;
                isDragging = false;
                pressedAt = press.position;
                this.CapturePointer(press.pointerId);
            });
        }

        /// <summary>The tile below the pointer with its place, or null.</summary>
        private (VisualElement Tile, int Place)? TileAt(Vector2 pointer)
        {
            for (int i = 0; i < slots.Count; i++) if (slots[i].worldBound.Contains(pointer)) return (slots[i], i);
            // Empty ones in a box are not shown.
            for (int i = 0; i < found.Count; i++) if (!StackAt(ItemPlace.Box + i).IsEmpty && found[i].worldBound.Contains(pointer)) return (found[i], ItemPlace.Box + i);
            for (int i = 0; i < weapons.Length; i++) if (weapons[i].Root.worldBound.Contains(pointer)) return (weapons[i].Root, ItemPlace.Weapon + i);
            if (head.Root.worldBound.Contains(pointer)) return (head.Root, ItemPlace.Head);
            return torso.Root.worldBound.Contains(pointer) ? (torso.Root, ItemPlace.Torso) : ((VisualElement, int)?)null;
        }

        private void Mark(VisualElement tile)
        {
            if (tile == target) return;
            target?.RemoveFromClassList("z-tile--target");
            target = tile;
            target?.AddToClassList("z-tile--target");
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

            Mark(TileAt(pointer)?.Tile);
            Vector2 place = this.WorldToLocal(pointer);
            ghost.style.left = place.x - 23f;
            ghost.style.top = place.y - 23f;
        }

        private void Drop(Vector2 pointer)
        {
            int from = held;
            bool wasDragging = isDragging;
            ItemStack<ItemConfig> stack = StackAt(from);
            LetGo();
            if (from < 0 || stack.IsEmpty) return;
            bool isBoxOpen = player.OpenBox != null;
            if (!wasDragging)
            {
                // The first click shows it. The second one moves it to the other side, or uses it when there is none.
                const float twice = 0.35f;
                bool isSecond = from == picked && Time.unscaledTime - clickedAt < twice;
                picked = from;
                clickedAt = isSecond ? -1f : Time.unscaledTime;
                if (!isSecond) return;
                if (isBoxOpen && !ItemPlace.IsWorn(from)) MovePicked();
                else UsePicked();
                return;
            }

            // Onto another place, from where the other thing comes back.
            if (TileAt(pointer) is (VisualElement _, int to))
            {
                if (to != from) input.RequestMove(from, to);
            }
            else if (below.worldBound.Contains(pointer))
            {
                if (ItemPlace.IsBag(from) && isBoxOpen) input.RequestStore(from);
                else if (ItemPlace.IsBag(from)) input.RequestDiscard(from);
                else if (ItemPlace.IsWorn(from)) input.RequestMove(from, ItemPlace.Below);
            }
            else if (bag.worldBound.Contains(pointer))
            {
                if (ItemPlace.IsBox(from)) input.RequestTake(from - ItemPlace.Box);
                else if (ItemPlace.IsWorn(from)) input.RequestMove(from, ItemPlace.AnyInBag);
            }
            else if (gear.worldBound.Contains(pointer))
            {
                // Anywhere on the body is good enough.
                if (!ItemPlace.IsWorn(from) && WearPlaceOf(stack.Item) is int place) input.RequestMove(from, place);
            }
            // Out of everything: thrown away.
            else if (ItemPlace.IsBag(from)) input.RequestDiscard(from);
        }

        private void LetGo()
        {
            held = -1;
            isDragging = false;
            Mark(null);
            UiStyle.Show(ghost, false);
        }

        /// <summary>Called while it is not shown.</summary>
        public void Close() => LetGo();

        private void ShowGear()
        {
            Show(head, (player.Worn & Gear.Helmet) != 0, item => (item.Wears & Gear.Helmet) != 0);
            Show(torso, (player.Worn & Gear.Vest) != 0, item => (item.Wears & Gear.Vest) != 0);
            Show(back, player.BagLevel > 0, item => item.BagSlots > 0 && item.BagSlots == player.Inventory.Slots.Count);
            for (int i = 0; i < weapons.Length; i++)
            {
                OwnedWeapon owned = player.Weapons.InSlot(i);
                Show(weapons[i], owned != null, item => item.Weapon == owned.Config);
                weapons[i].Name.text = owned == null ? "Empty" : owned.Config.DisplayName;
                weapons[i].Root.EnableInClassList("z-tile--picked", owned != null && owned == player.Weapons.Current);
            }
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
            tile.Root.style.height = TileSize + 20f;
            tile.Root.style.marginTop = tile.Root.style.marginBottom = 4f;
            tile.Root.style.paddingLeft = tile.Root.style.paddingRight = 4f;
            tile.Root.style.paddingTop = 3f;
            tile.Root.style.alignItems = Align.Center;
            tile.Root.style.justifyContent = Justify.SpaceBetween;
            // Its colours are in the style sheet, or it could not light up.
            tile.Root.AddToClassList("z-tile");
            tile.Root.style.marginRight = 0f;
            Label place = UiStyle.CreateFaint(title.ToUpperInvariant(), 10);
            place.style.alignSelf = Align.FlexStart;
            tile.Root.Add(place);
            tile.Root.Add(tile.Picture = UiStyle.CreatePicture(52f));
            tile.Root.Add(tile.Name = UiStyle.CreateText("", 11));
            tile.Name.style.height = 20f;
            return tile;
        }
    }
}

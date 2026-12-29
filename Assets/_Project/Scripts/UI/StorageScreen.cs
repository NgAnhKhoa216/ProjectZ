using System;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>An open storage box next to the bag. A click moves a stack to the other side.</summary>
    internal sealed class StorageScreen : VisualElement
    {
        private const int Columns = 4;

        private readonly PlayerCharacter player;
        private readonly Side box;
        private readonly Side bag;

        private sealed class Side
        {
            public Label Title;
            public VisualElement Grid;
            public Action<int> OnClick;
            public readonly List<SlotView> Slots = new List<SlotView>();
        }

        public StorageScreen(PlayerCharacter player, LocalPlayerInput input)
        {
            this.player = player;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            VisualElement panel = UiStyle.CreatePanel(18f);
            var sides = new VisualElement();
            sides.style.flexDirection = FlexDirection.Row;
            sides.Add(CreateSide(input.RequestTake, out box));
            sides.Add(CreateSide(input.RequestStore, out bag));
            panel.Add(sides);
            Label hint = UiStyle.CreateText("Click  move to the other side     E or Esc  close", 13);
            hint.style.color = UiStyle.Faint;
            hint.style.marginTop = 12f;
            panel.Add(hint);
            Add(panel);
        }

        public void Refresh()
        {
            Show(box, "Storage box", player.OpenBox);
            Show(bag, player.BagName, player.Inventory.Slots);
        }

        private static VisualElement CreateSide(Action<int> onClick, out Side side)
        {
            side = new Side { OnClick = onClick, Grid = new VisualElement() };
            var column = new VisualElement();
            column.style.width = Columns * 97f;
            column.style.marginLeft = column.style.marginRight = 10f;
            column.Add(side.Title = UiStyle.CreateText("", 22, TextAnchor.MiddleLeft));
            side.Grid.style.flexDirection = FlexDirection.Row;
            side.Grid.style.flexWrap = Wrap.Wrap;
            side.Grid.style.marginTop = 8f;
            column.Add(side.Grid);
            return column;
        }

        private static void Show(Side side, string title, IReadOnlyList<ItemStack<ItemConfig>> stacks)
        {
            if (stacks == null) return;
            while (side.Slots.Count < stacks.Count)
            {
                int index = side.Slots.Count;
                var slot = new SlotView("");
                slot.style.marginTop = 4f;
                slot.RegisterCallback<PointerDownEvent>(_ => side.OnClick(index));
                side.Slots.Add(slot);
                side.Grid.Add(slot);
            }

            side.Title.text = title;
            for (int i = 0; i < stacks.Count; i++) side.Slots[i].Set(stacks[i]);
        }
    }
}

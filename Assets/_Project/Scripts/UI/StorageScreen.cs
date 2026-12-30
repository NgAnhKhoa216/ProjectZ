using System;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>An open storage box next to the bag. A click moves a stack to the other side.</summary>
    internal sealed class StorageScreen : VisualElement
    {
        private readonly PlayerCharacter player;
        private readonly ContentCatalog catalog;
        private readonly Side box;
        private readonly Side bag;

        private sealed class Side
        {
            public Label State;
            public VisualElement List;
            public Action<int> OnClick;
            public readonly List<SlotRow> Slots = new List<SlotRow>();
        }

        public StorageScreen(PlayerCharacter player, LocalPlayerInput input, ContentCatalog catalog)
        {
            this.catalog = catalog;
            this.player = player;
            style.flexDirection = FlexDirection.Row;
            Add(CreateSide("Storage box", input.RequestTake, out box));
            Add(CreateSide("Inventory", input.RequestStore, out bag));
        }

        public void Refresh()
        {
            Show(box, player.OpenBox);
            Show(bag, player.Inventory.Slots);
        }

        private static VisualElement CreateSide(string title, Action<int> onClick, out Side side)
        {
            side = new Side { OnClick = onClick, List = new VisualElement() };
            VisualElement section = UiStyle.CreateSection(title, out side.State);
            section.style.flexGrow = 1f;
            section.style.flexBasis = 0f;
            section.Add(side.List);
            return section;
        }

        private void Show(Side side, IReadOnlyList<ItemStack<ItemConfig>> stacks)
        {
            if (stacks == null) return;
            while (side.Slots.Count < stacks.Count)
            {
                int index = side.Slots.Count;
                var slot = new SlotRow("", catalog);
                slot.RegisterCallback<PointerDownEvent>(_ => side.OnClick(index));
                side.Slots.Add(slot);
                side.List.Add(slot);
            }

            int used = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                side.Slots[i].Set(stacks[i]);
                if (!stacks[i].IsEmpty) used++;
            }

            side.State.text = $"{used} / {stacks.Count}";
        }
    }
}

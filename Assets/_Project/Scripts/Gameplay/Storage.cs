using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>A built box that keeps things. Only the host knows what is in it, and tells whoever has it open.</summary>
    public sealed class Storage : MonoBehaviour, IInteractable, IContainer
    {
        public const int SlotCount = 16;

        public Inventory<ItemConfig> Items { get; } = new Inventory<ItemConfig>(SlotCount, item => item.MaxStack);

        public string Verb => "Open the storage box";
        public bool IsEmpty => false;
        public float Seconds => 0f;

        public bool Interact(PlayerCharacter player)
        {
            player.ToggleBox(this);
            return true;
        }

        public void OnItemsMoved()
        {
        }

        public List<StackSave> Describe(ContentCatalog catalog)
        {
            var saves = new List<StackSave>();
            foreach (ItemStack<ItemConfig> slot in Items.Slots)
            {
                if (!slot.IsEmpty) saves.Add(new StackSave { item = catalog.IdOf(slot.Item), count = slot.Count });
            }

            return saves;
        }

        public void Restore(List<StackSave> saves, ContentCatalog catalog)
        {
            // Null in a file from before there were boxes.
            if (saves == null) return;
            foreach (StackSave save in saves)
            {
                ItemConfig item = catalog.ItemAt(save.item);
                if (item != null) Items.Add(item, save.count);
            }
        }
    }
}

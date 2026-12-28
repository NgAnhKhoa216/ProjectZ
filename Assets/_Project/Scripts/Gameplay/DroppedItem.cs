using System;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>A stack of items on the ground.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DroppedItem : MonoBehaviour, IInteractable
    {
        /// <summary>Raised on the host when somebody took all or a part of it.</summary>
        public event Action<DroppedItem> Taken;

        public ushort Id { get; private set; }
        public ItemConfig Item { get; private set; }
        public int Count { get; private set; }

        public string Verb => $"Pick up {Item.DisplayName}  x{Count}";
        public bool IsEmpty => Count == 0;
        public float Seconds => 0f;

        public void Set(ushort id, ItemConfig item, int count)
        {
            Id = id;
            Item = item;
            Count = count;
        }

        public bool Interact(Inventory<ItemConfig> inventory)
        {
            int left = inventory.Add(Item, Count);
            if (left == Count) return false;
            Count = left;
            Taken?.Invoke(this);
            return IsEmpty;
        }
    }
}

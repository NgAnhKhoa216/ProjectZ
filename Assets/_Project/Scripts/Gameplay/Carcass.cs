using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>The meat of a dead animal, or what a dead zombie has in its pockets. Its trigger collider is only on while there is something.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Carcass : MonoBehaviour, IInteractable, IContainer
    {
        [SerializeField] private string verb = "Take meat";

        private Collider reach;
        private bool isShownFull;
        private bool isOpened;

        public string Verb => verb;
        public Inventory<ItemConfig> Items { get; } = new Inventory<ItemConfig>(Storage.SlotCount, item => item.MaxStack);

        public bool IsEmpty => Items.IsEmpty && !isShownFull;
        public float Seconds => isOpened ? 0f : 2f;

        private void Awake()
        {
            reach = GetComponent<Collider>();
            reach.enabled = false;
        }

        /// <summary>Called on the host when it dies.</summary>
        public void Fill(IEnumerable<ItemStack<ItemConfig>> items)
        {
            foreach (ItemStack<ItemConfig> stack in items) Items.Add(stack.Item, stack.Count);
            reach.enabled = !IsEmpty;
        }

        /// <summary>Copies whether there is still something for the host.</summary>
        public void Mirror(bool isFull)
        {
            isShownFull = isFull;
            reach.enabled = isFull;
        }

        public bool Interact(PlayerCharacter player)
        {
            isOpened = true;
            player.ToggleBox(this);
            return true;
        }

        public void OnItemsMoved() => reach.enabled = !IsEmpty;
    }
}

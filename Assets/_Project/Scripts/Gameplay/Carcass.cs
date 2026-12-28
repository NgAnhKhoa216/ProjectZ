using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>The meat of a dead animal. Its trigger collider is only on while there is some.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Carcass : MonoBehaviour, IInteractable
    {
        private Collider reach;
        private ItemConfig item;
        private int count;

        public string Verb => "Take meat";
        public bool IsEmpty => count == 0;
        public float Seconds => 2f;

        private void Awake()
        {
            reach = GetComponent<Collider>();
            reach.enabled = false;
        }

        /// <summary>Called on the host when the animal dies.</summary>
        public void Fill(ItemConfig meat, int amount)
        {
            item = meat;
            SetCount(meat == null ? 0 : amount);
        }

        /// <summary>Copies whether the host's animal still has meat.</summary>
        public void Mirror(bool hasMeat) => SetCount(hasMeat ? 1 : 0);

        public bool Interact(Inventory<ItemConfig> inventory)
        {
            SetCount(inventory.Add(item, count));
            return IsEmpty;
        }

        private void SetCount(int amount)
        {
            count = amount;
            reach.enabled = amount > 0;
        }
    }
}

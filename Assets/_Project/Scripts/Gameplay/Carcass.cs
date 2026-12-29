using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>The meat of a dead animal, or what a dead zombie has in its pockets. Its trigger collider is only on while there is something.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Carcass : MonoBehaviour, IInteractable
    {
        [SerializeField] private string verb = "Take meat";

        private readonly List<ItemStack<ItemConfig>> contents = new List<ItemStack<ItemConfig>>();
        private Collider reach;
        private bool isShownFull;

        public string Verb => verb;
        public bool IsEmpty => contents.Count == 0 && !isShownFull;
        public float Seconds => 2f;

        private void Awake()
        {
            reach = GetComponent<Collider>();
            reach.enabled = false;
        }

        /// <summary>Called on the host when it dies.</summary>
        public void Fill(IEnumerable<ItemStack<ItemConfig>> items)
        {
            contents.AddRange(items);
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
            for (int i = contents.Count - 1; i >= 0; i--)
            {
                int left = player.Inventory.Add(contents[i].Item, contents[i].Count);
                if (left == 0) contents.RemoveAt(i);
                else contents[i] = new ItemStack<ItemConfig>(contents[i].Item, left);
            }

            reach.enabled = !IsEmpty;
            return IsEmpty;
        }
    }
}

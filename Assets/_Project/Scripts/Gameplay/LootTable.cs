using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>What a container can hold. Each entry is rolled on its own.</summary>
    [CreateAssetMenu(menuName = "Project Z/Loot Table")]
    public sealed class LootTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ItemConfig item;
            [Range(0f, 1f)] public float chance;
            [Min(1)] public int min;
            [Min(1)] public int max;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        /// <summary>Seconds until an emptied container refills. 0 means never.</summary>
        [field: SerializeField, Min(0f)] public float RestockSeconds { get; private set; } = 180f;

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>What is in it this time. Often not much, and sometimes nothing.</summary>
        public List<ItemStack<ItemConfig>> Roll()
        {
            var found = new List<ItemStack<ItemConfig>>();
            foreach (Entry entry in entries)
            {
                if (Random.value > entry.chance) continue;
                found.Add(new ItemStack<ItemConfig>(entry.item, Random.Range(entry.min, entry.max + 1)));
            }

            return found;
        }
    }
}

using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One thing that players can build.</summary>
    [CreateAssetMenu(menuName = "Project Z/Structure Config")]
    public sealed class StructureConfig : ScriptableObject
    {
        [SerializeField] private RecipeConfig.Ingredient[] cost = Array.Empty<RecipeConfig.Ingredient>();

        [field: SerializeField] public string DisplayName { get; private set; } = "Structure";
        [field: SerializeField] public Structure Prefab { get; private set; }

        /// <summary>Width, height and depth in metres.</summary>
        [field: SerializeField] public Vector3 Size { get; private set; } = new Vector3(2f, 1.1f, 0.3f);

        [field: SerializeField, Min(1f)] public float MaxHealth { get; private set; } = 250f;

        [field: Header("Repair")]
        [field: SerializeField] public ItemConfig RepairItem { get; private set; }

        /// <summary>Part of the full health that one item restores.</summary>
        [field: SerializeField, Range(0.05f, 1f)] public float RepairShare { get; private set; } = 0.4f;

        [field: Header("Trap")]
        [field: SerializeField] public bool IsTrap { get; private set; }
        [field: SerializeField, Min(0f)] public float TrapDamage { get; private set; }
        [field: SerializeField, Min(0.1f)] public float SecondsBetweenTrapHits { get; private set; } = 0.6f;

        /// <summary>Health the trap itself loses per zombie it hurts.</summary>
        [field: SerializeField, Min(0f)] public float TrapWear { get; private set; } = 5f;

        /// <summary>How long it holds a zombie. A trap that holds also catches players.</summary>
        [field: SerializeField, Min(0f)] public float HoldSeconds { get; private set; }

        public IReadOnlyList<RecipeConfig.Ingredient> Cost => cost;

        public bool CanAfford(Inventory<ItemConfig> inventory)
        {
            foreach (RecipeConfig.Ingredient part in cost)
            {
                if (inventory.Count(part.item) < part.count) return false;
            }

            return true;
        }

        public bool TryPay(Inventory<ItemConfig> inventory) => inventory.TrySpend(
            Array.ConvertAll(cost, part => new ItemStack<ItemConfig>(part.item, part.count)));
    }
}

using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Turns ingredients into an item.</summary>
    [CreateAssetMenu(menuName = "Project Z/Recipe Config")]
    public sealed class RecipeConfig : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ItemConfig item;
            [Min(1)] public int count;
        }

        [SerializeField] private Ingredient[] ingredients = Array.Empty<Ingredient>();

        [field: SerializeField] public ItemConfig Result { get; private set; }
        [field: SerializeField, Min(1)] public int ResultCount { get; private set; } = 1;

        /// <summary>Played when it is crafted. Empty is silent.</summary>
        [field: SerializeField] public SoundSet CraftSound { get; private set; } = new SoundSet(0.8f, 16f);

        public IReadOnlyList<Ingredient> Ingredients => ingredients;

        public bool HasIngredients(Inventory<ItemConfig> inventory)
        {
            foreach (Ingredient ingredient in ingredients)
            {
                if (inventory.Count(ingredient.item) < ingredient.count) return false;
            }

            return true;
        }

        /// <summary>Crafts once. Returns false, changing nothing, when it cannot.</summary>
        public bool TryCraft(Inventory<ItemConfig> inventory)
        {
            ItemStack<ItemConfig>[] cost = Array.ConvertAll(
                ingredients, part => new ItemStack<ItemConfig>(part.item, part.count));
            if (Result.BagSlots == 0) return inventory.TryExchange(cost, Result, ResultCount);
            if (!inventory.TrySpend(cost)) return false;
            inventory.Grow(Result.BagSlots);
            return true;
        }
    }
}

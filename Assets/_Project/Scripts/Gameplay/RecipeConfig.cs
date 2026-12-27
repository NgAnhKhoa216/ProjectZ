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
            return inventory.TryExchange(cost, Result, ResultCount);
        }
    }
}

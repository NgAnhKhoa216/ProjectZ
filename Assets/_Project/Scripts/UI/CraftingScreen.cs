using System.Collections.Generic;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>All recipes at the left, and what the chosen one needs at the right.</summary>
    internal sealed class CraftingScreen : VisualElement
    {
        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly List<Row> rows = new List<Row>();
        private readonly VisualElement picture;
        private readonly Label title;
        private readonly Label amount;
        private readonly VisualElement needs = new VisualElement();
        private readonly Button craft;

        /// <summary>One for each recipe. They stay, because one that is made again misses its click.</summary>
        private sealed class Row
        {
            public VisualElement Root;
            public Label State;
        }

        private readonly ScrollView recipes = new ScrollView();
        private int shownRecipe = -1;

        public CraftingScreen(PlayerCharacter player, LocalPlayerInput input)
        {
            this.player = player;
            this.input = input;
            style.flexDirection = FlexDirection.Row;
            VisualElement list = UiStyle.CreateSection("Recipes", out _);
            list.style.width = 430f;
            recipes.style.flexGrow = 1f;
            recipes.style.flexShrink = 1f;
            recipes.style.flexBasis = 0f;
            list.Add(recipes);
            for (int i = 0; i < player.Recipes.Count; i++) recipes.Add(CreateRow(i));
            Add(list);

            VisualElement detail = UiStyle.CreateSection("Needs", out _);
            detail.style.flexGrow = 1f;
            VisualElement head = UiStyle.CreateLine();
            head.style.marginTop = head.style.marginBottom = 10f;
            head.Add(picture = UiStyle.CreatePicture(84f));
            var texts = new VisualElement();
            texts.style.marginLeft = 16f;
            texts.Add(title = UiStyle.CreateHead("", 28));
            texts.Add(amount = UiStyle.CreateFaint("", 15));
            head.Add(texts);
            detail.Add(head);
            detail.Add(needs);
            detail.Add(craft = UiStyle.CreateButton("Craft", input.RequestCraft, true));
            craft.style.marginTop = 16f;
            craft.style.width = 220f;
            Add(detail);
        }

        public void Refresh()
        {
            // The keys and the wheel choose, and the list follows.
            if (shownRecipe != input.SelectedRecipe && input.SelectedRecipe < rows.Count) recipes.ScrollTo(rows[input.SelectedRecipe].Root);
            shownRecipe = input.SelectedRecipe;
            for (int i = 0; i < rows.Count; i++)
            {
                bool canLearn = player.CanLearn(i);
                UiStyle.Show(rows[i].Root, canLearn);
                if (!canLearn) continue;
                bool isReady = player.Recipes[i].HasIngredients(player.Inventory);
                rows[i].Root.style.backgroundColor = i == input.SelectedRecipe ? UiStyle.Selected : new StyleColor(StyleKeyword.Null);
                rows[i].Root.style.opacity = isReady ? 1f : 0.55f;
                rows[i].State.text = isReady ? "Ready" : "";
            }

            if (input.SelectedRecipe >= player.Recipes.Count) return;
            RecipeConfig recipe = player.Recipes[input.SelectedRecipe];
            UiStyle.SetPicture(picture, recipe.Result.Picture);
            title.text = recipe.Result.DisplayName;
            amount.text = recipe.Result.BagSlots > 0 ? $"{recipe.Result.BagSlots} slots" : $"Makes {recipe.ResultCount}";
            craft.SetEnabled(recipe.HasIngredients(player.Inventory));
            needs.Clear();
            foreach (RecipeConfig.Ingredient part in recipe.Ingredients) needs.Add(CreateNeed(part));
        }

        private VisualElement CreateNeed(RecipeConfig.Ingredient part)
        {
            int count = player.Inventory.Count(part.item);
            VisualElement line = UiStyle.CreateLine();
            line.style.height = 38f;
            line.Add(UiStyle.CreatePicture(30f));
            UiStyle.SetPicture(line[0], part.item.Picture);
            Label name = UiStyle.CreateText(part.item.DisplayName, 16, TextAnchor.MiddleLeft);
            name.style.marginLeft = 12f;
            name.style.width = 160f;
            line.Add(name);
            Label state = UiStyle.CreateHead($"{count} / {part.count}", 18);
            state.style.color = count >= part.count ? UiStyle.Good : UiStyle.Bad;
            line.Add(state);
            return line;
        }

        private VisualElement CreateRow(int index)
        {
            ItemConfig result = player.Recipes[index].Result;
            var row = new Row { Root = new VisualElement() };
            row.Root.AddToClassList("z-row");
            row.Root.style.flexDirection = FlexDirection.Row;
            row.Root.style.alignItems = Align.Center;
            row.Root.style.height = 40f;
            row.Root.style.paddingLeft = row.Root.style.paddingRight = 8f;
            VisualElement image = UiStyle.CreatePicture(32f);
            UiStyle.SetPicture(image, result.Picture);
            row.Root.Add(image);
            Label name = UiStyle.CreateText(result.DisplayName, 16, TextAnchor.MiddleLeft);
            name.style.marginLeft = 12f;
            name.style.flexGrow = 1f;
            row.Root.Add(name);
            row.Root.Add(row.State = UiStyle.CreateText("", 13, TextAnchor.MiddleRight));
            row.State.style.color = UiStyle.Good;
            row.Root.RegisterCallback<PointerDownEvent>(_ => input.ChooseRecipe(index));
            rows.Add(row);
            return row.Root;
        }
    }
}

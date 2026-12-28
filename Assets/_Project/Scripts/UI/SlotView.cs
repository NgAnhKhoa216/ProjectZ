using System.Linq;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>One inventory slot, in the bar at the bottom or in the bag.</summary>
    internal sealed class SlotView : VisualElement
    {
        private const float Width = 92f;
        private const float Height = 62f;

        private readonly Label key;
        private readonly Label itemName;
        private readonly string number;

        /// <param name="number">The key that uses it, or empty when it has none.</param>
        public SlotView(string number)
        {
            this.number = number;
            style.backgroundColor = UiStyle.Panel;
            style.paddingTop = style.paddingBottom = style.paddingLeft = style.paddingRight = 4f;
            style.width = Width;
            style.height = Height;
            style.marginLeft = style.marginRight = 2f;
            UiStyle.SetCorners(this, 4f);
            UiStyle.SetBorder(this, 1f, new Color(1f, 1f, 1f, 0.12f));

            Add(key = UiStyle.CreateText("", 12, TextAnchor.MiddleLeft));
            key.style.color = UiStyle.Faint;
            Add(itemName = UiStyle.CreateText("", 14));
            itemName.style.flexGrow = 1f;
        }

        public void Set(in ItemStack<ItemConfig> stack)
        {
            key.text = stack.IsEmpty ? number : $"{number}    x{stack.Count}";
            itemName.text = stack.IsEmpty ? "" : stack.Item.DisplayName;
            // Two words go on two lines, so only a long word needs a smaller size.
            int longestWord = itemName.text.Split(' ').Max(word => word.Length);
            itemName.style.fontSize = longestWord > 9 ? 11 : 14;
            style.opacity = stack.IsEmpty ? 0.5f : 1f;
        }
    }
}

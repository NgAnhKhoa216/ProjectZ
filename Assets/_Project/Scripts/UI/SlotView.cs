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
        private const float Height = 66f;
        private const float PictureSize = 46f;

        private readonly Label key;
        private readonly Label count;
        private readonly Label itemName;
        private readonly VisualElement picture;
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

            Add(picture = UiStyle.CreatePicture(PictureSize));
            picture.style.position = Position.Absolute;
            picture.style.left = (Width - PictureSize) / 2f;
            picture.style.top = 1f;
            Add(key = UiStyle.CreateText("", 12, TextAnchor.MiddleLeft));
            key.style.color = UiStyle.Faint;
            Add(count = UiStyle.CreateText("", 12, TextAnchor.UpperRight));
            count.style.position = Position.Absolute;
            count.style.right = 5f;
            count.style.top = 4f;
            Add(itemName = UiStyle.CreateText("", 11, TextAnchor.LowerCenter));
            itemName.style.flexGrow = 1f;
            itemName.style.whiteSpace = WhiteSpace.NoWrap;
        }

        public void Set(in ItemStack<ItemConfig> stack)
        {
            key.text = number;
            count.text = stack.IsEmpty || stack.Item.MaxStack == 1 ? "" : $"x{stack.Count}";
            itemName.text = stack.IsEmpty ? "" : stack.Item.DisplayName;
            UiStyle.SetPicture(picture, stack.IsEmpty ? null : stack.Item.Picture);
            style.opacity = stack.IsEmpty ? 0.5f : 1f;
        }
    }
}

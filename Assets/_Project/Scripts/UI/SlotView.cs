using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>One inventory slot as a small square, in the bar at the bottom.</summary>
    internal sealed class SlotView : VisualElement
    {
        private const float Size = 54f;
        private const float PictureSize = 42f;

        private readonly Label count;
        private readonly VisualElement picture;

        /// <param name="number">The key that uses it.</param>
        public SlotView(string number)
        {
            pickingMode = PickingMode.Ignore;
            style.backgroundColor = UiStyle.Panel;
            style.width = style.height = Size;
            style.marginLeft = style.marginRight = 2f;
            UiStyle.SetBorder(this, 1f, UiStyle.Line);
            UiStyle.SetCorners(this, 2f);

            Add(picture = UiStyle.CreatePicture(PictureSize));
            picture.style.position = Position.Absolute;
            picture.style.left = picture.style.top = (Size - PictureSize) / 2f;
            Label key = UiStyle.CreateFaint(number, 11);
            key.style.position = Position.Absolute;
            key.style.left = 4f;
            key.style.top = 1f;
            Add(key);
            Add(count = UiStyle.CreateHead("", 15, TextAnchor.LowerRight));
            count.style.position = Position.Absolute;
            count.style.right = 4f;
            count.style.bottom = 0f;
        }

        public void Set(in ItemStack<ItemConfig> stack)
        {
            count.text = stack.IsEmpty || stack.Item.MaxStack == 1 ? "" : $"{stack.Count}";
            UiStyle.SetPicture(picture, stack.IsEmpty ? null : stack.Item.Picture);
            style.opacity = stack.IsEmpty ? 0.55f : 1f;
        }
    }

    /// <summary>One slot as a square that can be clicked and dragged, on the inventory screen.</summary>
    internal sealed class SlotTile : VisualElement
    {
        public const float Size = 66f;
        private const float PictureSize = 50f;

        private readonly Label count;
        private readonly VisualElement picture;

        /// <param name="number">The key that uses it, or empty when it has none.</param>
        public SlotTile(string number)
        {
            AddToClassList("z-tile");
            style.width = style.height = Size;
            Add(picture = UiStyle.CreatePicture(PictureSize));
            picture.style.position = Position.Absolute;
            picture.style.left = picture.style.top = (Size - PictureSize) / 2f - 1f;
            Label key = UiStyle.CreateFaint(number, 11);
            key.pickingMode = PickingMode.Ignore;
            key.style.position = Position.Absolute;
            key.style.left = 4f;
            key.style.top = 1f;
            Add(key);
            Add(count = UiStyle.CreateHead("", 16, TextAnchor.LowerRight));
            count.pickingMode = PickingMode.Ignore;
            count.style.position = Position.Absolute;
            count.style.right = 5f;
            count.style.bottom = 1f;
        }

        /// <param name="stack">What is in it.</param>
        /// <param name="isPicked">Whether the details show it.</param>
        /// <param name="isFaint">Whether the chosen tab is about something else.</param>
        public void Set(in ItemStack<ItemConfig> stack, bool isPicked, bool isFaint)
        {
            count.text = stack.IsEmpty || stack.Item.MaxStack == 1 ? "" : $"{stack.Count}";
            UiStyle.SetPicture(picture, stack.IsEmpty ? null : stack.Item.Picture);
            EnableInClassList("z-tile--full", !stack.IsEmpty);
            EnableInClassList("z-tile--picked", isPicked);
            picture.style.opacity = count.style.opacity = isFaint ? 0.2f : 1f;
        }
    }
}

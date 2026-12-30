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

    /// <summary>One inventory slot as a line of a list: key, picture, name, number and kind.</summary>
    internal sealed class SlotRow : VisualElement
    {
        private const float Height = 33f;
        private const float KindWidth = 84f;

        private readonly ContentCatalog catalog;
        private readonly VisualElement picture;
        private readonly Label itemName;
        private readonly Label count;
        private readonly Label kind;

        /// <param name="number">The key that uses it, or empty when it has none.</param>
        /// <param name="catalog">Knows what is ammunition.</param>
        public SlotRow(string number, ContentCatalog catalog)
        {
            this.catalog = catalog;
            AddToClassList("z-row");
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = Height;
            style.flexShrink = 0f;
            style.paddingLeft = style.paddingRight = 6f;
            style.borderBottomWidth = 1f;
            style.borderBottomColor = new Color(1f, 1f, 1f, 0.05f);

            Label key = UiStyle.CreateFaint(number, 12);
            key.style.width = 16f;
            Add(key);
            Add(picture = UiStyle.CreatePicture(28f));
            Add(itemName = UiStyle.CreateText("", 15, TextAnchor.MiddleLeft));
            itemName.style.whiteSpace = WhiteSpace.NoWrap;
            itemName.style.marginLeft = 10f;
            itemName.style.flexGrow = 1f;
            Add(count = UiStyle.CreateHead("", 16, TextAnchor.MiddleRight));
            count.style.marginRight = 18f;
            Add(kind = UiStyle.CreateFaint("", 13));
            kind.style.width = KindWidth;
        }

        /// <param name="stack">What is in it.</param>
        /// <param name="isNew">Whether it was just found.</param>
        public void Set(in ItemStack<ItemConfig> stack, bool isNew = false)
        {
            isNew &= !stack.IsEmpty;
            style.backgroundColor = isNew ? UiStyle.Selected : new StyleColor(StyleKeyword.Null);
            count.text = stack.IsEmpty || stack.Item.MaxStack == 1 ? "" : $"x {stack.Count}";
            itemName.text = stack.IsEmpty ? "" : stack.Item.DisplayName;
            kind.text = stack.IsEmpty ? "" : isNew ? "NEW" : DescribeKind(stack.Item);
            kind.style.color = isNew ? UiStyle.Accent : UiStyle.Faint;
            UiStyle.SetPicture(picture, stack.IsEmpty ? null : stack.Item.Picture);
        }

        private string DescribeKind(ItemConfig item)
        {
            if (item.Weapon != null) return "Weapon";
            if (item.Wears != Gear.None) return "Armour";
            if (item.BagSlots > 0) return "Bag";
            if (item.Treats != Treatment.None || item.PainReliefSeconds > 0f) return "Medicine";
            if (item.HungerRestored > 0f || item.ThirstRestored > 0f) return "Food";
            if (item.FuelRestored > 0f) return "Fuel";
            for (byte id = 1; catalog.WeaponAt(id) != null; id++)
            {
                if (catalog.WeaponAt(id).Ammo == item) return "Ammunition";
            }

            return "Material";
        }
    }
}

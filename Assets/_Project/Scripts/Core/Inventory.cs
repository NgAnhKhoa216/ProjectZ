using System;
using System.Collections.Generic;

namespace ProjectZ.Core
{
    /// <summary>One inventory slot. An empty slot has a count of 0.</summary>
    public readonly struct ItemStack<T> where T : class
    {
        public ItemStack(T item, int count)
        {
            Item = item;
            Count = count;
        }

        public T Item { get; }
        public int Count { get; }
        public bool IsEmpty => Count == 0;
    }

    /// <summary>Slots holding stacks of items. A better bag adds slots, and they never get fewer.</summary>
    public sealed class Inventory<T> where T : class
    {
        private ItemStack<T>[] slots;
        private readonly Func<T, int> maxStack;

        public Inventory(int slotCount, Func<T, int> maxStack)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            slots = new ItemStack<T>[slotCount];
            this.maxStack = maxStack ?? throw new ArgumentNullException(nameof(maxStack));
        }

        public IReadOnlyList<ItemStack<T>> Slots => slots;

        /// <summary>Grows to this many slots. Does nothing when there are as many already.</summary>
        public void Grow(int slotCount)
        {
            if (slotCount > slots.Length) Array.Resize(ref slots, slotCount);
        }

        /// <summary>Adds what fits, filling existing stacks first. Returns how many did not fit.</summary>
        public int Add(T item, int count)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            int left = Math.Max(0, count);
            left = Fill(item, left, onlyEmptySlots: false);
            return Fill(item, left, onlyEmptySlots: true);
        }

        public int Count(T item)
        {
            int total = 0;
            foreach (ItemStack<T> slot in slots)
            {
                if (!slot.IsEmpty && slot.Item == item) total += slot.Count;
            }

            return total;
        }

        /// <summary>Removes up to the wanted number, last slots first. Returns how many were removed.</summary>
        public int Take(T item, int wanted)
        {
            int left = Math.Max(0, wanted);
            int taken = 0;
            for (int i = slots.Length - 1; i >= 0 && left > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].Item != item) continue;
                int moved = Math.Min(left, slots[i].Count);
                RemoveAt(i, moved);
                left -= moved;
                taken += moved;
            }

            return taken;
        }

        /// <summary>Copies one slot from the host. A count of 0 empties it.</summary>
        public void MirrorSlot(int index, T item, int count) =>
            slots[index] = count > 0 && item != null ? new ItemStack<T>(item, count) : default;

        /// <summary>Whether there is nothing in any slot.</summary>
        public bool IsEmpty => Array.TrueForAll(slots, slot => slot.IsEmpty);

        /// <summary>Moves a stack to another slot. The same things go together, and different ones change places.</summary>
        /// <param name="from">A slot of this one.</param>
        /// <param name="other">Can be this one as well.</param>
        /// <param name="to">A slot of the other one.</param>
        public void Move(int from, Inventory<T> other, int to)
        {
            // From the network it can be any number.
            if (from < 0 || to < 0 || from >= slots.Length || to >= other.slots.Length || (other == this && from == to) || slots[from].IsEmpty) return;
            ItemStack<T> target = other.slots[to];
            if (!target.IsEmpty && target.Item == slots[from].Item)
            {
                int moved = Math.Min(slots[from].Count, maxStack(target.Item) - target.Count);
                if (moved <= 0) return;
                other.slots[to] = new ItemStack<T>(target.Item, target.Count + moved);
                RemoveAt(from, moved);
                return;
            }

            (slots[from], other.slots[to]) = (target, slots[from]);
        }

        /// <summary>Removes from one slot. The slot must hold at least that many.</summary>
        public void RemoveAt(int index, int count)
        {
            ItemStack<T> slot = slots[index];
            if (count < 0 || count > slot.Count) throw new ArgumentOutOfRangeException(nameof(count));
            slots[index] = count == slot.Count ? default : new ItemStack<T>(slot.Item, slot.Count - count);
        }

        /// <summary>
        /// Trades the cost for the result. Changes nothing and returns false when an ingredient is
        /// missing or the result does not fit in the space the ingredients free up.
        /// </summary>
        public bool TryExchange(IReadOnlyList<ItemStack<T>> cost, T result, int resultCount)
        {
            var before = (ItemStack<T>[])slots.Clone();
            if (TrySpend(cost) && Add(result, resultCount) == 0) return true;

            before.CopyTo(slots, 0);
            return false;
        }

        /// <summary>Removes the whole cost. Changes nothing and returns false when a part is missing.</summary>
        public bool TrySpend(IReadOnlyList<ItemStack<T>> cost)
        {
            var before = (ItemStack<T>[])slots.Clone();
            bool paid = true;
            foreach (ItemStack<T> part in cost) paid &= Take(part.Item, part.Count) == part.Count;
            if (!paid) before.CopyTo(slots, 0);
            return paid;
        }

        private int Fill(T item, int left, bool onlyEmptySlots)
        {
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                bool usable = onlyEmptySlots ? slots[i].IsEmpty : !slots[i].IsEmpty && slots[i].Item == item;
                if (!usable) continue;
                int moved = Math.Min(left, maxStack(item) - slots[i].Count);
                if (moved <= 0) continue;
                slots[i] = new ItemStack<T>(item, slots[i].Count + moved);
                left -= moved;
            }

            return left;
        }
    }
}

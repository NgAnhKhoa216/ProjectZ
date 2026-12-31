using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class InventoryTests
    {
        private const string Ammo = "ammo";
        private const string Food = "food";
        private const int MaxStack = 10;

        private static Inventory<string> Create(int slots) => new Inventory<string>(slots, _ => MaxStack);

        [Test]
        public void Add_OverOneStack_SpillsIntoNextSlot()
        {
            Inventory<string> bag = Create(2);

            Assert.That(bag.Add(Ammo, MaxStack + 3), Is.Zero);
            Assert.That(bag.Slots[0].Count, Is.EqualTo(MaxStack));
            Assert.That(bag.Slots[1].Count, Is.EqualTo(3));
        }

        [Test]
        public void Move_BetweenTwoFullOnes_ChangesPlacesAndLosesNothing()
        {
            Inventory<string> bag = Create(1), box = Create(1);
            bag.Add(Ammo, 7);
            box.Add(Food, 2);

            box.Move(0, bag, 0);
            Assert.That((bag.Slots[0].Item, bag.Slots[0].Count, box.Slots[0].Item, box.Slots[0].Count), Is.EqualTo((Food, 2, Ammo, 7)));

            box.MirrorSlot(0, Food, MaxStack - 1);
            box.Move(0, bag, 0);
            Assert.That((bag.Slots[0].Count, box.Slots[0].Count), Is.EqualTo((MaxStack, 1)), "the same things go together as far as they fit");
            foreach (int bad in new[] { -1, 1, 99 }) box.Move(0, bag, bad);
            Assert.That(box.Slots[0].Count, Is.EqualTo(1));
        }

        [Test]
        public void Add_StackExistsAfterEmptySlot_FillsTheStackFirst()
        {
            Inventory<string> bag = Create(2);
            bag.Add(Food, 1);
            bag.Add(Ammo, 1);
            bag.RemoveAt(0, 1);

            bag.Add(Ammo, 1);

            Assert.That(bag.Slots[0].IsEmpty, Is.True);
            Assert.That(bag.Slots[1].Count, Is.EqualTo(2));
        }

        [Test]
        public void Add_Full_ReturnsWhatDidNotFitAndKeepsOtherItems()
        {
            Inventory<string> bag = Create(2);
            bag.Add(Food, 1);

            Assert.That(bag.Add(Ammo, MaxStack + 4), Is.EqualTo(4));
            Assert.That(bag.Count(Ammo), Is.EqualTo(MaxStack));
            Assert.That(bag.Count(Food), Is.EqualTo(1));
        }

        [Test]
        public void Grow_AddsEmptySlotsAndKeepsTheItems()
        {
            Inventory<string> bag = Create(1);
            bag.Add(Food, 1);

            bag.Grow(3);
            bag.Grow(2);

            Assert.That(bag.Slots.Count, Is.EqualTo(3));
            Assert.That(bag.Count(Food), Is.EqualTo(1));
            Assert.That(bag.Add(Ammo, MaxStack * 2), Is.Zero);
        }

        [Test]
        public void Take_AcrossStacks_ReturnsOnlyWhatExists()
        {
            Inventory<string> bag = Create(3);
            bag.Add(Food, 1);
            bag.Add(Ammo, MaxStack + 2);

            Assert.That(bag.Take(Ammo, 5), Is.EqualTo(5));
            Assert.That(bag.Count(Ammo), Is.EqualTo(MaxStack - 3));
            Assert.That(bag.Take(Ammo, 100), Is.EqualTo(MaxStack - 3));
            Assert.That(bag.Take(Ammo, 1), Is.Zero);
            Assert.That(bag.Count(Food), Is.EqualTo(1));
        }

        [TestCase(-5)]
        [TestCase(0)]
        public void AddAndTake_NotPositive_ChangeNothing(int count)
        {
            Inventory<string> bag = Create(1);
            bag.Add(Ammo, 2);

            Assert.That(bag.Add(Ammo, count), Is.Zero);
            Assert.That(bag.Take(Ammo, count), Is.Zero);
            Assert.That(bag.Count(Ammo), Is.EqualTo(2));
        }

        private static ItemStack<string>[] Cost(string item, int count) => new[] { new ItemStack<string>(item, count) };

        [Test]
        public void TryExchange_Affordable_PaysAndUsesFreedSlot()
        {
            Inventory<string> bag = Create(1);
            bag.Add(Food, 2);

            Assert.That(bag.TryExchange(Cost(Food, 2), Ammo, 3), Is.True);
            Assert.That(bag.Count(Food), Is.Zero);
            Assert.That(bag.Count(Ammo), Is.EqualTo(3));
        }

        [Test]
        public void TryExchange_SecondIngredientMissing_ChangesNothing()
        {
            Inventory<string> bag = Create(2);
            bag.Add(Food, 2);
            var cost = new[] { new ItemStack<string>(Food, 1), new ItemStack<string>(Ammo, 1) };

            Assert.That(bag.TryExchange(cost, "bat", 1), Is.False);
            Assert.That(bag.Count(Food), Is.EqualTo(2));
        }

        [Test]
        public void TryExchange_ResultDoesNotFit_ChangesNothing()
        {
            Inventory<string> bag = Create(1);
            bag.Add(Food, 2);

            Assert.That(bag.TryExchange(Cost(Food, 1), Ammo, 1), Is.False);
            Assert.That(bag.Count(Food), Is.EqualTo(2));
            Assert.That(bag.Count(Ammo), Is.Zero);
        }

        [TestCase(2, true, 0)]
        [TestCase(3, false, 2)]
        public void TrySpend_TakesAllOrNothing(int cost, bool expected, int left)
        {
            Inventory<string> bag = Create(1);
            bag.Add(Food, 2);

            Assert.That(bag.TrySpend(Cost(Food, cost)), Is.EqualTo(expected));
            Assert.That(bag.Count(Food), Is.EqualTo(left));
        }

        [Test]
        public void RemoveAt_MoreThanHeld_Throws()
        {
            Inventory<string> bag = Create(1);
            bag.Add(Ammo, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => bag.RemoveAt(0, 2));
        }

        [Test]
        public void Move_ToAnEmptySlot_AnotherItemOrTheSameOne()
        {
            Inventory<string> bag = Create(3);
            bag.Add(Ammo, MaxStack - 2);
            bag.Add(Food, 4);

            bag.Move(0, bag, 2);
            Assert.That(bag.Slots[0].IsEmpty, Is.True);
            Assert.That(bag.Slots[2].Count, Is.EqualTo(MaxStack - 2));

            bag.Move(2, bag, 1);
            Assert.That(bag.Slots[1].Item, Is.EqualTo(Ammo));
            Assert.That(bag.Slots[2].Item, Is.EqualTo(Food));

            bag.MirrorSlot(0, Ammo, 5);
            bag.Move(0, bag, 1);
            Assert.That(bag.Slots[1].Count, Is.EqualTo(MaxStack));
            Assert.That(bag.Slots[0].Count, Is.EqualTo(3));
            Assert.That(bag.IsEmpty, Is.False);
        }

        [TestCase(-1, 0)]
        [TestCase(0, 7)]
        [TestCase(1, 0)]
        [TestCase(0, 0)]
        public void Move_ThatMakesNoSense_ChangesNothing(int from, int to)
        {
            Inventory<string> bag = Create(2);
            bag.Add(Ammo, 5);

            bag.Move(from, bag, to);

            Assert.That(bag.Slots[0].Count, Is.EqualTo(5));
            Assert.That(bag.Slots[1].IsEmpty, Is.True);
        }
    }
}

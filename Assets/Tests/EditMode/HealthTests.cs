using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class HealthTests
    {
        [Test]
        public void TakeDamage_BelowMax_ReducesCurrent()
        {
            var health = new Health(100f);

            Assert.That(health.TakeDamage(30f), Is.True);
            Assert.That(health.Current, Is.EqualTo(70f));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void TakeDamage_Overkill_ClampsToZeroAndDiesOnce()
        {
            var health = new Health(10f);
            int deaths = 0;
            health.Died += () => deaths++;

            health.TakeDamage(999f);

            Assert.That(health.TakeDamage(1f), Is.False);
            Assert.That(health.Current, Is.Zero);
            Assert.That(deaths, Is.EqualTo(1));
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        public void TakeDamage_NotPositive_IsRejected(float amount)
        {
            var health = new Health(10f);

            Assert.That(health.TakeDamage(amount), Is.False);
            Assert.That(health.Current, Is.EqualTo(10f));
        }

        [Test]
        public void Heal_AboveMax_ClampsAndReportsNoChangeWhenFull()
        {
            var health = new Health(100f);
            health.TakeDamage(10f);

            Assert.That(health.Heal(50f), Is.True);
            Assert.That(health.Current, Is.EqualTo(100f));
            Assert.That(health.Heal(50f), Is.False);
        }

        [Test]
        public void SetMax_Hurt_RaisesBothByTheSameAmount()
        {
            var health = new Health(100f);
            health.TakeDamage(40f);

            health.SetMax(health.Max + 10f);

            Assert.That(health.Max, Is.EqualTo(110f));
            Assert.That(health.Current, Is.EqualTo(70f));
        }

        [Test]
        public void Heal_Dead_DoesNotRevive()
        {
            var health = new Health(10f);
            health.TakeDamage(10f);

            Assert.That(health.Heal(5f), Is.False);
            Assert.That(health.IsDead, Is.True);
        }

        [Test]
        public void Constructor_NonPositiveMax_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0f));
        }
    }
}

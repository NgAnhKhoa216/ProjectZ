using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ZombieLimbsTests
    {
        private const float Max = 100f;

        [Test]
        public void Pick_EveryRoll_GivesEveryZone()
        {
            const float headChance = 0.2f;
            var counts = new int[4];
            for (int i = 0; i < 1000; i++) counts[(int)ZombieLimbs.Pick(i / 1000f, headChance)]++;
            Assert.That(counts[(int)HitZone.Head], Is.EqualTo(200).Within(2));
            Assert.That(counts, Has.All.GreaterThan(100));
            Assert.That(ZombieLimbs.Pick(0f, 0f), Is.Not.EqualTo(HitZone.Head));
        }

        [Test]
        public void Hit_Head_IsOnlyGoneWhenItKills()
        {
            var limbs = new ZombieLimbs();
            float damage = limbs.Hit(HitZone.Head, 20f, Max, Max, 0f);
            Assert.That(damage, Is.GreaterThan(40f));
            Assert.That(limbs.Lost, Is.EqualTo(LostParts.None));
            limbs.Hit(HitZone.Head, 20f, 30f, Max, 0f);
            Assert.That(limbs.Lost, Is.EqualTo(LostParts.Head));
        }

        [Test]
        public void Hit_Arms_ComeOffOneAfterTheOther()
        {
            var limbs = new ZombieLimbs();
            limbs.Hit(HitZone.Arm, 10f, Max, Max, 0f);
            Assert.That(limbs.Lost, Is.EqualTo(LostParts.None));
            for (int i = 0; i < 30; i++) limbs.Hit(HitZone.Arm, 10f, Max, Max, 0f);
            Assert.That(limbs.Lost, Is.EqualTo(LostParts.LeftArm | LostParts.RightArm));
            Assert.That(limbs.Strength, Is.LessThan(1f));
            Assert.That(limbs.IsCrawling, Is.False);
        }

        [Test]
        public void Hit_Legs_LosesOnlyOneAndCrawls()
        {
            var limbs = new ZombieLimbs();
            for (int i = 0; i < 30; i++) limbs.Hit(HitZone.Leg, 34f, Max, Max, 0.9f);
            Assert.That(limbs.Lost, Is.EqualTo(LostParts.RightLeg));
            Assert.That(limbs.IsCrawling, Is.True);
        }
    }
}

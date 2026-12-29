using ProjectZ.TownPlan;
using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.Editor;

namespace ProjectZ.Tests
{
    public sealed class ReachTests
    {
        private const float AttackRange = 1.4f;

        [Test]
        public void Distance_OnTheSameLevel_IsTheDistanceOnTheGround()
        {
            Assert.That(Reach.Distance(3f, 0.1f), Is.EqualTo(3f));
        }

        [Test]
        public void Distance_StandingOnACar_IsNotSafe()
        {
            // Half a car and half a zombie, which is as close as it gets.
            Assert.That(Reach.Distance(1.45f, 1.5f), Is.LessThan(AttackRange));
        }

        [Test]
        public void Distance_StandingOnARoof_IsOutOfReachEvenFromTheWall()
        {
            Assert.That(Reach.Distance(0.5f, TownLayout.RoofTop), Is.GreaterThan(AttackRange * 2f));
            Assert.That(Reach.Distance(0.5f, -TownLayout.RoofTop), Is.GreaterThan(AttackRange * 2f));
        }
    }
}

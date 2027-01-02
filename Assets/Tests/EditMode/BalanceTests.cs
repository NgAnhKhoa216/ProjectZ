using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class BalanceTests
    {
        private static readonly BalanceTuning Tuning = new BalanceTuning();

        [Test]
        public void Hit_WithABadRoll_FallsAndGetsUpGroggy()
        {
            var balance = new Balance(Tuning);
            Assert.That(balance.Hit(0f, 1f, false, false, 1f), Is.True);
            Assert.That((balance.Footing, balance.SpeedFactor), Is.EqualTo((Footing.Fallen, 0f)));
            balance.Tick(balance.DownSeconds + 0.01f);
            Assert.That(balance.Footing, Is.EqualTo(Footing.Groggy));
            // Nobody falls again at once.
            Assert.That(balance.Hit(0f, 1f, true, true, 1f), Is.False);
            balance.Tick(Tuning.groggySeconds + 0.01f);
            Assert.That((balance.Footing, balance.SpeedFactor), Is.EqualTo((Footing.Steady, 1f)));
        }

        [Test]
        public void Hit_FromBehindOrTired_FallsMoreOften()
        {
            float roll = Tuning.fallChance + 0.01f;
            Assert.That(new Balance(Tuning).Hit(roll, 1f, false, false, 1f), Is.False);
            Assert.That(new Balance(Tuning).Hit(roll, 1f, true, false, 1f), Is.True);
            Assert.That(new Balance(Tuning).Hit(roll, 1f, false, true, 1f), Is.True);
        }

        [Test]
        public void Hit_WhileGettingUp_CanThrowBackDown()
        {
            var balance = new Balance(Tuning);
            balance.Hit(0f, 1f, false, false, 1f);
            balance.Tick(Tuning.fallSeconds + Tuning.lieSeconds + Tuning.riseSeconds * 0.8f);
            float left = balance.Left;
            balance.Hit(0f, 1f, false, false, 1f);
            Assert.That(balance.Left, Is.GreaterThan(left));
            Assert.That(balance.Footing, Is.EqualTo(Footing.Fallen));
        }

        [Test]
        public void Hit_OtherRoll_Staggers()
        {
            var balance = new Balance(Tuning);
            balance.Hit(1f, 0f, false, false, 1f);
            Assert.That(balance.Footing, Is.EqualTo(Footing.Staggered));
            balance.Tick(Tuning.staggerSeconds + 0.01f);
            Assert.That(balance.Footing, Is.EqualTo(Footing.Steady));
        }
    }
}

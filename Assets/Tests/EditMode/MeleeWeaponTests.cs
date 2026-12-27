using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class MeleeWeaponTests
    {
        private const float SwingTime = 0.5f;
        private const int MaxHits = 2;

        [Test]
        public void TrySwing_DuringCooldown_IsRejected()
        {
            var bat = new MeleeWeapon(SwingTime, MaxHits);

            Assert.That(bat.TrySwing(), Is.True);
            Assert.That(bat.TrySwing(), Is.False);
            bat.Tick(SwingTime);
            Assert.That(bat.TrySwing(), Is.True);
            Assert.That(bat.HitsLeft, Is.EqualTo(MaxHits), "a miss must not wear the weapon");
        }

        [Test]
        public void RegisterHit_LastHit_BreaksUntilRepaired()
        {
            var bat = new MeleeWeapon(SwingTime, MaxHits);
            Assert.That(bat.Repair(), Is.False);

            for (int i = 0; i < MaxHits; i++) bat.RegisterHit();
            Assert.That(bat.IsBroken, Is.True);
            Assert.That(bat.TrySwing(), Is.False);

            Assert.That(bat.Repair(), Is.True);
            Assert.That(bat.TrySwing(), Is.True);
        }

        [Test]
        public void RegisterHit_Unbreakable_NeverBreaks()
        {
            var knife = new MeleeWeapon(SwingTime, 0);

            knife.RegisterHit();

            Assert.That(knife.IsBroken, Is.False);
            Assert.That(knife.TrySwing(), Is.True);
        }
    }
}

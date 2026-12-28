using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class StaminaTests
    {
        private const float Max = 100f;
        private const float Drain = 50f;
        private const float Regen = 20f;
        private const float Threshold = 40f;
        private const float SecondsToEmpty = Max / Drain;

        [Test]
        public void TrySpend_WithoutEnough_ChangesNothing()
        {
            Stamina stamina = Create();
            Assert.That(stamina.TrySpend(Max * 0.6f), Is.True);
            Assert.That(stamina.TrySpend(Max * 0.6f), Is.False);
            Assert.That(stamina.Current, Is.EqualTo(Max * 0.4f).Within(0.001f));
        }

        private static Stamina Create() => new Stamina(Max, Drain, Regen, Threshold);

        [Test]
        public void Tick_Sprinting_Drains()
        {
            Stamina stamina = Create();

            Assert.That(stamina.Tick(1f, true), Is.True);
            Assert.That(stamina.Current, Is.EqualTo(Max - Drain));
        }

        [Test]
        public void Tick_RunDry_BlocksSprintUntilThreshold()
        {
            Stamina stamina = Create();
            stamina.Tick(SecondsToEmpty, true);
            Assert.That(stamina.IsExhausted, Is.True);

            // One second gives 20, below the threshold of 40. The next reaches it.
            Assert.That(stamina.Tick(1f, true), Is.False);
            Assert.That(stamina.IsExhausted, Is.True);
            Assert.That(stamina.Tick(1f, true), Is.False);
            Assert.That(stamina.Tick(0.1f, true), Is.True);
        }

        [Test]
        public void Tick_Resting_StopsAtMax()
        {
            Stamina stamina = Create();
            stamina.Tick(1f, true);

            stamina.Tick(1000f, false);

            Assert.That(stamina.Current, Is.EqualTo(Max));
        }
    }
}

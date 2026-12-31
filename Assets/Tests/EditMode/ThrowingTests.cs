using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ThrowingTests
    {
        private const float Hand = 1.55f, Ground = 0f;

        [Test]
        public void Height_StartsInTheHandAndEndsOnTheGround()
        {
            float seconds = Throwing.Seconds(9f);
            Assert.That(Throwing.Height(0f, Hand, Ground, seconds), Is.EqualTo(Hand).Within(0.001f));
            Assert.That(Throwing.Height(1f, Hand, Ground, seconds), Is.EqualTo(Ground).Within(0.001f));
        }

        [TestCase(1f)]
        [TestCase(Throwing.Range)]
        public void Height_InARoom_StaysBelowTheCeiling(float distance)
        {
            const float ceiling = 2.9f;
            float seconds = Throwing.Seconds(distance);
            for (int i = 0; i <= 50; i++) Assert.That(Throwing.Height(i / 50f, Hand, Ground, seconds), Is.LessThan(ceiling));
        }

        [Test]
        public void Shorten_TooFar_EndsAtTheRange()
        {
            Assert.That(5f * Throwing.Shorten(5f), Is.EqualTo(5f));
            Assert.That(80f * Throwing.Shorten(80f), Is.EqualTo(Throwing.Range).Within(0.001f));
            Assert.That(Throwing.Shorten(0f), Is.EqualTo(1f));
        }

        [Test]
        public void Falloff_IsFullNearbyAndNothingOutside()
        {
            Assert.That(Throwing.Falloff(0f, 6f), Is.EqualTo(1f));
            Assert.That(Throwing.Falloff(1.5f, 6f), Is.EqualTo(1f));
            Assert.That(Throwing.Falloff(3f, 6f), Is.LessThan(1f).And.GreaterThan(Throwing.Falloff(5f, 6f)));
            Assert.That(Throwing.Falloff(6f, 6f), Is.EqualTo(0.15f).Within(0.001f));
            Assert.That(Throwing.Falloff(6.01f, 6f), Is.Zero);
        }
    }
}

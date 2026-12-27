using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class NeedTests
    {
        private const float Max = 100f;
        private const float SecondsToEmpty = 50f;

        [Test]
        public void Tick_HalfTheTime_HalvesAndThenEmptiesWithoutGoingNegative()
        {
            var need = new Need(Max, SecondsToEmpty);

            need.Tick(SecondsToEmpty / 2f);
            Assert.That(need.Current, Is.EqualTo(Max / 2f));
            Assert.That(need.IsEmpty, Is.False);

            need.Tick(SecondsToEmpty);
            Assert.That(need.Current, Is.Zero);
            Assert.That(need.IsEmpty, Is.True);
        }

        [Test]
        public void Restore_ClampsToMaxAndReportsNoChangeWhenFull()
        {
            var need = new Need(Max, SecondsToEmpty);
            Assert.That(need.Restore(10f), Is.False);

            need.Tick(1f);
            Assert.That(need.Restore(0f), Is.False);
            Assert.That(need.Restore(Max), Is.True);
            Assert.That(need.Current, Is.EqualTo(Max));
        }
    }
}

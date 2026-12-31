using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class AmbushTests
    {
        private const float Far = Ambush.NearMetres + 5f, Near = Ambush.NearMetres - 1f;

        [Test]
        public void Tick_WatchedFromAfar_WaitsOnlyForAWhile()
        {
            var ambush = new Ambush();
            Assert.That(ambush.Tick(Ambush.Patience * 0.6f, true, Far), Is.True);
            Assert.That(ambush.Tick(Ambush.Patience * 0.6f, true, Far), Is.False);
            Assert.That(ambush.IsOver, Is.True);
        }

        [Test]
        public void Tick_SomebodyWalksUpToIt_AttacksAtOnce()
        {
            var ambush = new Ambush();
            Assert.That(ambush.Tick(0.02f, true, Far), Is.True);
            Assert.That(ambush.Tick(0.02f, true, Near), Is.False);
            Assert.That(ambush.Tick(0.02f, true, Far), Is.False, "it does not hide again");
            ambush.Reset();
            Assert.That(ambush.Tick(0.02f, true, Far), Is.True);
        }

        [Test]
        public void Tick_NobodyLooks_CreepsOn() => Assert.That(new Ambush().Tick(100f, false, Near), Is.False);
    }
}

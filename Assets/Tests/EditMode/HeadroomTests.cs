using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class HeadroomTests
    {
        private const float Open = float.PositiveInfinity, Roof = 1.8f;

        [Test]
        public void Limit_BelowOpenSky_ChangesNothing() => Assert.That(Headroom.Limit(5f, 0.3f, Open, Open), Is.EqualTo((0.3f, true)));

        [Test]
        public void Limit_JumpingBelowARoof_StopsInTime()
        {
            Assert.That(Headroom.Limit(0f, 0.1f, Roof, Roof), Is.EqualTo((0.1f, true)));
            (float rise, bool isFree) = Headroom.Limit(Roof - 0.05f, 0.1f, Roof, Roof);
            Assert.That(rise, Is.EqualTo(0.05f).Within(0.001f));
            Assert.That(isFree, Is.True);
        }

        [Test]
        public void Limit_FromOutside_DoesNotGoThroughTheRoof() => Assert.That(Headroom.Limit(2.9f, -0.1f, Open, Roof), Is.EqualTo((-0.1f, false)));

        [Test]
        public void Limit_AlreadyAbove_OnlyComesDown()
        {
            Assert.That(Headroom.Limit(3f, 0.1f, Roof, Roof), Is.EqualTo((0f, true)));
            Assert.That(Headroom.Limit(3f, -0.1f, Roof, Open), Is.EqualTo((-0.1f, true)));
        }
    }
}

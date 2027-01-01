using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ViewConeTests
    {
        [Test]
        public void At_Ahead_SeesEverything()
        {
            Assert.That(ViewCone.At(0f), Is.EqualTo(1f));
            Assert.That(ViewCone.At(ViewCone.ClearAngle), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void At_Behind_SeesNothing()
        {
            Assert.That(ViewCone.At(180f), Is.EqualTo(0f));
            Assert.That(ViewCone.At(ViewCone.DarkAngle), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void At_FartherAside_NeverSeesMore()
        {
            for (int degrees = 1; degrees <= 180; degrees++) Assert.That(ViewCone.At(degrees), Is.LessThanOrEqualTo(ViewCone.At(degrees - 1)));
        }
    }
}

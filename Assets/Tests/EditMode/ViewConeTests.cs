using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ViewConeTests
    {
        private const float Far = 20f;

        [Test]
        public void At_Ahead_SeesEverything()
        {
            Assert.That(ViewCone.At(0f, Far), Is.EqualTo(1f));
            Assert.That(ViewCone.At(ViewCone.ClearAngle, Far), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void At_Behind_SeesOnlyWhatIsNear()
        {
            Assert.That(ViewCone.At(180f, Far), Is.EqualTo(0f));
            Assert.That(ViewCone.At(ViewCone.DarkAngle, Far), Is.EqualTo(0f).Within(0.001f));
            Assert.That(ViewCone.At(180f, ViewCone.ClearReach), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void At_FartherAside_NeverSeesMore()
        {
            for (int degrees = 1; degrees <= 180; degrees++)
            {
                Assert.That(ViewCone.At(degrees, Far), Is.LessThanOrEqualTo(ViewCone.At(degrees - 1, Far)));
            }
        }
    }
}

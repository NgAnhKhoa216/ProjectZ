using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ViewConeTests
    {
        [Test]
        public void At_AheadEverythingAndBehindNothing()
        {
            Assert.That(ViewCone.At(0f, ViewCone.ByDay), Is.EqualTo(1f));
            Assert.That(ViewCone.At(ViewCone.ByDay, ViewCone.ByDay), Is.EqualTo(1f).Within(0.001f));
            Assert.That(ViewCone.At(ViewCone.ByDay + ViewCone.Edge, ViewCone.ByDay), Is.EqualTo(0f).Within(0.001f));
            Assert.That(ViewCone.At(180f, ViewCone.ByDay), Is.EqualTo(0f));
        }

        [Test]
        public void AngleAt_Night_IsNarrowerAndNarrowestWithATorch()
        {
            Assert.That(ViewCone.AngleAt(1f, true), Is.EqualTo(ViewCone.ByDay));
            Assert.That(ViewCone.AngleAt(0f, false), Is.LessThan(ViewCone.ByDay));
            Assert.That(ViewCone.AngleAt(0f, true), Is.LessThan(ViewCone.AngleAt(0f, false)));
        }
    }
}

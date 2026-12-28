using System.Linq;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class FrameStatsTests
    {
        [Test]
        public void Percentile_OfOneToHundred_IsTheShare()
        {
            float[] values = Enumerable.Range(1, 100).Reverse().Select(value => (float)value).ToArray();

            Assert.That(FrameStats.Percentile(values, 0.99f), Is.EqualTo(99f));
            Assert.That(FrameStats.Percentile(values, 1f), Is.EqualTo(100f));
            Assert.That(FrameStats.Percentile(values, 0f), Is.EqualTo(1f));
            Assert.That(FrameStats.Average(values), Is.EqualTo(50.5f));
        }

        [Test]
        public void EmptyList_GivesZero()
        {
            Assert.That(FrameStats.Percentile(new float[0], 0.5f), Is.EqualTo(0f));
            Assert.That(FrameStats.Average(new float[0]), Is.EqualTo(0f));
        }
    }
}

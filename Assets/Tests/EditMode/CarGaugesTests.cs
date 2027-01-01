using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class CarGaugesTests
    {
        private const int Gears = 4;

        [Test]
        public void Revs_RiseInEveryGearAndStayOnTheScale()
        {
            Assert.That(CarGauges.Revs(0.5f, Gears, false), Is.Zero);
            string gear = "";
            float before = 0f;
            for (float share = 0.03f; share <= 1f; share += 0.01f)
            {
                string now = CarGauges.Gear(share, Gears);
                float revs = CarGauges.Revs(share, Gears, true);
                Assert.That(revs, Is.InRange(0.1f, 0.85f));
                if (now == gear) Assert.That(revs, Is.GreaterThan(before), $"at {share}");
                gear = now;
                before = revs;
            }

            Assert.That(gear, Is.EqualTo("4"));
        }

        [TestCase(0f, "N")]
        [TestCase(-0.3f, "R")]
        [TestCase(0.1f, "1")]
        [TestCase(1f, "4")]
        public void Gear_IsWhatTheCarDoes(float share, string expected) => Assert.That(CarGauges.Gear(share, Gears), Is.EqualTo(expected));
    }
}

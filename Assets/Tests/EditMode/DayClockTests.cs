using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class DayClockTests
    {
        private const float SecondsPerHour = 10f;
        private const float Sunrise = 6f;
        private const float Sunset = 20f;
        private const float Twilight = 2f;

        private static DayClock CreateAt(float hour) =>
            new DayClock(24f * SecondsPerHour, hour, Sunrise, Sunset, Twilight);

        [Test]
        public void Tick_PastMidnight_StartsTheNextDay()
        {
            DayClock clock = CreateAt(23f);

            clock.Tick(2f * SecondsPerHour);

            Assert.That(clock.Day, Is.EqualTo(2));
            Assert.That(clock.Hour, Is.EqualTo(1f).Within(0.001f));
        }

        [TestCase(0f, 0f)]
        [TestCase(5f, 0f)]
        [TestCase(6.5f, 0.75f)]
        [TestCase(7f, 1f)]
        [TestCase(13f, 1f)]
        [TestCase(19.5f, 0.75f)]
        [TestCase(21f, 0f)]
        public void Daylight_ByHour_FadesAtDawnAndDusk(float hour, float expected)
        {
            Assert.That(CreateAt(hour).Daylight, Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase(5.9f, true)]
        [TestCase(6.1f, false)]
        [TestCase(19.9f, false)]
        [TestCase(20.1f, true)]
        public void IsNight_ChangesAtSunriseAndSunset(float hour, bool expected)
        {
            Assert.That(CreateAt(hour).IsNight, Is.EqualTo(expected));
        }
    }
}

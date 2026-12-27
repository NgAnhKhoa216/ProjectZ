using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ExperienceTests
    {
        private const int FirstCost = 100;
        private const float Growth = 1.5f;

        [Test]
        public void Add_ReachesCost_LevelsUpAndKeepsTheRest()
        {
            var experience = new Experience(FirstCost, Growth);

            experience.Add(FirstCost + 20);

            Assert.That(experience.Level, Is.EqualTo(2));
            Assert.That(experience.Points, Is.EqualTo(20));
            Assert.That(experience.PointsToNextLevel, Is.EqualTo(150));
        }

        [Test]
        public void Add_EnoughForTwoLevels_ReportsEach()
        {
            var experience = new Experience(FirstCost, Growth);
            int levelUps = 0;
            experience.LeveledUp += () => levelUps++;

            experience.Add(FirstCost + 150);

            Assert.That(levelUps, Is.EqualTo(2));
            Assert.That(experience.Points, Is.Zero);
        }

        [Test]
        public void Add_Negative_IsIgnored()
        {
            var experience = new Experience(FirstCost, Growth);

            experience.Add(-50);

            Assert.That(experience.Points, Is.Zero);
        }
    }
}

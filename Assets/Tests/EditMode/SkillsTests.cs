using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class SkillsTests
    {
        [Test]
        public void TryRaise_UsesOnePointOfEveryLevelAfterTheFirst()
        {
            var skills = new Skills();
            Assert.That(skills.TryRaise(Skill.Health, 1), Is.False, "the first level gives none");
            Assert.That(skills.FreePoints(3), Is.EqualTo(2));
            Assert.That(skills.TryRaise(Skill.Health, 3), Is.True);
            Assert.That(skills.TryRaise(Skill.Speed, 3), Is.True);
            Assert.That(skills.TryRaise(Skill.Speed, 3), Is.False);
            Assert.That((skills[Skill.Health], skills[Skill.Speed], skills.FreePoints(3)), Is.EqualTo((1, 1, 0)));
        }

        [Test]
        public void TryRaise_AtTheTopOrUnknown_KeepsThePoint()
        {
            const int level = 40;
            var skills = new Skills();
            for (int i = 0; i < Skills.MaxLevel; i++) Assert.That(skills.TryRaise(Skill.Endurance, level), Is.True);
            int free = skills.FreePoints(level);
            Assert.That(skills.TryRaise(Skill.Endurance, level), Is.False);
            Assert.That(skills.TryRaise((Skill)Skills.Count, level), Is.False);
            Assert.That(skills.FreePoints(level), Is.EqualTo(free));
            Assert.That(skills.Needs, Is.GreaterThan(0f), "somebody trained still has to eat");
        }

        [Test]
        public void Mirror_OldSavedGameOrTooMuch_StaysWithinTheLimits()
        {
            var skills = new Skills();
            skills.Mirror(new byte[] { 3, 200 });
            Assert.That((skills[Skill.Health], skills[Skill.Stamina], skills[Skill.Endurance]), Is.EqualTo((3, Skills.MaxLevel, 0)));
            skills.Mirror(null);
            Assert.That(skills.FreePoints(5), Is.EqualTo(4));
        }

        [Test]
        public void Roles_AllHaveTextsAndSomethingGoodAndBad()
        {
            for (int i = 1; i < RoleTraits.Count; i++)
            {
                RoleTraits traits = RoleTraits.Of((Role)i);
                Assert.That(new[] { traits.Name, traits.Special, traits.Pros, traits.Cons }, Has.All.Not.Empty);
            }

            Assert.That(RoleTraits.Of((Role)200), Is.SameAs(RoleTraits.Of(Role.None)));
        }
    }
}

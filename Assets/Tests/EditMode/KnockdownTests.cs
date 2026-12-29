using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class KnockdownTests
    {
        private readonly KnockdownTuning tuning = new KnockdownTuning();

        [Test]
        public void Health_WithRescue_DiesOnlyTheSecondTime()
        {
            var down = new Knockdown(tuning);
            var health = new Health(100f);
            int deaths = 0;
            health.Died += () => deaths++;
            health.Rescue = () =>
            {
                if (down.IsDown) return 0f;
                down.Begin();
                return tuning.health;
            };

            health.TakeDamage(500f);
            Assert.That(health.IsDead, Is.False);
            Assert.That(health.Current, Is.EqualTo(tuning.health));
            health.TakeDamage(500f);
            Assert.That(health.IsDead, Is.True);
            Assert.That(deaths, Is.EqualTo(1));
        }

        [Test]
        public void Tick_WithoutHelp_IsOverAfterTheTime()
        {
            var down = new Knockdown(tuning);
            down.Begin();
            Assert.That(down.Tick(tuning.seconds - 1f, true), Is.False);
            Assert.That(down.Tick(1.1f, true), Is.True);
        }

        [Test]
        public void Tick_AfterTheLastRound_LeavesAShortMoment()
        {
            var down = new Knockdown(tuning);
            down.Begin();
            Assert.That(down.Tick(tuning.secondsAfterLastRound / 2f, false), Is.False);
            Assert.That(down.Tick(tuning.secondsAfterLastRound, false), Is.True);
        }

        [Test]
        public void Begin_Again_LeavesLessTimeButNeverNone()
        {
            var down = new Knockdown(tuning);
            down.Begin();
            float first = down.SecondsLeft;
            down.StandUp();
            Assert.That(down.IsDown, Is.False);
            Assert.That(down.SafeLeft, Is.GreaterThan(0f));
            down.Begin();
            Assert.That(down.SecondsLeft, Is.LessThan(first));
            for (int i = 0; i < 20; i++) down.Begin();
            Assert.That(down.SecondsLeft, Is.EqualTo(tuning.minSeconds));
        }
    }
}

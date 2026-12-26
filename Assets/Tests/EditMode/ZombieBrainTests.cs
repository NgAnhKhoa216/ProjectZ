using System.Collections.Generic;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ZombieBrainTests
    {
        private const float DetectRange = 10f;
        private const float LoseTime = 2f;
        private const float AttackRange = 1f;
        private const float AttackReach = 1.5f;
        private const float Windup = 0.5f;
        private const float Recover = 1f;
        private const float Step = 0.1f;

        private static ZombieBrain Create() =>
            new ZombieBrain(new ZombieTuning(DetectRange, LoseTime, AttackRange, AttackReach, Windup, Recover));

        private static ZombieBrain CreateInWindup()
        {
            ZombieBrain brain = Create();
            brain.Alert();
            brain.Tick(Step, AttackRange, true);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Windup));
            return brain;
        }

        [TestCase(DetectRange, true, ZombieState.Chase)]
        [TestCase(DetectRange + 1f, true, ZombieState.Idle)]
        [TestCase(DetectRange, false, ZombieState.Idle)]
        public void Tick_WhenIdle_ChasesOnlyVisibleTargetInRange(float distance, bool visible, ZombieState expected)
        {
            ZombieBrain brain = Create();

            brain.Tick(Step, distance, visible);

            Assert.That(brain.State, Is.EqualTo(expected));
        }

        [Test]
        public void Tick_TargetUnseenForLoseTime_ReturnsToIdle()
        {
            ZombieBrain brain = Create();
            brain.Alert();

            brain.Tick(LoseTime * 0.5f, DetectRange, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));

            brain.Tick(LoseTime * 0.5f, DetectRange, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Idle));
        }

        [Test]
        public void Tick_WindupEndsInReach_HitsExactlyOnce()
        {
            ZombieBrain brain = CreateInWindup();

            Assert.That(brain.Tick(Windup * 0.5f, AttackRange, true), Is.False);
            Assert.That(brain.Tick(Windup * 0.5f, AttackReach, true), Is.True);
            Assert.That(brain.Tick(Step, AttackRange, true), Is.False);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Recover));
        }

        [TestCase(AttackReach + 0.1f, true)]
        [TestCase(AttackRange, false)]
        public void Tick_TargetDodgesDuringWindup_Misses(float distance, bool visible)
        {
            ZombieBrain brain = CreateInWindup();

            Assert.That(brain.Tick(Windup, distance, visible), Is.False);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Recover));
        }

        [Test]
        public void Tick_RecoverOver_ChasesAgain()
        {
            ZombieBrain brain = CreateInWindup();
            brain.Tick(Windup, AttackRange, true);

            brain.Tick(Recover, DetectRange, true);

            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));
        }

        [Test]
        public void Kill_DuringWindup_NeverHitsAndReportsOnce()
        {
            ZombieBrain brain = CreateInWindup();
            var entered = new List<ZombieState>();
            brain.StateChanged += (_, next) => entered.Add(next);

            brain.Kill();
            brain.Kill();
            brain.Alert();

            Assert.That(brain.Tick(Windup, 0f, true), Is.False);
            Assert.That(entered, Is.EqualTo(new[] { ZombieState.Dead }));
        }
    }
}

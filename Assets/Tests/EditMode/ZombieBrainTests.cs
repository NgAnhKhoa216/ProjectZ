using System.Collections.Generic;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ZombieBrainTests
    {
        private const float DetectRange = 10f;
        private const float LoseTime = 2f;
        private const float SearchTime = 3f;
        private const float AttackRange = 1f;
        private const float AttackReach = 1.5f;
        private const float Windup = 0.5f;
        private const float Recover = 1f;
        private const float Step = 0.1f;

        private static ZombieBrain Create() =>
            new ZombieBrain(new ZombieTuning(
                DetectRange, LoseTime, SearchTime, AttackRange, AttackReach, Windup, Recover));

        private static ZombieBrain CreateInWindup()
        {
            ZombieBrain brain = Create();
            brain.Alert();
            brain.Tick(Step, AttackRange, true, false, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Windup));
            return brain;
        }

        [TestCase(DetectRange, true, ZombieState.Chase)]
        [TestCase(DetectRange + 1f, true, ZombieState.Idle)]
        [TestCase(DetectRange, false, ZombieState.Idle)]
        public void Tick_WhenIdle_ChasesOnlyVisibleTargetInRange(float distance, bool visible, ZombieState expected)
        {
            ZombieBrain brain = Create();

            brain.Tick(Step, distance, visible, false, false);

            Assert.That(brain.State, Is.EqualTo(expected));
        }

        [Test]
        public void Stagger_DuringAnAttack_StopsItAndEndsInAChase()
        {
            ZombieBrain brain = CreateInWindup();
            brain.Stagger(Windup * 3f);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Staggered));
            Assert.That(brain.Tick(Windup * 2f, AttackRange, true, false, false), Is.EqualTo(ZombieHit.None));
            Assert.That(brain.State, Is.EqualTo(ZombieState.Staggered));
            brain.Tick(Windup * 2f, AttackRange, true, false, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));

            brain.Kill();
            brain.Stagger(1f);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Dead));
        }

        [Test]
        public void Climb_OnlyWhenAfterSomething_AndEndsInAChase()
        {
            ZombieBrain brain = Create();
            Assert.That(brain.Climb(Windup), Is.False, "idle");
            brain.Hear();
            Assert.That(brain.Climb(Windup), Is.True);
            brain.Stagger(Recover);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Climbing));
            brain.Tick(Windup * 2f, AttackRange, true, false, true);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));
            Assert.That(CreateInWindup().Climb(Windup), Is.False, "striking");
        }

        [Test]
        public void Tick_TargetUnseenForLoseTime_Searches()
        {
            ZombieBrain brain = Create();
            brain.Alert();

            brain.Tick(LoseTime * 0.5f, DetectRange, false, false, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));

            brain.Tick(LoseTime * 0.5f, DetectRange, false, false, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Search));
        }

        [Test]
        public void Tick_Searching_GivesUpOnlyAfterLookingAroundThere()
        {
            ZombieBrain brain = Create();
            Assert.That(brain.Hear(), Is.True);

            brain.Tick(SearchTime * 10f, DetectRange, false, false, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Search), "still walking to the noise");

            brain.Tick(SearchTime, DetectRange, false, true, false);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Idle));
        }

        [Test]
        public void Tick_SearchingAndSeesTarget_Chases()
        {
            ZombieBrain brain = Create();
            brain.Hear();

            brain.Tick(Step, DetectRange, true, false, false);

            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));
        }

        [Test]
        public void Hear_WhileSearching_StartsTheSearchOver()
        {
            ZombieBrain brain = Create();
            brain.Hear();
            brain.Tick(SearchTime * 0.9f, DetectRange, false, true, false);

            Assert.That(brain.Hear(), Is.True);
            brain.Tick(SearchTime * 0.9f, DetectRange, false, true, false);

            Assert.That(brain.State, Is.EqualTo(ZombieState.Search));
        }

        [Test]
        public void Hear_WhileChasing_IsIgnored()
        {
            ZombieBrain brain = Create();
            brain.Alert();

            Assert.That(brain.Hear(), Is.False);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));
        }

        [Test]
        public void Tick_WindupEndsInReach_HitsExactlyOnce()
        {
            ZombieBrain brain = CreateInWindup();

            Assert.That(brain.Tick(Windup * 0.5f, AttackRange, true, false, false), Is.EqualTo(ZombieHit.None));
            Assert.That(brain.Tick(Windup * 0.5f, AttackReach, true, false, false), Is.EqualTo(ZombieHit.Target));
            Assert.That(brain.Tick(Step, AttackRange, true, false, false), Is.EqualTo(ZombieHit.None));
            Assert.That(brain.State, Is.EqualTo(ZombieState.Recover));
        }

        [TestCase(AttackReach + 0.1f, true)]
        [TestCase(AttackRange, false)]
        public void Tick_TargetDodgesDuringWindup_Misses(float distance, bool visible)
        {
            ZombieBrain brain = CreateInWindup();

            Assert.That(brain.Tick(Windup, distance, visible, false, false), Is.EqualTo(ZombieHit.None));
            Assert.That(brain.State, Is.EqualTo(ZombieState.Recover));
        }

        [Test]
        public void Tick_RecoverOver_ChasesAgain()
        {
            ZombieBrain brain = CreateInWindup();
            brain.Tick(Windup, AttackRange, true, false, false);

            brain.Tick(Recover, DetectRange, true, false, false);

            Assert.That(brain.State, Is.EqualTo(ZombieState.Chase));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Tick_Blocked_BreaksTheObstacleWhetherHuntingOrSearching(bool isHunting)
        {
            ZombieBrain brain = Create();
            if (isHunting) brain.Alert();
            else brain.Hear();

            brain.Tick(Step, DetectRange, false, false, true);
            Assert.That(brain.State, Is.EqualTo(ZombieState.Windup));
            Assert.That(brain.Tick(Windup, DetectRange, false, false, true), Is.EqualTo(ZombieHit.Obstacle));
        }

        [Test]
        public void Tick_BlockedForever_NeverGivesUp()
        {
            ZombieBrain brain = Create();
            brain.Alert();
            int hits = 0;

            for (float time = 0f; time < LoseTime * 10f; time += Step)
            {
                if (brain.Tick(Step, DetectRange, false, false, true) == ZombieHit.Obstacle) hits++;
                Assert.That(brain.State, Is.Not.EqualTo(ZombieState.Search));
            }

            Assert.That(hits, Is.GreaterThan(5));
        }

        [Test]
        public void Tick_BlockedButTargetInReach_AttacksTheTarget()
        {
            ZombieBrain brain = Create();
            brain.Alert();

            brain.Tick(Step, AttackRange, true, false, true);

            Assert.That(brain.Tick(Windup, AttackRange, true, false, true), Is.EqualTo(ZombieHit.Target));
        }

        [Test]
        public void Tick_ObstacleGoneDuringWindup_HitsNothing()
        {
            ZombieBrain brain = Create();
            brain.Alert();
            brain.Tick(Step, DetectRange, false, false, true);

            Assert.That(brain.Tick(Windup, DetectRange, false, false, false), Is.EqualTo(ZombieHit.None));
        }

        [Test]
        public void Tick_IdleAndBlocked_LeavesTheObstacleAlone()
        {
            ZombieBrain brain = Create();

            brain.Tick(Step, DetectRange, false, false, true);

            Assert.That(brain.State, Is.EqualTo(ZombieState.Idle));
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

            Assert.That(brain.Tick(Windup, 0f, true, false, false), Is.EqualTo(ZombieHit.None));
            Assert.That(entered, Is.EqualTo(new[] { ZombieState.Dead }));
        }
    }
}

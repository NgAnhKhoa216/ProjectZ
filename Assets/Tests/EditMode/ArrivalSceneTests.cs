using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.TownPlan;

namespace ProjectZ.Tests
{
    public sealed class ArrivalSceneTests
    {
        private static readonly ArrivalKind[] Kinds = { ArrivalKind.PlaneCrash, ArrivalKind.Shipwreck, ArrivalKind.Bunker };

        [TestCaseSource(nameof(Kinds))]
        public void At_TheEnd_StandsWhereTheGameBegins(ArrivalKind kind)
        {
            ScenePose pose = ArrivalScene.At(kind, ArrivalScene.Seconds, ArrivalScene.Length(kind));
            Assert.That((pose.Back, pose.Pitch, pose.Height), Is.EqualTo((0f, 0f, 0f)));
            Assert.That((pose.State.IsCrouching, pose.State.Arms), Is.EqualTo((false, ArmPose.Relaxed)));
            Assert.That(ArrivalScene.Dark(kind, ArrivalScene.Seconds), Is.Zero);
        }

        [TestCaseSource(nameof(Kinds))]
        public void At_AnyMoment_MovesWithoutJumps(ArrivalKind kind)
        {
            const float step = 0.02f, metresPerSecond = 9f;
            float metres = ArrivalScene.Length(kind);
            ScenePose before = ArrivalScene.At(kind, 0f, metres);
            for (float t = step; t <= ArrivalScene.Seconds; t += step)
            {
                ScenePose now = ArrivalScene.At(kind, t, metres);
                Assert.That(now.Back, Is.EqualTo(before.Back).Within(step * metresPerSecond), $"back at {t}");
                Assert.That(now.Height, Is.EqualTo(before.Height).Within(step * metresPerSecond), $"height at {t}");
                Assert.That(now.Pitch, Is.EqualTo(before.Pitch).Within(7f), $"pitch at {t}");
                Assert.That(now.Height, Is.GreaterThanOrEqualTo(0f));
                before = now;
            }
        }

        [Test]
        public void At_NoRoomBehind_StaysInPlace()
        {
            foreach (ArrivalKind kind in Kinds)
            {
                for (float t = 0f; t < ArrivalScene.Seconds; t += 0.25f)
                {
                    ScenePose pose = ArrivalScene.At(kind, t, 0f);
                    Assert.That(pose.Back, Is.Zero);
                    Assert.That(float.IsNaN(pose.State.Phase), Is.False);
                }
            }
        }
    }
}

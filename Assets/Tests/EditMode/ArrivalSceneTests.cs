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
                    // At the beach it gets up towards the land, so nothing has to be free behind it.
                    if (kind != ArrivalKind.Shipwreck) Assert.That(pose.Back, Is.Zero);
                    Assert.That(float.IsNaN(pose.State.Phase), Is.False);
                }
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GettingUp_AnyMoment_TouchesTheGroundAndMovesWithoutJumps(bool isOnBack)
        {
            const float step = 0.005f, thigh = 0.43f, shin = 0.47f;
            float[] before = null;
            for (float share = step; share < 1f; share += step)
            {
                var pose = new BodyPose();
                BodyMotion.PoseHuman(pose, new BodyState { Arms = isOnBack ? ArmPose.Spread : ArmPose.Drag, Rise = share }, thigh, shin);
                (float pitch, float height, _) = GettingUp.Root(isOnBack, share);
                float hips = height + (thigh + shin) * Cos(pitch) - pose.HipsDrop, lowest = hips;
                foreach (Bone leg in new[] { Bone.LegL, Bone.LegR })
                {
                    float upper = pitch + pose.Angles[(int)leg * 3], knee = hips - thigh * Cos(upper);
                    lowest = System.Math.Min(lowest, System.Math.Min(knee, knee - shin * Cos(upper + pose.Angles[(int)leg * 3 + 3])));
                }

                Assert.That(lowest, Is.InRange(-0.07f, 0.2f), $"at {share}");
                if (before != null) for (int i = 0; i < before.Length; i++) Assert.That(pose.Angles[i], Is.EqualTo(before[i]).Within(6f), $"angle {i} at {share}");
                before = pose.Angles;
            }
        }

        private static float Cos(float degrees) => (float)System.Math.Cos(degrees * System.Math.PI / 180);
    }
}

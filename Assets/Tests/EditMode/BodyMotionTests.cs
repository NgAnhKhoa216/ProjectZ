using System;
using System.Linq;
using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.Editor;

namespace ProjectZ.Tests
{
    public sealed class BodyMotionTests
    {
        private const float Thigh = 0.43f;
        private const float Shin = 0.47f;

        [TestCase(0f, false)]
        [TestCase(1.15f, false)]
        [TestCase(6.75f, false)]
        [TestCase(2f, true)]
        public void PoseHuman_InEveryStep_TheLowerFootIsOnTheGround(float speed, bool isCrouching)
        {
            var pose = new BodyPose();
            for (float phase = 0f; phase < 6.3f; phase += 0.1f)
            {
                BodyMotion.PoseHuman(pose, new BodyState { Speed = speed, Phase = phase, IsCrouching = isCrouching },
                    Thigh, Shin);

                float left = FootBelowHip(pose, Bone.LegL, Bone.ShinL);
                float right = FootBelowHip(pose, Bone.LegR, Bone.ShinR);
                Assert.That(Math.Max(left, right) + pose.HipsDrop, Is.EqualTo(Thigh + Shin).Within(0.001f), $"{phase}");
            }
        }

        [Test]
        public void PoseHuman_EveryArmPose_BendsTheElbowsTheRightWay()
        {
            var pose = new BodyPose();
            for (ArmPose arms = ArmPose.PistolAim; arms <= ArmPose.Search; arms++)
            {
                BodyMotion.PoseHuman(pose, new BodyState { Arms = arms, Swing = 0.5f }, Thigh, Shin);
                foreach (Bone elbow in new[] { Bone.ForearmL, Bone.ForearmR })
                {
                    Assert.That(pose.Angles[(int)elbow * 3], Is.InRange(-165f, 0f), $"{arms} {elbow}");
                }

                Assert.That(pose.Angles.All(angle => !float.IsNaN(angle)), Is.True, $"{arms}");
            }
        }

        [Test]
        public void PhaseFor_OneFullCycle_CoversTheDistanceOfItsSteps()
        {
            const float speed = 4.5f;
            double stride = BodyMotion.StrideAngle(speed) * Math.PI / 180.0;
            float distance = (float)(4.0 * (Thigh + Shin) * Math.Sin(stride));

            Assert.That(BodyMotion.PhaseFor(distance, speed, Thigh + Shin), Is.EqualTo(2.0 * Math.PI).Within(0.001));
        }

        [Test]
        public void Models_EveryCornerHasABoneAndEveryOutfitEveryColour()
        {
            foreach (BodyModel model in new[]
            {
                BodyModel.Human(1f, 0f, true, false), BodyModel.Human(1.25f, 0.3f, false, true),
                BodyModel.Animal(Species.Deer, false), BodyModel.Animal(Species.Bear, true)
            })
            {
                Assert.That(model.Weights.Count, Is.EqualTo(model.Shape.Positions.Count / 3));
            }

            Assert.That(Outfits.Count, Is.LessThanOrEqualTo(Outfits.Rows));
            for (int row = 0; row < Outfits.Count; row++)
            {
                for (int dye = 0; dye < BodyModel.Dyes; dye++) Outfits.ColorOf(row, dye);
            }
        }

        private static float FootBelowHip(BodyPose pose, Bone upper, Bone lower)
        {
            double thigh = pose.Angles[(int)upper * 3] * Math.PI / 180.0;
            double shin = thigh + pose.Angles[(int)lower * 3] * Math.PI / 180.0;
            return (float)(Thigh * Math.Cos(thigh) + Shin * Math.Cos(shin));
        }
    }
}

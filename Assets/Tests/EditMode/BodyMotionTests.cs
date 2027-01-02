using ProjectZ.TownPlan;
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
        public void PoseHuman_Running_NeverPutsAFootBelowTheGround()
        {
            var pose = new BodyPose();
            for (float phase = 0f; phase < 6.3f; phase += 0.1f)
            {
                BodyMotion.PoseHuman(pose, new BodyState { Speed = 6.75f, Phase = phase }, Thigh, Shin);

                float left = FootBelowHip(pose, Bone.LegL, Bone.ShinL);
                float right = FootBelowHip(pose, Bone.LegR, Bone.ShinR);
                Assert.That(Math.Max(left, right) + pose.HipsDrop, Is.LessThanOrEqualTo(Thigh + Shin + 0.001f), $"{phase}");
            }
        }

        [Test]
        public void PoseHuman_WalkingSideways_KeepsKneesAndChestAhead()
        {
            var pose = new BodyPose();
            BodyMotion.PoseHuman(pose, new BodyState { Speed = 4.5f, Way = 90f, Phase = 1.5f }, Thigh, Shin);

            float hips = pose.Angles[(int)Bone.Hips * 3 + 1];
            Assert.That(Math.Abs(hips + pose.Angles[(int)Bone.LegL * 3 + 1]), Is.LessThan(30f));
            Assert.That(Math.Abs(hips + pose.Angles[(int)Bone.Chest * 3 + 1]), Is.LessThan(10f));
            Assert.That(pose.Angles[(int)Bone.LegL * 3], Is.EqualTo(0f).Within(0.01f));

            float right = pose.Angles[(int)Bone.LegL * 3 + 2];
            BodyMotion.PoseHuman(pose, new BodyState { Speed = 4.5f, Way = 90f, Phase = 1.5f + (float)Math.PI }, Thigh, Shin);
            Assert.That(right - pose.Angles[(int)Bone.LegL * 3 + 2], Is.GreaterThan(25f), "from one side to the other");
        }

        [Test]
        public void PoseHuman_CrouchingStill_StandsOnTheFrontFoot()
        {
            var pose = new BodyPose();
            BodyMotion.PoseHuman(pose, new BodyState { IsCrouching = true }, Thigh, Shin);

            float left = FootBelowHip(pose, Bone.LegL, Bone.ShinL) * (float)Math.Cos(pose.Angles[(int)Bone.LegL * 3 + 2] * Math.PI / 180.0);
            Assert.That(left + pose.HipsDrop, Is.EqualTo(Thigh + Shin).Within(0.001f));
            Assert.That(pose.HipsDrop, Is.GreaterThan(0.35f));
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
        public void ClimbPath_GoesOverTheEdgeAndEndsOnTheGround()
        {
            const float top = 1.1f, floor = -0.2f;
            Assert.That(ClimbPath.At(0f, 0f, top, floor), Is.EqualTo((0f, 0f)));
            (float forward, float height) = ClimbPath.At(1f, 0f, top, floor);
            Assert.That(forward, Is.EqualTo(1f));
            Assert.That(height, Is.EqualTo(floor).Within(0.001f));
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                // The fence is about halfway.
                (forward, height) = ClimbPath.At(t, 0f, top, floor);
                if (forward > 0.4f && forward < 0.6f) Assert.That(height, Is.GreaterThan(top * 0.95f), $"{t}");
            }
        }

        [Test]
        public void PoseHuman_ClimbingAndHurt_ChangesWithoutJumps()
        {
            var pose = new BodyPose();
            foreach (ArmPose arms in new[] { ArmPose.Climb, ArmPose.Vault, ArmPose.Free, ArmPose.Ladder, ArmPose.Eat, ArmPose.Drink, ArmPose.Swallow, ArmPose.Disinfect, ArmPose.Dive, ArmPose.Guard, ArmPose.Stumble })
            {
                float[] last = null;
                // A ladder takes more than four seconds, so a hundredth of it is longer.
                float most = arms == ArmPose.Ladder ? 20f : 16f;
                for (float t = 0f; t <= 1f; t += 0.01f)
                {
                    BodyMotion.PoseHuman(pose, new BodyState { Arms = arms, Climb = t, Reload = t }, Thigh, Shin);
                    for (int bone = 0; last != null && bone < BodyPose.BoneCount; bone++) Assert.That(TurnBetween(last, pose.Angles, bone), Is.LessThan(most), $"{arms} {t} {(Bone)bone}");
                    last = pose.Angles.ToArray();
                }
            }

            BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.BladeRest }, Thigh, Shin);
            float free = pose.Angles[(int)Bone.ForearmL * 3];
            BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.BladeRest, HurtsBelly = true }, Thigh, Shin);
            Assert.That(pose.Angles[(int)Bone.ForearmL * 3], Is.LessThan(free - 30f), "the hand goes to the belly");
        }

        /// <summary>How far a joint really turns, because two sets of angles can mean nearly the same.</summary>
        private static double TurnBetween(float[] from, float[] to, int bone)
        {
            double[,] a = Turn(from), b = Turn(to);
            double trace = 0;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) trace += a[i, j] * b[i, j];
            return Math.Acos(Math.Max(-1, Math.Min(1, (trace - 1) / 2))) * 180 / Math.PI;

            // Around z, then x, then y, like Unity.
            double[,] Turn(float[] angles)
            {
                double x = angles[bone * 3] * Math.PI / 180, y = angles[bone * 3 + 1] * Math.PI / 180, z = angles[bone * 3 + 2] * Math.PI / 180;
                double cx = Math.Cos(x), sx = Math.Sin(x), cy = Math.Cos(y), sy = Math.Sin(y), cz = Math.Cos(z), sz = Math.Sin(z);
                return new[,]
                {
                    { cy * cz + sy * sx * sz, -cy * sz + sy * sx * cz, sy * cx },
                    { cx * sz, cx * cz, -sx },
                    { -sy * cz + cy * sx * sz, sy * sz + cy * sx * cz, cy * cx }
                };
            }
        }

        [Test]
        public void LadderPath_LeadsAlongTheWallAndThenOntoTheRoof()
        {
            const float away = 0.6f, onto = 0.95f;
            Assert.That(LadderPath.At(0f, away, onto), Is.EqualTo((-away, 0f)));
            (float fromWall, float height) = LadderPath.At(1f, away, onto);
            Assert.That(fromWall, Is.EqualTo(onto).Within(0.001f));
            Assert.That(height, Is.EqualTo(1f).Within(0.001f));
            float last = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                (fromWall, height) = LadderPath.At(t, away, onto);
                Assert.That(height, Is.GreaterThanOrEqualTo(last), $"{t}");
                // The feet are not inside of the wall.
                if (fromWall > -0.35f) Assert.That(height, Is.GreaterThan(0.97f), $"{t}");
                last = height;
            }
        }

        [Test]
        public void WindowDive_ClearsTheSillAndEndsOnItsFeet()
        {
            const float sill = 0.95f, thickness = 0.1f;
            float last = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                DivePose dive = WindowDive.At(t);
                Assert.That(dive.Forward, Is.GreaterThanOrEqualTo(last - 0.001f), $"{t}");
                // The belly slides over the sill, which is halfway.
                if (Math.Abs(dive.Forward - 0.5f) < 0.04f) Assert.That(dive.Height, Is.GreaterThan(sill + thickness), $"{t}");
                last = dive.Forward;
            }

            DivePose end = WindowDive.At(1f);
            Assert.That((end.Forward, end.Rise), Is.EqualTo((1f, 1f)));
            Assert.That(end.Pitch, Is.EqualTo(0f).Within(0.01f));
            Assert.That(end.Height, Is.EqualTo(0.9f).Within(0.01f));
        }

        [Test]
        public void TrapOpen_SlipsTwiceAndEndsOpen()
        {
            Assert.That(BodyMotion.TrapOpen(0f), Is.EqualTo(0f));
            Assert.That(BodyMotion.TrapOpen(0.4f), Is.LessThan(0.1f));
            Assert.That(BodyMotion.TrapOpen(0.64f), Is.LessThan(0.1f));
            Assert.That(BodyMotion.TrapOpen(1f), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void PoseHuman_EveryStrike_KeepsTheArmsWhole()
        {
            var pose = new BodyPose();
            foreach (MeleeStyle style in new[] { MeleeStyle.Knife, MeleeStyle.Bat, MeleeStyle.Blade, MeleeStyle.Fist })
            {
                foreach (MeleeMove move in new[] { MeleeMove.First, MeleeMove.Second, MeleeMove.Strong })
                {
                    for (float t = 0f; t <= 1f; t += 0.05f)
                    {
                        BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.Swing, Style = style, Move = move, Swing = t }, Thigh, Shin);
                        Assert.That(pose.Angles.All(angle => !float.IsNaN(angle)), Is.True, $"{style} {move} {t}");
                        Assert.That(pose.Angles[(int)Bone.ForearmR * 3], Is.InRange(-165f, 0f), $"{style} {move} {t}");
                    }
                }
            }
        }

        [Test]
        public void PoseHuman_WholeReload_MovesTheLeftHandWithoutAJump()
        {
            foreach (ReloadStyle style in Enum.GetValues(typeof(ReloadStyle)))
            {
                var pose = new BodyPose();
                float before = 0f, most = 0f, least = 0f;
                for (int i = 0; i <= 200; i++)
                {
                    BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.LongReload, ReloadStyle = style, Reload = i / 200f }, Thigh, Shin);
                    float elbow = pose.Angles[(int)Bone.ForearmL * 3];
                    if (i > 0) Assert.That(Math.Abs(elbow - before), Is.LessThan(12f), $"{style} at {i / 200f}");
                    if (i == 0) most = least = elbow;
                    most = Math.Max(most, elbow);
                    least = Math.Min(least, elbow);
                    before = elbow;
                }

                Assert.That(most - least, Is.GreaterThan(30f), $"{style} hardly moves");
            }
        }

        [Test]
        public void PoseHuman_NextRoundAfterAShot_MovesTheLeftHandAndBringsItBack()
        {
            foreach (ReloadStyle style in new[] { ReloadStyle.Shells, ReloadStyle.Bolt })
            {
                float ElbowAt(float cycle)
                {
                    var pose = new BodyPose();
                    BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.LongAim, ReloadStyle = style, Cycle = cycle }, Thigh, Shin);
                    return pose.Angles[(int)Bone.ForearmL * 3];
                }

                float most = 0f;
                for (int i = 1; i < 100; i++)
                {
                    Assert.That(Math.Abs(ElbowAt(i / 100f) - ElbowAt((i - 1) / 100f)), Is.LessThan(12f), $"{style} at {i}");
                    most = Math.Max(most, Math.Abs(ElbowAt(i / 100f) - ElbowAt(0f)));
                }

                Assert.That(most, Is.GreaterThan(10f), $"{style} hardly moves");
                Assert.That(ElbowAt(0.999f), Is.EqualTo(ElbowAt(0f)).Within(1f));
            }
        }

        [Test]
        public void HoldsAmmo_WholeReload_BringsAllRoundsAndEndsEmpty()
        {
            foreach ((ReloadStyle style, int times) in new[] { (ReloadStyle.Magazine, 1), (ReloadStyle.Shells, 4), (ReloadStyle.Bolt, 2) })
            {
                int brought = 0;
                for (int i = 1; i <= 200; i++)
                {
                    if (BodyMotion.HoldsAmmo(style, i / 200f) && !BodyMotion.HoldsAmmo(style, (i - 1) / 200f)) brought++;
                }

                Assert.That(brought, Is.EqualTo(times), style.ToString());
                Assert.That(BodyMotion.HoldsAmmo(style, 0f) || BodyMotion.HoldsAmmo(style, 1f), Is.False, style.ToString());
            }
        }

        [Test]
        public void PhaseFor_OneFullCycle_CoversTheDistanceOfItsSteps()
        {
            // A walk, where one foot is always on the ground.
            const float speed = 2f;
            double stride = BodyMotion.StrideAngle(speed) * Math.PI / 180.0;
            float distance = (float)(4.0 * (Thigh + Shin) * Math.Sin(stride));

            Assert.That(BodyMotion.PhaseFor(distance, speed, Thigh + Shin), Is.EqualTo(2.0 * Math.PI).Within(0.001));
        }

        [Test]
        public void Models_EveryCornerHasABoneAndEveryOutfitEveryColour()
        {
            foreach (BodyModel model in new[]
            {
                BodyModel.Human(), BodyModel.Zombie(ZombieLook.Brute), BodyModel.Zombie(ZombieLook.Bloated), BodyModel.Zombie(ZombieLook.Woman),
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

        [TestCase(MeleeMove.First, -1)]
        [TestCase(MeleeMove.Second, 1)]
        public void Swing_WithAnAxe_TurnsTheEdgeToWhereItGoes(MeleeMove move, int side)
        {
            var pose = new BodyPose();
            BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.Swing, Style = MeleeStyle.Bat, Move = move, Swing = 0.45f }, 0.43f, 0.47f);
            Assert.That(pose.WeaponRoll * side, Is.GreaterThan(80f));
            BodyMotion.PoseHuman(pose, new BodyState { Arms = ArmPose.Swing, Style = MeleeStyle.Bat, Move = MeleeMove.Strong, Swing = 0.45f }, 0.43f, 0.47f);
            Assert.That(pose.WeaponRoll, Is.Zero, "from above the edge already points down");
        }
    }
}

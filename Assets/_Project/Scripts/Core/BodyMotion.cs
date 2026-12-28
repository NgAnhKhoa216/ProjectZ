using System;

namespace ProjectZ.Core
{
    /// <summary>
    /// The joints of every figure. On an animal the arms are the front legs, and the chest is the neck.
    /// </summary>
    public enum Bone
    {
        Hips,
        Chest,
        Head,
        ArmL,
        ForearmL,
        ArmR,
        ForearmR,
        LegL,
        ShinL,
        LegR,
        ShinR
    }

    /// <summary>What the arms do. An animal bites instead.</summary>
    public enum ArmPose
    {
        Relaxed,
        Pistol,
        Rifle,
        Blade,
        Reach,
        Raise,
        Slam,
        Climb
    }

    /// <summary>The turn of every joint in degrees, and how far the hips are lowered.</summary>
    public sealed class BodyPose
    {
        public const int BoneCount = 11;

        /// <summary>x, y and z for each bone.</summary>
        public float[] Angles { get; } = new float[BoneCount * 3];

        public float HipsDrop { get; set; }

        public void Set(Bone bone, float x, float y = 0f, float z = 0f)
        {
            int at = (int)bone * 3;
            Angles[at] = x;
            Angles[at + 1] = y;
            Angles[at + 2] = z;
        }
    }

    /// <summary>What a figure is doing right now.</summary>
    public struct BodyState
    {
        /// <summary>Metres per second. Negative is backward.</summary>
        public float Speed;

        /// <summary>Place in the walking cycle, in radians.</summary>
        public float Phase;

        public ArmPose Arms;

        /// <summary>Progress of a melee swing from 0 to 1, or 0 without one.</summary>
        public float Swing;

        /// <summary>From 1 right after a shot down to 0.</summary>
        public float Kick;

        public bool IsCrouching;
        public bool IsUndead;
        public bool IsDead;

        /// <summary>Seconds, for breathing and swaying.</summary>
        public float Time;
    }

    /// <summary>
    /// Calculates poses instead of playing clips, so that steps always fit the real speed. Positive
    /// angles around x turn a hanging limb backward.
    /// </summary>
    public static class BodyMotion
    {
        private const float MaxStride = 44f;

        /// <summary>How far each leg swings to the front and to the back, in degrees.</summary>
        public static float StrideAngle(float speed)
        {
            speed = Math.Abs(speed);
            return Math.Min(MaxStride, 9f + 5.8f * speed) * Math.Min(1f, speed / 0.3f);
        }

        /// <summary>How much the phase goes on for a distance, so that feet do not slide.</summary>
        public static float PhaseFor(float distance, float speed, float legLength)
        {
            float angle = Math.Max(8f, StrideAngle(speed));
            return distance / (4f * legLength * Sin(angle)) * 2f * (float)Math.PI;
        }

        public static void PoseHuman(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            float stride = StrideAngle(state.Speed);
            float left = Step(pose, Bone.LegL, Bone.ShinL, state, stride, 0f, 1f, thigh, shin);
            // The dead drag one leg.
            float right = Step(pose, Bone.LegR, Bone.ShinR, state, stride, (float)Math.PI, state.IsUndead ? 0.5f : 1f,
                thigh, shin);
            pose.HipsDrop = thigh + shin - Math.Max(left, right);

            float beat = Wave(state.Phase);
            float breath = Wave(state.Time * 1.6f);
            float run = Math.Min(1f, Math.Abs(state.Speed) / 6f);
            float lean = state.IsUndead ? 13f : 2f + run * 9f;
            if (state.IsCrouching) lean += 24f;
            float sway = state.IsUndead ? beat * 7f + breath * 2f : 0f;
            float turn = beat * stride * 0.16f;
            pose.Set(Bone.Hips, 0f, -turn, 0f);
            pose.Set(Bone.Chest, lean + breath, turn * 2f, sway);
            pose.Set(Bone.Head, state.IsUndead ? -4f + breath * 3f : -lean * 0.8f, -turn, state.IsUndead ? 14f : 0f);
            PoseArms(pose, state, beat, breath, stride, lean);
            if (state.IsDead) PoseDead(pose);
        }

        public static void PoseAnimal(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            float stride = StrideAngle(state.Speed);
            bool isRunning = Math.Abs(state.Speed) > 2.5f;
            const float half = (float)Math.PI;
            // Walking moves the legs crosswise. Running moves the front pair and then the back pair.
            float frontLeft = Step(pose, Bone.ArmL, Bone.ForearmL, state, stride, 0f, 1f, thigh, shin);
            float frontRight = Step(pose, Bone.ArmR, Bone.ForearmR, state, stride, isRunning ? 0.5f : half, 1f, thigh, shin);
            float backLeft = Step(pose, Bone.LegL, Bone.ShinL, state, stride, half, 1f, thigh, shin);
            float backRight = Step(pose, Bone.LegR, Bone.ShinR, state, stride, isRunning ? half + 0.5f : 0f, 1f, thigh, shin);
            pose.HipsDrop = thigh + shin
                - Math.Max(Math.Max(frontLeft, frontRight), Math.Max(backLeft, backRight));

            float beat = Wave(state.Phase);
            float breath = Wave(state.Time * 1.4f);
            pose.Set(Bone.Hips, isRunning ? beat * 6f : 0f, 0f, state.IsUndead ? beat * 4f : 0f);
            // Standing still it looks down to the grass now and then.
            float graze = stride < 1f && !state.IsUndead && Wave(state.Time * 0.35f) > 0.1f ? 55f : 0f;
            float neck = state.Arms == ArmPose.Raise ? -28f : state.Arms == ArmPose.Slam ? 34f : graze + beat * 4f;
            pose.Set(Bone.Chest, neck + breath);
            pose.Set(Bone.Head, state.Arms == ArmPose.Raise ? 10f : graze * 0.3f, 0f, state.IsUndead ? 12f : 0f);
            if (state.IsDead)
            {
                foreach (Bone leg in new[] { Bone.ArmL, Bone.ArmR, Bone.LegL, Bone.LegR }) pose.Set(leg, leg < Bone.LegL ? -22f : 24f);
                foreach (Bone leg in new[] { Bone.ForearmL, Bone.ForearmR, Bone.ShinL, Bone.ShinR }) pose.Set(leg, 18f);
                pose.HipsDrop = 0f;
            }
        }

        /// <summary>Poses one leg. Returns how far below the hip its foot is.</summary>
        private static float Step(BodyPose pose, Bone upper, Bone lower, in BodyState state, float stride, float offset,
            float strength, float thigh, float shin)
        {
            float phase = state.Phase + offset;
            float swing = -Wave(phase) * stride * strength;
            // The knee bends while the leg comes forward.
            float knee = Math.Max(0f, (float)Math.Cos(phase)) * stride * 1.45f * strength + 3f;
            if (state.IsCrouching)
            {
                swing -= 52f;
                knee += 92f;
            }

            if (state.Arms == ArmPose.Climb)
            {
                swing = upper == Bone.LegL ? -95f : -20f;
                knee = upper == Bone.LegL ? 100f : 35f;
            }

            pose.Set(upper, swing);
            pose.Set(lower, knee);
            return thigh * Cos(swing) + shin * Cos(swing + knee);
        }

        private static void PoseArms(BodyPose pose, in BodyState state, float beat, float breath, float stride, float lean)
        {
            switch (state.Arms)
            {
                case ArmPose.Pistol:
                    // The chest leans, but the gun stays level.
                    pose.Set(Bone.ArmR, -86f - lean - state.Kick * 14f, -13f);
                    pose.Set(Bone.ForearmR, -3f);
                    pose.Set(Bone.ArmL, -82f - lean - state.Kick * 14f, 27f);
                    pose.Set(Bone.ForearmL, -8f);
                    break;

                case ArmPose.Rifle:
                    pose.Set(Bone.ArmR, -32f - lean - state.Kick * 6f, -8f, -10f);
                    pose.Set(Bone.ForearmR, -66f);
                    pose.Set(Bone.ArmL, -70f - lean - state.Kick * 6f, 34f);
                    pose.Set(Bone.ForearmL, -16f);
                    break;

                case ArmPose.Blade:
                    PoseBlade(pose, state, beat, stride, lean);
                    break;

                case ArmPose.Reach:
                    pose.Set(Bone.ArmL, -78f - lean + breath * 5f, 6f);
                    pose.Set(Bone.ForearmL, -12f + breath * 6f);
                    pose.Set(Bone.ArmR, -66f - lean - breath * 6f, -5f);
                    pose.Set(Bone.ForearmR, -20f);
                    break;

                case ArmPose.Raise:
                    pose.Set(Bone.ArmL, -148f - lean, 10f);
                    pose.Set(Bone.ForearmL, -30f);
                    pose.Set(Bone.ArmR, -140f - lean, -10f);
                    pose.Set(Bone.ForearmR, -36f);
                    break;

                case ArmPose.Slam:
                    pose.Set(Bone.Chest, lean + 22f);
                    pose.Set(Bone.ArmL, -72f - lean, 14f);
                    pose.Set(Bone.ForearmL, -4f);
                    pose.Set(Bone.ArmR, -68f - lean, -14f);
                    pose.Set(Bone.ForearmR, -4f);
                    break;

                case ArmPose.Climb:
                    pose.Set(Bone.ArmL, -158f, 0f, -6f);
                    pose.Set(Bone.ForearmL, -14f);
                    pose.Set(Bone.ArmR, -150f, 0f, 6f);
                    pose.Set(Bone.ForearmR, -24f);
                    break;

                default:
                    float hang = state.IsUndead ? -14f : 0f;
                    pose.Set(Bone.ArmL, hang + beat * stride * 0.8f - lean * 0.5f, 0f, -7f);
                    pose.Set(Bone.ForearmL, -10f - stride * 0.5f);
                    pose.Set(Bone.ArmR, hang - beat * stride * 0.8f - lean * 0.5f, 0f, 7f);
                    pose.Set(Bone.ForearmR, -10f - stride * 0.5f);
                    break;
            }
        }

        private static void PoseBlade(BodyPose pose, in BodyState state, float beat, float stride, float lean)
        {
            pose.Set(Bone.ArmL, beat * stride * 0.6f - lean * 0.5f, 0f, -9f);
            pose.Set(Bone.ForearmL, -28f);
            if (state.Swing <= 0f)
            {
                pose.Set(Bone.ArmR, -24f - lean, -4f, 8f);
                pose.Set(Bone.ForearmR, -62f);
                return;
            }

            // Out to the right, then across to the left.
            float across = 1f - 2f * Math.Min(1f, state.Swing);
            pose.Set(Bone.Chest, lean + 6f, across * 42f);
            pose.Set(Bone.ArmR, -82f - lean, across * 48f - 14f);
            pose.Set(Bone.ForearmR, -8f);
        }

        private static void PoseDead(BodyPose pose)
        {
            pose.HipsDrop = 0f;
            pose.Set(Bone.Hips, 0f);
            pose.Set(Bone.Chest, 0f, 6f, 5f);
            pose.Set(Bone.Head, 0f, 32f, 0f);
            pose.Set(Bone.ArmL, 0f, 0f, -58f);
            pose.Set(Bone.ForearmL, 0f, 0f, -38f);
            pose.Set(Bone.ArmR, 0f, 0f, 34f);
            pose.Set(Bone.ForearmR, 0f, 0f, 24f);
            pose.Set(Bone.LegL, 0f, 0f, -12f);
            pose.Set(Bone.ShinL, 0f);
            pose.Set(Bone.LegR, 0f, 0f, 16f);
            pose.Set(Bone.ShinR, 0f, 0f, -26f);
        }

        private static float Wave(float angle) => (float)Math.Sin(angle);

        private static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180.0);

        private static float Cos(float degrees) => (float)Math.Cos(degrees * Math.PI / 180.0);
    }
}

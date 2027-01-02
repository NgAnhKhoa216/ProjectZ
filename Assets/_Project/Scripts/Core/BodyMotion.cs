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

    /// <summary>What the left hand does while a gun is reloaded.</summary>
    public enum ReloadStyle
    {
        /// <summary>The old magazine out, a new one in, and the slide back.</summary>
        Magazine,

        /// <summary>One shell after the other, and a pump at the end.</summary>
        Shells,

        /// <summary>Bolt open, cartridges in from above, bolt closed.</summary>
        Bolt
    }

    /// <summary>What the arms do. An animal bites instead.</summary>
    public enum ArmPose
    {
        Relaxed,

        /// <summary>Both hands on the pistol, at eye height.</summary>
        PistolAim,

        /// <summary>Both hands, pointing at the ground ahead.</summary>
        PistolLow,

        /// <summary>In one hand, while the other holds the body up from the ground.</summary>
        PistolDown,

        /// <summary>One hand, muzzle up, for a sprint.</summary>
        PistolRun,

        /// <summary>In one hand next to the leg, when nobody has to be shot.</summary>
        PistolRest,

        PistolReload,
        LongReload,

        /// <summary>A long gun at the shoulder.</summary>
        LongAim,

        /// <summary>A long gun pointing down across the body.</summary>
        LongLow,

        /// <summary>Crouching, with the gun next to the leg and the other hand on the knee.</summary>
        PistolCrouch,

        /// <summary>Crouching, with a long gun across the knees and its muzzle at the ground.</summary>
        LongCrouch,

        /// <summary>A long gun resting at the hip.</summary>
        LongRest,

        /// <summary>A blade hanging next to the leg.</summary>
        BladeRest,

        /// <summary>A blade in front, with the free hand as a guard.</summary>
        BladeGuard,

        /// <summary>A blade held away from the body, for a sprint.</summary>
        BladeRun,

        /// <summary>A blade held backward at the chest, for sneaking.</summary>
        BladeSneak,

        Swing,

        /// <summary>From above into somebody who has not noticed.</summary>
        Stab,

        /// <summary>Both hands in a box.</summary>
        Search,

        /// <summary>The same on the ground in front of the knees.</summary>
        SearchLow,

        /// <summary>The right hand winds something around the left arm.</summary>
        Treat,
        Reach,
        Raise,
        Slam,

        /// <summary>Thrown back by a hard strike.</summary>
        Stagger,
        Climb,

        /// <summary>Over a window sill, with the hands on it.</summary>
        Vault,

        /// <summary>On a motorbike with the hands on the bars, and behind whoever drives.</summary>
        Ride,
        RideBehind,

        /// <summary>Fuel goes from a can into the motor in the right hand.</summary>
        Refuel,

        /// <summary>Both hands on a can that is poured into a car, and a hand that hammers on an engine.</summary>
        Pour,
        Hammer,

        /// <summary>Throws something with the right hand.</summary>
        Throw,

        /// <summary>On the belly, one arm after the other pulls the body on. The phase is the place in this.</summary>
        Drag,

        /// <summary>On the back, with arms and legs far apart.</summary>
        Spread,

        /// <summary>Sitting on the ground, with both hands at the jaws around the left foot.</summary>
        Free,

        /// <summary>Hand over hand up the rungs of a ladder.</summary>
        Ladder,

        /// <summary>A can in the left hand, and the right one goes to the mouth three times.</summary>
        Eat,

        /// <summary>Opens a bottle and puts it to the mouth.</summary>
        Drink,

        /// <summary>Shakes pills out of a bottle into the left hand, and throws the head back.</summary>
        Swallow,

        /// <summary>Pours something over the left arm and wipes it.</summary>
        Disinfect,

        /// <summary>Head first through a window, with the arms ahead. Something else tips the body over.</summary>
        Dive,

        /// <summary>The weapon or the arms across the chest, and for a push straight ahead.</summary>
        Guard,

        /// <summary>A blow throws the upper body back.</summary>
        Stumble,

        /// <summary>Falls over backwards. Something else tips the body over.</summary>
        Tumble
    }

    /// <summary>The turn of every joint in degrees, and how far the hips are lowered.</summary>
    public sealed class BodyPose
    {
        public const int BoneCount = 11;

        /// <summary>x, y and z for each bone.</summary>
        public float[] Angles { get; } = new float[BoneCount * 3];

        public float HipsDrop { get; set; }

        /// <summary>Where the weapon points, from the direction the figure looks. Positive is down.</summary>
        public float WeaponPitch { get; set; }

        /// <summary>Positive is to the right.</summary>
        public float WeaponYaw { get; set; }

        /// <summary>Around its own length, so that the edge of an axe goes ahead. Positive is to the left, like a wheel.</summary>
        public float WeaponRoll { get; set; }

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
        /// <summary>Metres per second.</summary>
        public float Speed;

        /// <summary>Where it walks to, in degrees from where it looks. Positive is to the right.</summary>
        public float Way;

        /// <summary>Place in the walking cycle, in radians.</summary>
        public float Phase;

        public ArmPose Arms;

        /// <summary>Progress of a swing or a stab from 0 to 1.</summary>
        public float Swing;

        /// <summary>From 0 to 1 while a pump or a bolt brings in the next round after a shot.</summary>
        public float Cycle;

        /// <summary>Progress of a reload from 0 to 1.</summary>
        public float Reload;
        public ReloadStyle ReloadStyle;

        /// <summary>Whether the left hand holds a flashlight. A long gun has its own.</summary>
        public bool HasTorch;

        /// <summary>From 1 right after a shot down to 0.</summary>
        public float Kick;

        public bool IsCrouching;
        public bool IsAirborne;

        /// <summary>Sitting on the ground, badly hurt.</summary>
        public bool IsDown;

        /// <summary>From 1 at the moment of the last hit to 0 on the ground.</summary>
        public float Collapse;

        /// <summary>On the back in a bed. Whoever shows the figure lays it down.</summary>
        public bool IsSleeping;

        /// <summary>From 1 right after touching the ground again down to 0.</summary>
        public float Landing;
        public bool IsUndead;

        /// <summary>Any number. The dead differ in how they walk, strike and hold themselves.</summary>
        public int Variant;

        /// <summary>From 1 right after a hit to 0.</summary>
        public float Flinch;

        /// <summary>How the weapon in hand is used, and what is done with it now.</summary>
        public MeleeStyle Style;
        public MeleeMove Move;
        public bool IsDead;

        /// <summary>Goes down on its knees and then on its face, instead of tipping over.</summary>
        public bool FallsForward;

        /// <summary>How far it is with falling forward, from 0 to 1.</summary>
        public float Dying;

        /// <summary>On the belly, because a leg is missing.</summary>
        public bool IsCrawling;

        /// <summary>How much a leg hurts, from 0 to 1.</summary>
        public float LimpLeft, LimpRight;

        /// <summary>Wounds that somebody holds with a free hand.</summary>
        public bool HurtsHead, HurtsChest, HurtsBelly, HurtsArmLeft, HurtsArmRight;

        /// <summary>Progress of climbing from 0 to 1, and the height of the edge in metres, or 0 for a usual one.</summary>
        public float Climb, ClimbRise;

        /// <summary>Progress of getting up from the ground from 0 to 1, out of the pose of the arms.</summary>
        public float Rise;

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
        private const float SittingDrop = 0.77f;

        /// <summary>Part of a strong attack until it lands.</summary>
        public const float StrongWindup = 0.6f;
        private const float RunFloat = 0.45f;

        /// <summary>Degrees between an edge that hangs down and one that cuts to the side.</summary>
        private const float EdgeTurn = 86f;
        private const float LimpShare = 0.72f;
        private const float CrouchLean = 28f;

        /// <summary>With a gun the back stays upright.</summary>
        private const float GunCrouchLean = 7f;
        private const float HipsTurn = 14f;

        /// <summary>Legs open less to the side than to the front.</summary>
        private const float SideStep = 0.45f;

        /// <summary>And further apart, so that they hardly cross.</summary>
        private const float SideStance = 7f;

        /// <summary>From the grip of a long gun to the left hand.</summary>
        public const float ForeGrip = 0.36f;

        // Where the body model has its joints, in metres.
        private const float ChestHeight = 1f;
        private const float ShoulderHeight = 1.41f;
        private const float ShoulderSide = 0.215f;
        private const float UpperArm = 0.28f;
        private const float Forearm = 0.27f;

        /// <summary>How far each leg swings to the front and to the back, in degrees.</summary>
        public static float StrideAngle(float speed)
        {
            speed = Math.Abs(speed);
            return Math.Min(MaxStride, 9f + 5.8f * speed) * Math.Min(1f, speed / 0.3f);
        }

        /// <summary>From 0 for a walk to 1 for a full run.</summary>
        private static float AirShare(float speed) => Math.Max(0f, Math.Min(1f, (Math.Abs(speed) - 2f) / 4f));

        /// <summary>How much the phase goes on for a distance, so that feet do not slide.</summary>
        public static float PhaseFor(float distance, float speed, float legLength)
        {
            float angle = Math.Max(8f, StrideAngle(speed));
            // While both feet are in the air it gets further with every step.
            return distance / (4f * legLength * Sin(angle) * (1f + 0.6f * AirShare(speed))) * 2f * (float)Math.PI;
        }

        public static void PoseHuman(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            if (state.Rise > 0f)
            {
                GetUp(pose, state, thigh, shin);
                return;
            }

            pose.WeaponRoll = 0f;
            float stride = StrideAngle(state.Speed);
            float left = Step(pose, Bone.LegL, Bone.ShinL, state, stride, 0f, 1f - LimpShare * state.LimpLeft, thigh, shin);
            // The dead drag one leg.
            float right = Step(pose, Bone.LegR, Bone.ShinR, state, stride, (float)Math.PI, 
                state.IsUndead ? 0.5f : 1f - LimpShare * state.LimpRight,
                thigh, shin);
            float run = Math.Min(1f, Math.Abs(state.Speed) / 6f);
            // Faster than a walk both feet leave the ground, so the body does not sink with every long step.
            pose.HipsDrop = (thigh + shin - Math.Max(left, right)) * (state.IsCrouching ? 1f : 1f - RunFloat * AirShare(state.Speed));

            // It sits down on the edge for a moment, with one foot on each side.
            if (state.Arms == ArmPose.Vault) pose.HipsDrop += 0.26f * Smooth((state.Climb - 0.28f) / 0.2f) * (1f - Smooth((state.Climb - 0.54f) / 0.2f));

            if (state.Arms == ArmPose.Free) SitInTrap(pose, state, thigh, shin);

            float beat = Wave(state.Phase);
            float breath = Wave(state.Time * 1.6f);
            int kind = state.IsUndead ? state.Variant % 4 : 0;
            float lean = state.IsUndead ? kind == 1 ? 27f : kind == 2 ? 5f : 13f : 2f + run * 9f;
            if (state.IsDown) lean = -24f;
            else if (state.IsCrouching) lean += HoldsGun(state.Arms) ? GunCrouchLean : CrouchLean;
            bool isFree = IsHandFree(state);
            if (isFree) lean += state.HurtsBelly ? 17f : state.HurtsChest ? 8f : 0f;
            float sway = state.IsUndead ? beat * 7f + breath * 2f : 0f;
            // Away from the leg that hurts, whenever it carries the body.
            sway += (state.LimpRight - state.LimpLeft) * Math.Max(0f, beat * (state.LimpRight > state.LimpLeft ? 1f : -1f)) * 14f;
            float turn = beat * stride * 0.16f;
            // The hips turn a little to the side it walks to. The knees must not, or it looks like a dance.
            float hips = HipsTurn * Sin(state.Way) * Math.Min(1f, state.Speed / 3f) - turn;
            pose.Set(Bone.Hips, 0f, hips, 0f);
            pose.Set(Bone.Chest, lean + breath, turn, sway);
            pose.Set(Bone.Head, state.IsUndead ? -4f + breath * 3f : -lean * 0.8f, -turn, state.IsUndead ? 14f : 0f);
            PoseArms(pose, state, beat, breath, stride, lean);
            if (isFree) HoldWound(pose, state, breath);
            if (state.IsUndead) Deform(pose, state, kind);
            // The arms were posed for a chest that looks ahead, so it undoes the turn of the hips.
            pose.Angles[(int)Bone.Chest * 3 + 1] -= hips;
            if (state.IsDown) Sit(pose, state);
            else if (state.IsAirborne) Jump(pose);
            else if (state.IsCrouching) Kneel(pose, state, thigh, shin);
            else if (state.Landing > 0f) Land(pose, state, thigh, shin);
            else if (IsReady(state.Arms)) TakeStance(pose, state, thigh, shin);
            if (state.Arms == ArmPose.Ride || state.Arms == ArmPose.RideBehind) Ride(pose, state, breath);
            if (state.IsCrawling) Crawl(pose, state, beat);
            if (state.IsDead && state.FallsForward) DieForward(pose, state);
            else if (state.IsDead) PoseDead(pose);
            else if (state.IsSleeping) PoseAsleep(pose, breath);
            else if (state.Arms == ArmPose.Drag) PoseDrag(pose, state);
            else if (state.Arms == ArmPose.Spread) PoseSpread(pose, state, breath);
        }

        private static void GetUp(BodyPose pose, BodyState state, float thigh, float shin)
        {
            float share = state.Rise;
            bool isOnBack = state.Arms == ArmPose.Spread;
            state.Rise = 0f;
            PoseHuman(pose, state, thigh, shin);
            var lying = (float[])pose.Angles.Clone();
            state.Arms = ArmPose.Relaxed;
            PoseHuman(pose, state, thigh, shin);
            GettingUp.Pose(pose, lying, isOnBack, share);
        }

        private static void PoseDrag(BodyPose pose, in BodyState state)
        {
            // From 1 to 0 the right arm pulls, while the left one reaches out and the left knee comes up.
            float reach = 0.5f + 0.5f * Wave(state.Phase + (float)Math.PI / 2f);
            float bend = 2f * reach - 1f;
            pose.HipsDrop = 0f;
            pose.Set(Bone.Hips, 0f, 9f * bend, -7f * bend);
            pose.Set(Bone.Chest, -15f, -14f * bend, 15f * bend);
            pose.Set(Bone.Head, -30f, 0f, -10f * bend);
            Side(Bone.ArmR, Bone.ForearmR, Bone.LegR, Bone.ShinR, reach, 1f - reach, 1f);
            // The left leg is hurt, so its knee does not come up as far.
            Side(Bone.ArmL, Bone.ForearmL, Bone.LegL, Bone.ShinL, 1f - reach, 0.6f * reach, -1f);

            // All of it stays flat on the ground: the elbow and the knee go out to the side.
            void Side(Bone upper, Bone lower, Bone leg, Bone foot, float arm, float knee, float side)
            {
                pose.Set(upper, 40f * arm - 14f, 0f, side * (48f + 108f * arm));
                pose.Set(lower, 0f, 0f, side * (104f - 92f * arm));
                pose.Set(leg, 2f, 0f, side * (6f + 62f * knee));
                pose.Set(foot, 6f, 0f, side * -88f * knee);
            }
        }

        private static void PoseSpread(BodyPose pose, in BodyState state, float breath)
        {
            pose.HipsDrop = 0f;
            pose.Set(Bone.Hips, 0f);
            pose.Set(Bone.Chest, breath, 0f, 4f);
            // Something pulls at the hair.
            pose.Set(Bone.Head, -6f + state.Flinch * 16f, 24f - state.Flinch * 40f, 0f);
            pose.Set(Bone.ArmL, 6f, 0f, -76f);
            pose.Set(Bone.ForearmL, -18f);
            pose.Set(Bone.ArmR, 4f, 0f, 92f);
            pose.Set(Bone.ForearmR, -30f);
            pose.Set(Bone.LegL, 2f, 0f, -24f);
            pose.Set(Bone.ShinL, 6f);
            pose.Set(Bone.LegR, -3f, 0f, 19f);
            pose.Set(Bone.ShinR, 20f);
        }

        public static void PoseAnimal(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            if (shin == 0f)
            {
                PoseSnake(pose, state);
                return;
            }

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

        /// <summary>A wave runs through it from the head to the tail. Before it bites, the front stands up.</summary>
        private static void PoseSnake(BodyPose pose, in BodyState state)
        {
            const float lag = 1.5f;
            float phase = state.Phase;
            foreach (Bone bone in (Bone[])Enum.GetValues(typeof(Bone))) pose.Set(bone, 0f);
            pose.HipsDrop = 0f;
            if (state.IsDead) return;
            float up = state.Arms == ArmPose.Raise ? 58f : state.Arms == ArmPose.Reach ? 30f : 0f;
            // Stretched out in a bite, and otherwise never quite straight.
            float wide = state.Arms == ArmPose.Slam ? 6f : 44f;
            // Where each piece points to. A joint only turns by the difference.
            float front = Heading(1f), middle = Heading(0f), tail = Heading(-1f), end = Heading(-2f);
            pose.Set(Bone.Hips, 0f, middle);
            pose.Set(Bone.Chest, -up, front - middle);
            pose.Set(Bone.Head, up, -front + 6f * Wave(state.Time * 1.3f));
            pose.Set(Bone.LegL, 0f, tail - middle);
            pose.Set(Bone.ShinL, 0f, end - tail);

            float Heading(float piece) => wide * Sin(Degrees(phase + piece * lag));
        }

        /// <summary>Poses one leg. Returns how far below the hip its foot is.</summary>
        private static float Step(BodyPose pose, Bone upper, Bone lower, in BodyState state, float stride, float offset,
            float strength, float thigh, float shin)
        {
            float phase = state.Phase + offset;
            float swing = -Wave(phase) * stride * strength * Cos(state.Way);
            float aside = Wave(phase) * stride * strength * SideStep * Sin(state.Way);
            // For an animal the front and back legs of one side go the same way.
            bool isLeft = upper == Bone.LegL || upper == Bone.ArmL;
            aside += (isLeft ? -SideStance : SideStance) * Math.Abs(Sin(state.Way)) * Math.Min(1f, state.Speed);
            // The knee bends while the leg comes forward.
            float knee = Math.Max(0f, (float)Math.Cos(phase)) * stride * 1.45f * strength + 3f;
            if (state.IsCrouching)
            {
                // Close to how it squats, so that a short step does not change the whole pose.
                bool isFront = upper == Bone.LegL;
                swing -= isFront ? 72f : 52f;
                knee += isFront ? 90f : 100f;
            }

            // A leg that hurts stays behind, stiff and turned outward, and is dragged along.
            float limp = upper == Bone.LegL ? state.LimpLeft : upper == Bone.LegR ? state.LimpRight : 0f;
            if (!state.IsCrouching)
            {
                swing += 9f * limp * Math.Min(1f, stride / 12f);
                knee *= 1f - 0.6f * limp;
            }

            if (state.Arms == ArmPose.Climb || state.Arms == ArmPose.Vault)
            {
                // One leg after the other.
                float[][] keys = state.Arms == ArmPose.Vault ? isLeft ? VaultLeft : VaultRight : isLeft ? ClimbLeft : ClimbRight;
                swing = Keys.At(keys, state.Climb, 1);
                knee = Keys.At(keys, state.Climb, 2);
                aside = Keys.At(keys, state.Climb, 3) * (isLeft ? -1f : 1f);
            }

            if (state.Arms == ArmPose.Dive)
            {
                // It pushes itself off, and then the legs only follow.
                float push = Smooth(state.Climb / 0.14f) * (1f - Smooth((state.Climb - 0.2f) / 0.12f)), trail = Smooth((state.Climb - 0.24f) / 0.1f);
                float kick = Wave(state.Climb * 46f) * 14f * trail * (isLeft ? 1f : -1f);
                swing = (isLeft ? -46f : 14f) * push + 12f * trail + kick;
                knee = 3f + (isLeft ? 52f : 24f) * push + (34f + kick) * trail * (1f - Smooth((state.Climb - 0.42f) / 0.1f));
                aside = (isLeft ? -9f : 9f) * trail;
            }

            if (state.Arms == ArmPose.Ladder)
            {
                // The foot on the side of the lower hand stands higher.
                float rungs = OnLadder(state.Climb), step2 = Wave(LadderPhase(state.Climb)) * (isLeft ? 1f : -1f);
                swing = (-46f - 24f * step2) * rungs;
                knee = 3f + (62f + 30f * step2) * rungs;
                aside = (isLeft ? -5f : 5f) * rungs;
            }

            pose.Set(upper, swing, (isLeft ? -24f : 24f) * limp, aside);
            pose.Set(lower, knee);
            return (thigh * Cos(swing) + shin * Cos(swing + knee)) * Cos(aside);
        }

        /// <summary>Nothing in the left hand, and nothing to do for it.</summary>
        private static bool IsHandFree(in BodyState state) => !state.IsUndead && !state.IsDown && !state.HasTorch
            && (state.Arms == ArmPose.Relaxed || state.Arms == ArmPose.PistolRest || state.Arms == ArmPose.BladeRest
                || state.Arms == ArmPose.PistolRun || state.Arms == ArmPose.BladeRun);

        /// <summary>The left hand presses on what hurts. An arm that hurts itself is held close to the body.</summary>
        private static void HoldWound(BodyPose pose, in BodyState state, float breath)
        {
            float press = breath * 0.006f;
            if (state.HurtsArmLeft) PutHand(pose, false, -0.03f, 1.1f + press, 0.21f, 8f);
            else if (state.HurtsBelly) PutHand(pose, false, 0.02f, 1.04f + press, 0.2f, 34f);
            else if (state.HurtsArmRight) PutHand(pose, false, 0.17f, 1.23f + press, 0.17f, 22f);
            else if (state.HurtsChest) PutHand(pose, false, 0.05f, 1.27f + press, 0.2f, 30f);
            else if (state.HurtsHead) PutHand(pose, false, -0.12f, 1.63f + press, 0.13f, 48f);
            if (!state.HurtsHead) return;
            int head = (int)Bone.Head * 3;
            pose.Angles[head] += 12f + breath * 4f;
            pose.Angles[head + 2] -= 11f;
        }

        private static bool HoldsGun(ArmPose arms) => arms > ArmPose.Relaxed && arms <= ArmPose.LongRest;

        private static bool IsReady(ArmPose arms) =>
            arms == ArmPose.Guard || arms == ArmPose.PistolAim || arms == ArmPose.LongAim || (arms >= ArmPose.BladeGuard && arms <= ArmPose.Stab);

        /// <summary>Feet apart while it stands and is ready to fight.</summary>
        private static void TakeStance(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            float share = 1f - Math.Min(1f, Math.Abs(state.Speed));
            float left = PlaceLeg(pose, Bone.LegL, Bone.ShinL, share, -22f, 16f, -7f, 0f, thigh, shin);
            float right = PlaceLeg(pose, Bone.LegR, Bone.ShinR, share, 10f, 14f, 8f, 0f, thigh, shin);
            if (share > 0f) pose.HipsDrop = thigh + shin - Math.Max(left, right);
        }

        /// <summary>
        /// Standing still it goes down on one knee. With a gun that rests it squats, with one foot in front,
        /// the other on its toes and the knees apart.
        /// </summary>
        private static void Kneel(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            float share = 1f - Math.Min(1f, Math.Abs(state.Speed));
            // Only a gun that rests lies across both knees.
            bool isOnKnee = state.Arms != ArmPose.PistolCrouch && state.Arms != ArmPose.LongCrouch;
            float left = isOnKnee
                ? PlaceLeg(pose, Bone.LegL, Bone.ShinL, share, -88f, 88f, 0f, -14f, thigh, shin)
                : PlaceLeg(pose, Bone.LegL, Bone.ShinL, share, -84f, 78f, 0f, -26f, thigh, shin);
            float right = isOnKnee
                ? PlaceLeg(pose, Bone.LegR, Bone.ShinR, share, -4f, 100f, 4f, 10f, thigh, shin)
                : PlaceLeg(pose, Bone.LegR, Bone.ShinR, share, -72f, 112f, 0f, 46f, thigh, shin);
            if (share > 0f) pose.HipsDrop = thigh + shin - Math.Max(left, right);
        }

        /// <summary>What is wrong with this one, and how it takes a hit.</summary>
        private static void Deform(BodyPose pose, in BodyState state, int kind)
        {
            // Every few seconds the head jerks aside.
            float moment = state.Time * 0.45f + state.Variant * 0.37f;
            float jerk = Math.Max(0f, 1f - Math.Abs(moment - (float)Math.Floor(moment) - 0.1f) * 14f) * (state.Variant % 2 == 0 ? 1f : -1f);
            switch (kind)
            {
                case 1:
                    // Hunched, and the head looks up from below.
                    Add(Bone.Head, -24f, 0f, -6f);
                    break;
                case 2:
                    // Stiff, with a broken neck.
                    Add(Bone.Head, 6f, 0f, 24f);
                    break;
                case 3:
                    // One shoulder hangs, and the arm on that side does nothing any more.
                    Add(Bone.Chest, 0f, 8f, 13f);
                    Add(Bone.Head, 0f, -6f, -26f);
                    if (state.Arms != ArmPose.Raise && state.Arms != ArmPose.Slam)
                    {
                        pose.Set(Bone.ArmL, 12f, 0f, -13f);
                        pose.Set(Bone.ForearmL, -8f);
                    }

                    break;
            }

            Add(Bone.Head, jerk * 9f, jerk * 38f, jerk * 14f);
            Add(Bone.Chest, state.Flinch * -24f, state.Flinch * (state.Variant % 2 == 0 ? 20f : -20f), 0f);
            Add(Bone.Head, state.Flinch * -30f, 0f, 0f);

            void Add(Bone bone, float x, float y, float z)
            {
                int at = (int)bone * 3;
                pose.Angles[at] += x;
                pose.Angles[at + 1] += y;
                pose.Angles[at + 2] += z;
            }
        }

        /// <summary>A strike with a melee weapon. The time goes from 0 to 1.</summary>
        private static void Strike(BodyPose pose, in BodyState state, float beat, float stride, float lean)
        {
            float t = Math.Max(0f, Math.Min(1f, state.Swing));
            MeleeStyle style = state.Style;
            bool isTwoHanded = style == MeleeStyle.Bat;
            if (style == MeleeStyle.Fist)
            {
                Punch(pose, state, t, lean);
                return;
            }

            if (state.Move == MeleeMove.Strong)
            {
                // Far back for as long as the wind-up lasts, then all at once.
                float back = Smooth(t / (StrongWindup * 0.8f)), hit = Smooth((t - StrongWindup) / 0.13f);
                if (state.Style == MeleeStyle.Knife)
                {
                    pose.Set(Bone.Chest, lean - 6f * back + 38f * hit, 38f * back - 74f * hit);
                    Hold(0.2f + 0.16f * back - 0.34f * hit, 1.18f + 0.04f * hit, 0.2f - 0.3f * back + 0.84f * hit, 0f, -6f * hit);
                    return;
                }

                pose.Set(Bone.Chest, lean - 18f * back + 60f * hit, 10f * back - 14f * hit);
                pose.Set(Bone.Head, -lean + 10f * back - 26f * hit);
                Hold(0.12f - 0.08f * hit, 1.2f + 0.66f * back - 0.92f * hit, 0.3f - 0.28f * back + 0.56f * hit, -30f - 88f * back + 160f * hit, 0f);
                return;
            }

            float s = Smooth(t * 1.15f);
            bool isSecond = state.Move == MeleeMove.Second;
            switch (state.Style)
            {
                case MeleeStyle.Knife when !isSecond:
                    // A quick thrust and back.
                    float reach = Sin(180f * Math.Min(1f, t * 1.2f));
                    pose.Set(Bone.Chest, lean + 12f * reach, 16f - 44f * reach);
                    Hold(0.2f - 0.15f * reach, 1.17f + 0.12f * reach, 0.18f + 0.5f * reach, 0f, -6f * reach);
                    return;
                case MeleeStyle.Knife:
                    Sweep(56f, -48f, 1.5f, 1.08f, 0.46f, -24f, 34f, 30f);
                    return;
                case MeleeStyle.Blade when !isSecond:
                    // From above the right shoulder down to the left hip.
                    Sweep(58f, -52f, 1.74f, 0.96f, 0.5f, -62f, 48f, 34f);
                    return;
                case MeleeStyle.Blade:
                    // Back again with the other side of the blade.
                    Sweep(-64f, 62f, 1.12f, 1.42f, 0.48f, 14f, -12f, -36f);
                    return;
                default:
                    // The whole body turns with a bat.
                    if (isSecond) Sweep(-82f, 84f, 1.3f, 1.36f, 0.4f, -6f, -6f, -48f);
                    else Sweep(96f, -80f, 1.46f, 1.2f, 0.4f, -10f, 2f, 52f);
                    return;
            }

            void Sweep(float from, float to, float high, float low, float radius, float pitchFrom, float pitchTo, float twist)
            {
                float angle = from + (to - from) * s;
                // The edge hangs down at rest. The wrist turns it to the side that it goes to.
                if (style != MeleeStyle.Knife) pose.WeaponRoll = (to < from ? -EdgeTurn : EdgeTurn) * Smooth(t * 8f) * (1f - Smooth((t - 0.86f) / 0.14f));
                pose.Set(Bone.Chest, lean + 10f * s, twist * (1f - 2f * s));
                Hold(Sin(angle) * radius, high + (low - high) * s, Cos(angle) * radius, pitchFrom + (pitchTo - pitchFrom) * s, angle);
            }

            void Hold(float x, float y, float z, float pitch, float yaw)
            {
                HoldInRight(pose, x, y, z, pitch, yaw);
                // The second hand sits below the first one on the handle.
                if (isTwoHanded) PutHand(pose, false, x - Sin(yaw) * 0.1f - 0.03f, y - 0.02f, z - Cos(yaw) * 0.1f, 20f);
                else FreeHand(pose, beat, stride, lean);
            }
        }

        /// <summary>The right fist, then the left one, and a strong one from far behind. The other fist stays at the chin.</summary>
        private static void Punch(BodyPose pose, in BodyState state, float t, float lean)
        {
            if (state.Move == MeleeMove.Strong)
            {
                float back = Smooth(t / (StrongWindup * 0.8f)), hit = Smooth((t - StrongWindup) / 0.13f), rest = Smooth((t - 0.82f) / 0.18f);
                pose.Set(Bone.Chest, lean - 6f * back + 24f * hit * (1f - rest), 46f * back - 88f * hit + 42f * rest);
                pose.Set(Bone.Head, 2f, -34f * back + 66f * hit - 32f * rest, 0f);
                (float, float, float) fist = Go((0.14f, 1.36f, 0.26f), back, 0f, 1f, (0.38f, 1.16f, -0.12f));
                fist = Go(fist, hit, 0f, 1f, (-0.02f, 1.5f, 0.62f));
                fist = Go(fist, rest, 0f, 1f, (0.14f, 1.36f, 0.26f));
                PutHand(pose, true, fist.Item1, fist.Item2, fist.Item3, 30f);
                PutHand(pose, false, -0.11f, 1.42f, 0.3f, 12f);
                return;
            }

            bool isLeft = state.Move == MeleeMove.Second;
            float side = isLeft ? -1f : 1f, reach = Smooth(t / 0.3f) * (1f - Smooth((t - 0.42f) / 0.5f));
            pose.Set(Bone.Chest, lean + 8f * reach, side * (14f - 48f * reach));
            pose.Set(Bone.Head, 2f, side * (-12f + 42f * reach), 0f);
            PutHand(pose, !isLeft, side * (0.12f - 0.08f * reach), 1.38f + 0.1f * reach, 0.26f + 0.4f * reach, 16f);
            PutHand(pose, isLeft, side * -0.11f, 1.42f, 0.26f, 12f);
        }

        /// <summary>Balances. The torch would light everything but the enemy now.</summary>
        private static void FreeHand(BodyPose pose, float beat, float stride, float lean)
        {
            pose.Set(Bone.ArmL, beat * stride * 0.9f - lean * 0.5f - 14f, 0f, -30f);
            pose.Set(Bone.ForearmL, -52f - stride * 0.4f);
        }

        /// <summary>From 0 up to 1 and back to 0 during a climb.</summary>
        private static float Smooth(float share)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            return share * share * (3f - 2f * share);
        }

        /// <summary>The knees give way, the body tips forward, and then it falls back.</summary>
        /// <param name="pose">To change.</param>
        /// <param name="time">From 0 to 1.</param>
        private static void Collapse(BodyPose pose, float time)
        {
            const float kneeling = 0.5f;
            // To the knees in the first part, and from there back onto the ground.
            float down = Math.Min(1f, time / kneeling);
            float back = Math.Max(0f, (time - kneeling) / (1f - kneeling));
            down *= down;
            pose.HipsDrop = kneeling * down + (SittingDrop - kneeling) * back;
            Mix(Bone.LegL, 8f, -86f, -9f);
            Mix(Bone.ShinL, 92f, 12f, 0f);
            Mix(Bone.LegR, -4f, -112f, 9f);
            Mix(Bone.ShinR, 100f, 74f, 0f);
            pose.Set(Bone.Chest, 34f * down * (1f - back) - 24f * back, 12f * down * (1f - back));
            pose.Set(Bone.Head, 26f * down * (1f - back));

            void Mix(Bone bone, float knees, float ground, float side) => pose.Set(bone, knees * down * (1f - back) + ground * back, 0f, side * back);
        }

        /// <summary>On the ground with the legs ahead. One foot pushes to crawl backward.</summary>
        private static void Sit(BodyPose pose, in BodyState state)
        {
            if (state.Collapse > 0f)
            {
                Collapse(pose, 1f - state.Collapse);
                return;
            }

            float push = Wave(state.Phase) * Math.Min(1f, state.Speed * 3f);
            pose.Set(Bone.LegL, -86f, 0f, -9f);
            pose.Set(Bone.ShinL, 12f + push * 10f);
            pose.Set(Bone.LegR, -112f - push * 9f, 0f, 9f);
            pose.Set(Bone.ShinR, 74f + push * 26f);
            pose.HipsDrop = SittingDrop;
        }

        /// <summary>One knee up and the other leg behind, not walking in the air.</summary>
        private static void Jump(BodyPose pose)
        {
            pose.Set(Bone.LegL, -62f, 0f, -4f);
            pose.Set(Bone.ShinL, 78f);
            pose.Set(Bone.LegR, 4f, 0f, 5f);
            pose.Set(Bone.ShinR, 58f);
            pose.HipsDrop = 0f;
        }

        /// <summary>The knees give way for a moment.</summary>
        private static void Land(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            float left = PlaceLeg(pose, Bone.LegL, Bone.ShinL, state.Landing, -50f, 82f, -6f, 0f, thigh, shin);
            float right = PlaceLeg(pose, Bone.LegR, Bone.ShinR, state.Landing, -38f, 78f, 6f, 0f, thigh, shin);
            pose.HipsDrop = thigh + shin - Math.Max(left, right);
        }

        /// <summary>Blends a step into a fixed place. Returns how far below the hip the foot is there.</summary>
        private static float PlaceLeg(BodyPose pose, Bone upper, Bone lower, float share, float swing, float knee,
            float outward, float turn, float thigh, float shin)
        {
            int leg = (int)upper * 3;
            pose.Angles[leg + 1] += (turn - pose.Angles[leg + 1]) * share;
            pose.Angles[leg] += (swing - pose.Angles[leg]) * share;
            pose.Angles[leg + 2] += (outward - pose.Angles[leg + 2]) * share;
            int joint = (int)lower * 3;
            pose.Angles[joint] += (knee - pose.Angles[joint]) * share;
            return (thigh * Cos(pose.Angles[leg]) + shin * Cos(pose.Angles[leg] + pose.Angles[joint])) * Cos(pose.Angles[leg + 2]);
        }

        /// <summary>
        /// Turns the shoulder and elbow so that the hand gets to a place, or as close as the arm reaches. The
        /// place is in metres from the ground below the figure, as if it stood upright and looked along z.
        /// The elbow points down, and this many degrees further out to its side.
        /// </summary>
        private static void PutHand(BodyPose pose, bool isRight, float x, float y, float z, float elbow = 0f, bool isSoft = false)
        {
            // Into the space of the chest, which leans and turns.
            int chest = (int)Bone.Chest * 3;
            (x, y, z) = TurnBack(x, y - ChestHeight, z, pose.Angles[chest], pose.Angles[chest + 1], pose.Angles[chest + 2]);
            x -= isRight ? ShoulderSide : -ShoulderSide;
            y -= ShoulderHeight - ChestHeight;

            float reach = (float)Math.Sqrt(x * x + y * y + z * z);
            // An elbow snaps when it gets straight at full speed, so a soft arm never gets quite straight.
            const float soft = 0.42f, rest = UpperArm + Forearm - 0.01f - soft;
            if (isSoft && reach > soft) reach = soft + rest * (1f - (float)Math.Exp((soft - reach) / rest));
            reach = Math.Max(0.12f, Math.Min(UpperArm + Forearm - 0.005f, reach));
            // The law of cosines gives the bend of the elbow.
            float bend = 180f - Degrees(Math.Acos(Clamp(
                (UpperArm * UpperArm + Forearm * Forearm - reach * reach) / (2f * UpperArm * Forearm))));
            float ahead = Degrees(Math.Atan2(Forearm * Sin(bend), UpperArm + Forearm * Cos(bend)));
            float wanted = Degrees(Math.Atan2(Math.Sqrt(x * x + z * z), -y));
            SetArm(pose, isRight ? Bone.ArmR : Bone.ArmL, ahead - wanted, Degrees(Math.Atan2(x, z)), x, y, z,
                isRight ? elbow : -elbow);
            pose.Set(isRight ? Bone.ForearmR : Bone.ForearmL, -bend);
        }

        /// <summary>
        /// Turns the arm to x and y degrees, and then around the line from the shoulder to the hand, which
        /// only moves the elbow.
        /// </summary>
        private static void SetArm(BodyPose pose, Bone arm, float pitch, float yaw, float x, float y, float z, float around)
        {
            float length = (float)Math.Sqrt(x * x + y * y + z * z);
            if (around == 0f || length < 0.001f)
            {
                pose.Set(arm, pitch, yaw);
                return;
            }

            (x, y, z) = (x / length, y / length, z / length);
            // Where the three axes of the arm point. Two are enough, but only parts of all three are needed.
            (_, float rightY, _) = Around(Cos(yaw), 0f, -Sin(yaw));
            (_, float upY, _) = Around(Sin(yaw) * Sin(pitch), Cos(pitch), Cos(yaw) * Sin(pitch));
            (float aheadX, float aheadY, float aheadZ) = Around(Sin(yaw) * Cos(pitch), -Sin(pitch), Cos(yaw) * Cos(pitch));
            pose.Set(arm, Degrees(Math.Asin(Clamp(-aheadY))), Degrees(Math.Atan2(aheadX, aheadZ)),
                Degrees(Math.Atan2(rightY, upY)));

            (float, float, float) Around(float vx, float vy, float vz)
            {
                float along = (x * vx + y * vy + z * vz) * (1f - Cos(around));
                return (vx * Cos(around) + (y * vz - z * vy) * Sin(around) + x * along,
                    vy * Cos(around) + (z * vx - x * vz) * Sin(around) + y * along,
                    vz * Cos(around) + (x * vy - y * vx) * Sin(around) + z * along);
            }
        }

        /// <summary>Undoes a turn that was made around z, then x, then y.</summary>
        private static (float, float, float) TurnBack(float x, float y, float z, float ax, float ay, float az)
        {
            (x, z) = (x * Cos(ay) - z * Sin(ay), x * Sin(ay) + z * Cos(ay));
            (y, z) = (y * Cos(ax) + z * Sin(ax), -y * Sin(ax) + z * Cos(ax));
            return (x * Cos(az) + y * Sin(az), -x * Sin(az) + y * Cos(az), z);
        }

        /// <summary>The part of a reload in which the shells go in.</summary>
        private const float ShellPart = 0.8f;

        private static void HoldLongGun(BodyPose pose, float x, float y, float z, float pitch, float yaw)
        {
            pose.WeaponPitch = pitch;
            pose.WeaponYaw = yaw;
            PutHand(pose, true, x, y, z, 42f);
            PutHand(pose, false, x + Sin(yaw) * Cos(pitch) * ForeGrip, y - Sin(pitch) * ForeGrip,
                z + Cos(yaw) * Cos(pitch) * ForeGrip, 20f);
        }

        /// <summary>Something long with a handle. The left hand is so many metres further along it, or holds the torch.</summary>
        private static void HoldWithBoth(BodyPose pose, in BodyState state, float x, float y, float z, float pitch, float yaw, float along)
        {
            HoldInRight(pose, x, y, z, pitch, yaw, 20f);
            if (state.HasTorch) PutHand(pose, false, -0.17f, 1.33f, 0.38f);
            else PutHand(pose, false, x + Sin(yaw) * Cos(pitch) * along, y - Sin(pitch) * along, z + Cos(yaw) * Cos(pitch) * along, 20f);
        }

        private static void HoldInRight(BodyPose pose, float x, float y, float z, float pitch, float yaw, float elbow = 0f)
        {
            pose.WeaponPitch = pitch;
            pose.WeaponYaw = yaw;
            PutHand(pose, true, x, y, z, elbow);
        }

        /// <summary>How far a can is raised at this part of the pouring, from 0 to 1.</summary>
        public static float PourShare(float t)
        {
            const float up = 0.16f, down = 0.86f;
            float share = Math.Max(0f, Math.Min(1f, Math.Min(t / up, (1f - t) / (1f - down))));
            return share * share * (3f - 2f * share);
        }

        /// <summary>Whether the left hand has a magazine, a shell or cartridges in it at this part of a reload.</summary>
        public static bool HoldsAmmo(ReloadStyle style, float t)
        {
            switch (style)
            {
                case ReloadStyle.Shells:
                    float cycle = t / ShellPart * 4f;
                    cycle -= (float)Math.Floor(cycle);
                    return t < ShellPart && cycle > 0.42f && cycle < 0.92f;
                case ReloadStyle.Bolt: return t > 0.33f && t < 0.5f || t > 0.62f && t < 0.78f;
                default: return t > 0.1f && t < 0.64f;
            }
        }

        /// <summary>The left hand between the belt and the gun, whose grip is at x, y and z.</summary>
        /// <param name="feed">From the grip forward to where ammunition goes in.</param>
        /// <param name="front">From the grip forward to where the hand pumps or pulls.</param>
        private static void MoveReloadHand(BodyPose pose, in BodyState state, float x, float y, float z, float feed, float front)
        {
            float t = state.Reload;
            (float, float, float) belt = (-0.36f, 0.92f, 0.02f);
            (float, float, float) Below(float ahead) => OnGun(ahead, -0.09f);
            (float, float, float) Above(float ahead) => OnGun(ahead, 0.09f);
            (float, float, float) hand = Below(feed);
            switch (state.ReloadStyle)
            {
                case ReloadStyle.Shells:
                    // Four times from the belt to the gun, in the first part.
                    const float loading = ShellPart;
                    float cycle = Math.Min(1f, t / loading) * 4f;
                    cycle -= (float)Math.Floor(Math.Min(3.999f, cycle));
                    hand = Go(hand, cycle, 0f, 0.4f, belt);
                    hand = Go(hand, cycle, 0.45f, 0.9f, Below(feed));
                    hand = Go(hand, t, loading, 0.86f, Below(front));
                    hand = Go(hand, t, 0.86f, 0.92f, Below(front - 0.14f));
                    hand = Go(hand, t, 0.92f, 0.98f, Below(front));
                    break;

                case ReloadStyle.Bolt:
                    hand = Go(Above(feed), t, 0f, 0.14f, Above(feed - 0.14f));
                    hand = Go(hand, t, 0.16f, 0.32f, belt);
                    hand = Go(hand, t, 0.36f, 0.5f, Above(feed));
                    hand = Go(hand, t, 0.52f, 0.62f, belt);
                    hand = Go(hand, t, 0.66f, 0.78f, Above(feed));
                    hand = Go(hand, t, 0.8f, 0.86f, Above(feed - 0.14f));
                    hand = Go(hand, t, 0.88f, 0.96f, Above(feed));
                    break;

                default:
                    hand = Go(hand, t, 0.1f, 0.35f, belt);
                    hand = Go(hand, t, 0.42f, 0.64f, Below(feed));
                    hand = Go(hand, t, 0.7f, 0.8f, Above(front));
                    hand = Go(hand, t, 0.82f, 0.9f, Above(front - 0.1f));
                    hand = Go(hand, t, 0.92f, 0.98f, Above(front));
                    break;
            }

            PutHand(pose, false, hand.Item1, hand.Item2, hand.Item3, 25f);

            (float, float, float) OnGun(float ahead, float up)
            {
                float pitch = pose.WeaponPitch, yaw = pose.WeaponYaw;
                float flat = Cos(pitch) * ahead + Sin(pitch) * up;
                return (x + Sin(yaw) * flat, y - Sin(pitch) * ahead + Cos(pitch) * up, z + Cos(yaw) * flat);
            }
        }

        /// <summary>The left hand pumps, or pulls the bolt and pushes it back, on a level gun with its grip at x, y and z.</summary>
        private static void NextRound(BodyPose pose, in BodyState state, float x, float y, float z)
        {
            float t = state.Cycle;
            (float, float, float) hand = (x, y, z + ForeGrip);
            if (state.ReloadStyle == ReloadStyle.Bolt)
            {
                (float, float, float) front = (x, y + 0.09f, z + 0.1f);
                hand = Go(hand, t, 0f, 0.25f, front);
                hand = Go(hand, t, 0.25f, 0.45f, (x, y + 0.09f, z - 0.04f));
                hand = Go(hand, t, 0.5f, 0.68f, front);
                hand = Go(hand, t, 0.72f, 1f, (x, y, z + ForeGrip));
            }
            else if (state.ReloadStyle == ReloadStyle.Shells)
            {
                hand.Item3 -= 0.14f * (float)Math.Sin(Math.PI * t);
            }

            PutHand(pose, false, hand.Item1, hand.Item2, hand.Item3, 20f);
        }

        /// <summary>The gun comes up a little with every step of a reload, from 0 to 1 and back.</summary>
        private static float Jolt(in BodyState state)
        {
            int steps = state.ReloadStyle == ReloadStyle.Shells ? 5 : state.ReloadStyle == ReloadStyle.Bolt ? 4 : 3;
            return Math.Abs(Wave(state.Reload * (float)Math.PI * steps));
        }

        /// <summary>From a place to the next one while the time goes from start to end, slow at both ends.</summary>
        private static (float, float, float) Go((float X, float Y, float Z) from, float time, float start, float end,
            (float X, float Y, float Z) to)
        {
            float share = Math.Max(0f, Math.Min(1f, (time - start) / (end - start)));
            share = share * share * (3f - 2f * share);
            return (from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share, from.Z + (to.Z - from.Z) * share);
        }

        /// <summary>The left hand swings along, or holds up a flashlight.</summary>
        private static void FreeLeft(BodyPose pose, in BodyState state, float beat, float stride, float lean)
        {
            if (state.HasTorch)
            {
                PutHand(pose, false, -0.15f, 1.31f, 0.36f);
                return;
            }

            pose.Set(Bone.ArmL, beat * stride * 0.9f - lean * 0.5f, 0f, -9f);
            pose.Set(Bone.ForearmL, -18f - stride * 0.8f);
        }

        private static void PoseArms(BodyPose pose, in BodyState state, float beat, float breath, float stride, float lean)
        {
            float bob = beat * stride * 0.0006f + breath * 0.004f;
            // A kick pushes back and turns the muzzle up.
            float back = state.Kick * 0.05f;
            float up = state.Kick * -11f;
            switch (state.Arms)
            {
                case ArmPose.PistolAim:
                    HoldInRight(pose, 0.05f, 1.4f + bob, 0.57f - back, up, 0f, 30f);
                    if (state.HasTorch) PutHand(pose, false, -0.07f, 1.35f + bob, 0.48f, 30f);
                    else PutHand(pose, false, 0f, 1.37f + bob, 0.55f - back, 30f);
                    break;

                case ArmPose.PistolLow:
                    HoldInRight(pose, 0.06f, 1.08f + bob, 0.36f, 34f, 0f);
                    if (state.HasTorch) PutHand(pose, false, -0.13f, 1.2f + bob, 0.36f);
                    else PutHand(pose, false, 0f, 1.05f + bob, 0.34f);
                    break;

                case ArmPose.PistolDown:
                    HoldInRight(pose, 0.1f, 1.38f + breath * 0.02f, 0.46f - back, up, 0f, 25f);
                    PutHand(pose, false, -0.36f, SittingDrop + 0.05f, -0.32f, 20f);
                    break;

                case ArmPose.PistolRun:
                    HoldInRight(pose, 0.33f, 1.38f + bob * 2f, 0.24f, -58f, 0f);
                    FreeLeft(pose, state, beat, stride, lean);
                    break;

                case ArmPose.PistolRest:
                    HoldInRight(pose, 0.29f, 0.88f + bob, 0.1f + beat * stride * 0.004f, 72f, 0f, 20f);
                    FreeLeft(pose, state, beat, stride, lean);
                    break;

                case ArmPose.PistolCrouch:
                    HoldInRight(pose, 0.3f, 0.98f + bob, 0.24f, 62f, 6f, 30f);
                    if (state.HasTorch) PutHand(pose, false, -0.15f, 1.31f, 0.36f);
                    else PutHand(pose, false, -0.27f, 0.97f + bob, 0.34f, 25f);
                    break;

                case ArmPose.LongCrouch:
                    pose.Set(Bone.Chest, lean + breath, 10f);
                    HoldLongGun(pose, 0.2f, 1.14f + bob, 0.1f, 46f, -26f);
                    break;

                case ArmPose.PistolReload:
                    pose.Set(Bone.Head, 16f, 0f, 0f);
                    float tilt = Jolt(state);
                    HoldInRight(pose, 0.11f, 1.27f + bob + tilt * 0.05f, 0.35f, -22f - tilt * 34f, -20f, 40f);
                    MoveReloadHand(pose, state, 0.11f, 1.27f + bob + tilt * 0.05f, 0.35f, 0.02f, 0.03f);
                    break;

                case ArmPose.LongReload:
                    pose.Set(Bone.Chest, lean + breath, 14f);
                    pose.Set(Bone.Head, 16f, -14f, 0f);
                    float heave = Jolt(state);
                    HoldInRight(pose, 0.17f, 1.13f + bob + heave * 0.05f, 0.1f, -8f - heave * 22f, -24f, 42f);
                    MoveReloadHand(pose, state, 0.17f, 1.13f + bob + heave * 0.05f, 0.1f, 0.12f, ForeGrip);
                    break;

                case ArmPose.Pour:
                    // The can goes up from the side, tips over, and comes down again.
                    float raised = PourShare(state.Reload);
                    pose.Set(Bone.Chest, lean + 10f * raised + breath, -6f * raised);
                    pose.Set(Bone.Head, 22f * raised, 6f * raised, 0f);
                    const float steepest = 58f, tall = 0.34f;
                    float pourTilt = steepest * raised;
                    (float, float, float) canAt = Go((0.24f, 0.72f, 0.1f), raised, 0f, 1f, (0.1f, 1.12f, 0.44f));
                    pose.WeaponPitch = pourTilt;
                    pose.WeaponYaw = 0f;
                    PutHand(pose, true, canAt.Item1, canAt.Item2 + bob, canAt.Item3, 25f);
                    // The other hand comes to its bottom, once it is up.
                    (float, float, float) other = Go((-0.24f, 0.8f, 0.05f), raised, 0.2f, 1f, (canAt.Item1 - 0.09f, canAt.Item2 - tall * Cos(pourTilt), canAt.Item3 - tall * Sin(pourTilt) + 0.04f));
                    PutHand(pose, false, other.Item1, other.Item2 + bob, other.Item3, 30f);
                    break;

                case ArmPose.Hammer:
                    float knock = Math.Abs(Wave(state.Time * 7f));
                    pose.Set(Bone.Chest, lean + 24f, -10f);
                    pose.Set(Bone.Head, 12f, 8f, 0f);
                    PutHand(pose, true, 0.14f, 0.92f + 0.24f * knock, 0.42f, 30f);
                    PutHand(pose, false, -0.14f, 0.88f, 0.44f, 20f);
                    break;

                case ArmPose.Throw:
                    // Far back over the shoulder, then forward with the whole body.
                    float wind = state.Swing < 0.36f ? state.Swing / 0.36f : 0f, let = Math.Max(0f, Math.Min(1f, (state.Swing - 0.36f) / 0.22f));
                    float twist = state.Swing < 0.36f ? 34f * wind : 34f - 62f * let;
                    pose.Set(Bone.Chest, lean - 8f * wind + 20f * let, twist);
                    pose.Set(Bone.Head, 0f, -twist * 0.7f, 0f);
                    (float, float, float) hand = Go((0.24f, 1.3f, 0.2f), state.Swing, 0f, 0.36f, (0.36f, 1.72f, -0.26f));
                    hand = Go(hand, state.Swing, 0.36f, 0.56f, (0.08f, 1.5f, 0.6f));
                    hand = Go(hand, state.Swing, 0.62f, 1f, (0.22f, 1f, 0.3f));
                    PutHand(pose, true, hand.Item1, hand.Item2, hand.Item3, 20f);
                    PutHand(pose, false, -0.2f, 1.36f - 0.3f * let, 0.42f - 0.2f * let, 15f);
                    break;

                case ArmPose.Refuel:
                    pose.Set(Bone.Chest, lean + breath, 14f);
                    pose.Set(Bone.Head, 18f, -10f, 0f);
                    HoldInRight(pose, 0.17f, 1.02f + bob, 0.1f, 0f, -24f, 30f);
                    (float, float, float) can = Go((-0.34f, 0.85f, 0.05f), state.Reload, 0f, 0.22f, (0.02f, 1.36f, 0.24f));
                    can = Go(can, state.Reload, 0.8f, 1f, (-0.34f, 0.85f, 0.05f));
                    PutHand(pose, false, can.Item1, can.Item2 + bob, can.Item3, 25f);
                    break;

                case ArmPose.LongAim:
                    // The left shoulder goes forward, and the head stays on the target.
                    pose.Set(Bone.Chest, lean + breath * 0.5f, 28f);
                    pose.Set(Bone.Head, -lean * 0.8f, -28f, 6f);
                    HoldLongGun(pose, 0.09f, 1.38f + bob, 0.2f - back, up * 0.5f, 0f);
                    if (state.Cycle > 0f) NextRound(pose, state, 0.09f, 1.38f + bob, 0.2f - back);
                    break;

                case ArmPose.LongLow:
                    pose.Set(Bone.Chest, lean + breath, 14f + beat * 4f);
                    HoldLongGun(pose, 0.15f, 1.22f + bob, 0.08f, 28f, -20f);
                    break;

                case ArmPose.LongRest:
                    pose.Set(Bone.Chest, lean + breath, 14f);
                    HoldLongGun(pose, 0.2f, 1.05f + bob, 0.04f, 12f, -40f);
                    break;

                case ArmPose.BladeRest when state.Style == MeleeStyle.Fist:
                    goto default;

                case ArmPose.BladeGuard when state.Style == MeleeStyle.Fist:
                    // Both fists in front of the chin, the left one further ahead.
                    pose.Set(Bone.Chest, lean + breath, 18f);
                    pose.Set(Bone.Head, 4f, -18f, 0f);
                    PutHand(pose, true, 0.1f, 1.4f + bob, 0.27f, 12f);
                    if (state.HasTorch) PutHand(pose, false, -0.15f, 1.36f + bob, 0.38f);
                    else PutHand(pose, false, -0.09f, 1.43f + bob, 0.4f, 12f);
                    break;

                case ArmPose.BladeRun when state.Style == MeleeStyle.Fist:
                    // Bent elbows that swing against the legs.
                    pose.Set(Bone.ArmR, -beat * stride * 1.05f - lean * 0.5f + 4f, 0f, 9f);
                    pose.Set(Bone.ForearmR, -84f - beat * 14f);
                    if (state.HasTorch) FreeLeft(pose, state, beat, stride, lean);
                    else
                    {
                        pose.Set(Bone.ArmL, beat * stride * 1.05f - lean * 0.5f + 4f, 0f, -9f);
                        pose.Set(Bone.ForearmL, -84f + beat * 14f);
                    }

                    break;

                case ArmPose.BladeSneak when state.Style == MeleeStyle.Fist:
                    // Open hands at the sides, ready to catch the body.
                    PutHand(pose, true, 0.29f, 1.02f + bob, 0.3f - beat * stride * 0.003f, 24f);
                    if (state.HasTorch) PutHand(pose, false, -0.17f, 1.33f + bob, 0.38f);
                    else PutHand(pose, false, -0.29f, 1.04f + bob, 0.32f + beat * stride * 0.003f, 24f);
                    break;

                case ArmPose.BladeRest when state.Style == MeleeStyle.Bat:
                    // Over the shoulder.
                    HoldInRight(pose, 0.23f, 1.14f + bob, 0.21f, -126f, 0f, 14f);
                    FreeLeft(pose, state, beat, stride, lean);
                    break;

                case ArmPose.BladeRest:
                    HoldInRight(pose, 0.31f, 0.9f + bob, 0.12f + beat * stride * 0.004f, 58f, 0f, 20f);
                    FreeLeft(pose, state, beat, stride, lean);
                    break;

                case ArmPose.BladeGuard when state.Style == MeleeStyle.Bat:
                    // Next to the shoulder, ready to swing, with the other hand below on the handle.
                    HoldWithBoth(pose, state, 0.2f, 1.24f + bob, 0.28f, -66f, 75f, -0.12f);
                    break;

                case ArmPose.BladeGuard:
                    HoldInRight(pose, 0.17f, 1.2f + bob, 0.4f, -48f, -8f);
                    if (state.HasTorch) PutHand(pose, false, -0.15f, 1.36f + bob, 0.38f);
                    else PutHand(pose, false, -0.16f, 1.45f + bob, 0.27f);
                    break;

                case ArmPose.BladeRun when state.Style == MeleeStyle.Bat:
                    HoldWithBoth(pose, state, 0.2f, 1.02f + bob * 2f, 0.24f, -34f, -62f, 0.32f);
                    break;

                case ArmPose.BladeRun when state.Style == MeleeStyle.Blade:
                    // Low, because it is long.
                    HoldInRight(pose, 0.38f, 1f + bob * 2f, 0.1f, 24f, 14f);
                    FreeLeft(pose, state, beat, stride, lean);
                    break;

                case ArmPose.BladeRun:
                    HoldInRight(pose, 0.44f, 1.2f + bob * 2f, 0.2f, -62f, 12f);
                    FreeLeft(pose, state, beat, stride, lean);
                    break;

                case ArmPose.BladeSneak when state.Style == MeleeStyle.Bat:
                    HoldWithBoth(pose, state, 0.2f, 1.04f + bob, 0.34f, -24f, -46f, 0.3f);
                    break;

                case ArmPose.BladeSneak:
                    bool isLong = state.Style == MeleeStyle.Blade;
                    if (isLong) HoldInRight(pose, 0.25f, 1.02f + bob, 0.34f, 8f, -10f);
                    else HoldInRight(pose, -0.02f, 1.27f + bob, 0.34f, 22f, 105f);
                    if (state.HasTorch) PutHand(pose, false, -0.17f, 1.33f + bob, 0.38f);
                    else PutHand(pose, false, -0.17f, 1.18f + bob, 0.34f);
                    break;

                case ArmPose.Swing:
                    Strike(pose, state, beat, stride, lean);
                    break;

                case ArmPose.Stab:
                    // High up for the first part, then down with the whole body.
                    float fall = Math.Max(0f, Math.Min(1f, (state.Swing - 0.22f) / 0.2f));
                    pose.Set(Bone.Chest, lean - 8f + fall * 30f, 12f - fall * 26f);
                    HoldInRight(pose, 0.27f - fall * 0.22f, 1.72f - fall * 0.55f, 0.17f + fall * 0.33f, 28f + fall * 34f, -10f);
                    PutHand(pose, false, -0.12f, 1.25f, 0.4f);
                    break;

                case ArmPose.Search:
                    float rummage = Wave(state.Time * 7f) * 0.06f;
                    pose.Set(Bone.Chest, 34f, 0f);
                    pose.Set(Bone.Head, 12f);
                    PutHand(pose, true, 0.14f, 0.86f + rummage, 0.62f - rummage);
                    PutHand(pose, false, -0.14f, 0.86f - rummage, 0.62f + rummage);
                    break;

                case ArmPose.SearchLow:
                    // One hand holds something open while the other digs.
                    float dig = Wave(state.Time * 6f);
                    pose.Set(Bone.Chest, 46f, dig * 5f);
                    pose.Set(Bone.Head, 4f, dig * -6f);
                    PutHand(pose, true, 0.1f + dig * 0.05f, 0.62f + Math.Max(0f, dig) * 0.09f, 0.66f + dig * 0.07f, 20f);
                    PutHand(pose, false, -0.2f, 0.62f, 0.6f, 25f);
                    break;

                case ArmPose.Treat:
                    float round = state.Time * 6f;
                    pose.Set(Bone.Chest, lean + 12f);
                    pose.Set(Bone.Head, 22f, -10f);
                    PutHand(pose, false, -0.08f, 1.12f, 0.36f, 45f);
                    PutHand(pose, true, 0.02f + Wave(round) * 0.05f, 1.16f + (float)Math.Cos(round) * 0.07f, 0.34f, 50f);
                    break;

                case ArmPose.Reach:
                    pose.Set(Bone.ArmL, -78f - lean + breath * 5f, 6f);
                    pose.Set(Bone.ForearmL, -12f + breath * 6f);
                    pose.Set(Bone.ArmR, -66f - lean - breath * 6f, -5f);
                    pose.Set(Bone.ForearmR, -20f);
                    break;

                case ArmPose.Raise:
                    if (state.Variant % 3 == 1)
                    {
                        // About to bite: it already holds on with both hands.
                        pose.Set(Bone.Chest, lean - 12f);
                        pose.Set(Bone.Head, -34f);
                        pose.Set(Bone.ArmL, -84f - lean, 14f);
                        pose.Set(Bone.ForearmL, -34f);
                        pose.Set(Bone.ArmR, -84f - lean, -14f);
                        pose.Set(Bone.ForearmR, -34f);
                        break;
                    }

                    if (state.Variant % 3 == 2)
                    {
                        // One claw far out.
                        pose.Set(Bone.Chest, lean, 34f);
                        pose.Set(Bone.ArmR, -72f - lean, 62f, 24f);
                        pose.Set(Bone.ForearmR, -44f);
                        pose.Set(Bone.ArmL, -58f - lean, 8f);
                        pose.Set(Bone.ForearmL, -30f);
                        break;
                    }

                    pose.Set(Bone.ArmL, -148f - lean, 10f);
                    pose.Set(Bone.ForearmL, -30f);
                    pose.Set(Bone.ArmR, -140f - lean, -10f);
                    pose.Set(Bone.ForearmR, -36f);
                    break;

                case ArmPose.Stagger:
                    pose.Set(Bone.Chest, -26f, breath * 6f, beat * 5f);
                    pose.Set(Bone.Head, -20f, 0f, 10f);
                    pose.Set(Bone.ArmL, -34f, 0f, -64f);
                    pose.Set(Bone.ForearmL, -36f);
                    pose.Set(Bone.ArmR, -20f, 0f, 58f);
                    pose.Set(Bone.ForearmR, -42f);
                    break;

                case ArmPose.Slam:
                    if (state.Variant % 3 == 1)
                    {
                        pose.Set(Bone.Chest, lean + 32f);
                        pose.Set(Bone.Head, 14f);
                        pose.Set(Bone.ArmL, -78f - lean, 18f);
                        pose.Set(Bone.ForearmL, -84f);
                        pose.Set(Bone.ArmR, -78f - lean, -18f);
                        pose.Set(Bone.ForearmR, -84f);
                        break;
                    }

                    if (state.Variant % 3 == 2)
                    {
                        pose.Set(Bone.Chest, lean + 12f, -40f);
                        pose.Set(Bone.ArmR, -80f - lean, -46f);
                        pose.Set(Bone.ForearmR, -8f);
                        pose.Set(Bone.ArmL, -20f, 0f, -26f);
                        pose.Set(Bone.ForearmL, -30f);
                        break;
                    }

                    pose.Set(Bone.Chest, lean + 22f);
                    pose.Set(Bone.ArmL, -72f - lean, 14f);
                    pose.Set(Bone.ForearmL, -4f);
                    pose.Set(Bone.ArmR, -68f - lean, -14f);
                    pose.Set(Bone.ForearmR, -4f);
                    break;

                case ArmPose.Vault:
                    float c = state.Climb;
                    (float gone, float lifted) = ClimbPath.At(c, 0f, 1f, 0f);
                    float over = Smooth(c / 0.3f) * (1f - Smooth((c - 0.62f) / 0.34f));
                    // The hands find the edge, carry the weight, and let go one after the other.
                    pose.Set(Bone.Chest, lean + 34f * over, -14f * over, 7f * over);
                    pose.Set(Bone.Head, -20f * over, 10f * over, 0f);
                    float rise = state.ClimbRise > 0f ? state.ClimbRise : 1f;
                    float edge = rise * (1f - lifted) + pose.HipsDrop + 0.05f, ahead = Math.Max(0.05f, (0.5f - gone) * 1.15f);
                    float take = Smooth(c / 0.16f);
                    Grip(pose, true, 0.2f, edge, ahead, take * (1f - Smooth((c - 0.56f) / 0.24f)));
                    Grip(pose, false, -0.24f, edge, ahead, take * (1f - Smooth((c - 0.44f) / 0.24f)));
                    break;

                case ArmPose.Climb:
                    // The hands hold the edge while the body comes up to it, and then push it onto the top.
                    (float near, float up01) = ClimbPath.At(state.Climb, 0f, 1f, 1f);
                    float bent = Smooth((state.Climb - 0.3f) / 0.3f) * (1f - Smooth((state.Climb - 0.72f) / 0.26f));
                    pose.Set(Bone.Chest, lean + 44f * bent, 6f * Wave(state.Climb * 9f) * (1f - state.Climb));
                    pose.Set(Bone.Head, -30f * Smooth(state.Climb / 0.16f) * (1f - Smooth((state.Climb - 0.3f) / 0.3f)) - 18f * bent);
                    float wall = state.ClimbRise > 0f ? state.ClimbRise : 1.5f;
                    float top = wall * (1f - up01) + pose.HipsDrop + 0.04f, away = Math.Max(0.1f, 0.42f - 0.5f * near);
                    float hold = Smooth(state.Climb / 0.22f);
                    Grip(pose, true, 0.24f, top, away, hold * (1f - Smooth((state.Climb - 0.7f) / 0.22f)));
                    Grip(pose, false, -0.24f, top, away, hold * (1f - Smooth((state.Climb - 0.64f) / 0.22f)));
                    break;

                case ArmPose.Guard:
                    // Out for a push, and back when a blow lands on it.
                    float thrust = Sin(state.Swing * 180f) * (state.Move == MeleeMove.Shove ? 1f : state.Move == MeleeMove.Block ? -0.45f : 0f);
                    pose.Set(Bone.Chest, lean + 5f + 15f * thrust + breath, 6f);
                    pose.Set(Bone.Head, -4f - 8f * thrust, -6f, 0f);
                    HoldInRight(pose, 0.23f, 1.36f + bob, 0.34f + 0.2f * thrust, -16f, -80f, 26f);
                    PutHand(pose, false, -0.21f, 1.42f + bob, 0.35f + 0.2f * thrust, 26f);
                    break;

                case ArmPose.Stumble:
                    float shaken = Sin(Math.Min(1f, state.Reload) * 180f), wobble = Wave(state.Reload * 11f) * (1f - state.Reload);
                    pose.Set(Bone.Chest, lean * (1f - shaken) - 21f * shaken, 9f * wobble, 11f * wobble);
                    pose.Set(Bone.Head, 17f * shaken, 0f, -9f * wobble);
                    pose.Set(Bone.ArmL, -38f * shaken, 0f, -13f - 47f * shaken - 9f * wobble);
                    pose.Set(Bone.ForearmL, -14f - 34f * shaken);
                    pose.Set(Bone.ArmR, -24f * shaken, 0f, 13f + 39f * shaken - 9f * wobble);
                    pose.Set(Bone.ForearmR, -14f - 46f * shaken);
                    break;

                case ArmPose.Tumble:
                    // The feet leave the ground, and the arms look for something to hold on to.
                    pose.HipsDrop = 0f;
                    pose.Set(Bone.Hips, 0f);
                    pose.Set(Bone.Chest, 12f);
                    pose.Set(Bone.Head, -26f, 8f, 0f);
                    pose.Set(Bone.ArmL, -96f, 0f, -34f);
                    pose.Set(Bone.ForearmL, -24f);
                    pose.Set(Bone.ArmR, -74f, 0f, 46f);
                    pose.Set(Bone.ForearmR, -38f);
                    pose.Set(Bone.LegL, -42f, 0f, -7f);
                    pose.Set(Bone.ShinL, 46f);
                    pose.Set(Bone.LegR, -18f, 0f, 9f);
                    pose.Set(Bone.ShinR, 28f);
                    break;

                case ArmPose.Dive:
                    float flies = Smooth(state.Climb / 0.2f), lands = Smooth((state.Climb - 0.44f) / 0.1f);
                    pose.Set(Bone.Chest, lean * (1f - flies) + 24f * flies * (1f - lands), 0f, 6f * Wave(state.Climb * 20f) * flies * (1f - lands));
                    pose.Set(Bone.Head, -30f * flies, 10f * flies, 0f);
                    pose.Set(Bone.ArmL, -70f - 88f * flies + 14f * lands, 0f, -10f - 20f * lands);
                    pose.Set(Bone.ForearmL, -16f - 40f * lands);
                    pose.Set(Bone.ArmR, -60f - 92f * flies + 10f * lands, 0f, 12f + 16f * lands);
                    pose.Set(Bone.ForearmR, -22f - 30f * lands);
                    break;

                case ArmPose.Ladder:
                    // One hand holds on while the other one reaches for the next rung.
                    float rungs = OnLadder(state.Climb), pulls = Wave(LadderPhase(state.Climb)) * rungs;
                    pose.Set(Bone.Chest, lean + 4f + 22f * Smooth((state.Climb - 0.74f) / 0.14f) * (1f - Smooth((state.Climb - 0.88f) / 0.12f)), 7f * pulls, 5f * pulls);
                    pose.Set(Bone.Head, -22f * rungs, 0f, 0f);
                    float middle = 1.5f + pose.HipsDrop;
                    Grip(pose, true, 0.2f, middle + 0.2f * pulls, 0.42f, rungs, 8f);
                    Grip(pose, false, -0.2f, middle - 0.2f * pulls, 0.42f, rungs, 8f);
                    break;

                case ArmPose.Eat:
                {
                    float ready = Busy(state.Reload), bite = state.Reload * 3f;
                    bite -= (float)Math.Floor(Math.Min(2.999f, bite));
                    // Down into the can, up to the mouth, and a moment to chew.
                    float bitten = Smooth((bite - 0.25f) / 0.25f) * (1f - Smooth((bite - 0.68f) / 0.3f));
                    pose.Set(Bone.Chest, lean + 5f * ready + breath, 0f);
                    pose.Set(Bone.Head, (18f - 12f * bitten + 2.5f * Wave(state.Time * 13f) * (1f - bitten)) * ready);
                    (float, float, float) spoon = Go((0.02f, 1.27f, 0.3f), bitten, 0f, 1f, (0.03f, 1.53f, 0.23f));
                    Grip(pose, false, -0.07f, 1.17f + bob, 0.31f, ready, 20f);
                    Grip(pose, true, spoon.Item1, spoon.Item2 + bob, spoon.Item3, ready, 30f);
                    break;
                }

                case ArmPose.Drink:
                {
                    float ready = Busy(state.Reload), raised2 = Smooth((state.Reload - 0.26f) / 0.18f) * (1f - Smooth((state.Reload - 0.74f) / 0.16f));
                    float cap = Smooth(state.Reload / 0.1f) * (1f - Smooth((state.Reload - 0.2f) / 0.12f));
                    pose.Set(Bone.Chest, lean - 5f * raised2 + breath, 0f);
                    pose.Set(Bone.Head, (10f * (1f - raised2) - 24f * raised2) * ready);
                    (float, float, float) bottle = Go((0.05f, 1.18f, 0.3f), raised2, 0f, 1f, (0.05f, 1.6f, 0.29f));
                    float gulp = Wave(state.Time * 9f) * 0.008f * raised2;
                    pose.WeaponPitch = -104f * raised2;
                    pose.WeaponYaw = 0f;
                    Grip(pose, true, bottle.Item1, bottle.Item2 + bob + gulp, bottle.Item3, ready, 30f);
                    // The other hand turns the cap.
                    Grip(pose, false, 0f + 0.02f * Wave(state.Time * 11f), 1.34f + bob, 0.3f, cap, 20f);
                    break;
                }

                case ArmPose.Swallow:
                {
                    float ready = Busy(state.Reload), shake = 1f - Smooth((state.Reload - 0.34f) / 0.1f);
                    float toMouth = Smooth((state.Reload - 0.38f) / 0.16f) * (1f - Smooth((state.Reload - 0.72f) / 0.16f));
                    float thrownBack = Smooth((state.Reload - 0.5f) / 0.1f) * (1f - Smooth((state.Reload - 0.74f) / 0.14f));
                    pose.Set(Bone.Chest, lean - 4f * thrownBack + breath, 0f);
                    pose.Set(Bone.Head, (16f * (1f - thrownBack) - 30f * thrownBack) * ready);
                    pose.WeaponPitch = 0f;
                    pose.WeaponYaw = 0f;
                    // It tips to the left, over the open hand.
                    pose.WeaponRoll = 112f * shake * ready;
                    Grip(pose, true, 0.1f, 1.33f - 0.14f * (1f - shake) + bob + 0.012f * Wave(state.Time * 26f) * shake, 0.31f, ready, 30f);
                    (float, float, float) palm = Go((-0.03f, 1.19f, 0.31f), toMouth, 0f, 1f, (-0.01f, 1.55f, 0.22f));
                    Grip(pose, false, palm.Item1, palm.Item2 + bob, palm.Item3, ready, 24f);
                    break;
                }

                case ArmPose.Disinfect:
                {
                    float ready = Busy(state.Reload), pours = Smooth((state.Reload - 0.14f) / 0.12f) * (1f - Smooth((state.Reload - 0.56f) / 0.1f)), wipes = Smooth((state.Reload - 0.6f) / 0.1f);
                    pose.Set(Bone.Chest, lean + 9f * ready + breath, 6f * ready);
                    // It burns.
                    pose.Set(Bone.Head, (22f + 3f * Wave(state.Time * 17f) * pours) * ready, -10f * ready, 0f);
                    pose.WeaponPitch = 0f;
                    pose.WeaponYaw = 0f;
                    pose.WeaponRoll = 118f * pours;
                    Grip(pose, false, -0.05f, 1.12f + 0.006f * Wave(state.Time * 17f) * pours, 0.36f, ready, 45f);
                    float along = Wave(state.Time * 7f) * 0.06f * wipes;
                    Grip(pose, true, 0.1f - 0.08f * wipes + along, 1.34f - 0.15f * wipes + bob, 0.33f, ready, 40f);
                    break;
                }

                case ArmPose.Free:
                    // It pulls the jaws apart. They slip twice before they give way.
                    float r = state.Reload, sits = SitShare(r);
                    float pull = TrapOpen(r), strain = sits * (1f - Smooth((r - 0.77f) / 0.06f));
                    pose.Set(Bone.Chest, lean + (26f - 16f * pull) * sits + Wave(state.Time * 21f) * 1.3f * strain, 5f * Wave(state.Time * 2.3f) * strain);
                    pose.Set(Bone.Head, (14f - 30f * pull) * sits, 0f, 0f);
                    float floor = pose.HipsDrop + 0.17f;
                    Grip(pose, true, 0.07f + 0.12f * pull, floor + 0.07f * pull, 0.56f, sits, 46f);
                    Grip(pose, false, -0.13f - 0.12f * pull, floor + 0.07f * pull, 0.56f, sits, 46f);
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

        // Time, thigh, knee, and how far out to its side. The left leg goes first.
        private static readonly float[][] VaultLeft =
        {
            new[] { 0f, 0f, 3f, 0f }, new[] { 0.12f, -20f, 38f, 0f }, new[] { 0.34f, -104f, 92f, 4f }, new[] { 0.5f, -72f, 34f, 4f },
            new[] { 0.68f, -34f, 26f, 2f }, new[] { 0.86f, -30f, 44f, 0f }, new[] { 1f, 0f, 3f, 0f }
        };

        private static readonly float[][] VaultRight =
        {
            new[] { 0f, 0f, 3f, 0f }, new[] { 0.12f, -16f, 36f, 0f }, new[] { 0.3f, 14f, 20f, 2f }, new[] { 0.48f, 22f, 62f, 8f },
            new[] { 0.64f, -46f, 112f, 30f }, new[] { 0.78f, -64f, 78f, 12f }, new[] { 0.9f, -30f, 44f, 2f }, new[] { 1f, 0f, 3f, 0f }
        };

        private static readonly float[][] ClimbLeft =
        {
            new[] { 0f, 0f, 3f, 0f }, new[] { 0.12f, -32f, 62f, 0f }, new[] { 0.28f, -58f, 84f, 4f }, new[] { 0.44f, -14f, 34f, 2f },
            new[] { 0.62f, -106f, 104f, 8f }, new[] { 0.8f, -84f, 98f, 4f }, new[] { 1f, 0f, 3f, 0f }
        };

        private static readonly float[][] ClimbRight =
        {
            new[] { 0f, 0f, 3f, 0f }, new[] { 0.12f, -28f, 58f, 0f }, new[] { 0.26f, -6f, 18f, 2f }, new[] { 0.44f, -62f, 88f, 4f },
            new[] { 0.6f, -18f, 46f, 4f }, new[] { 0.78f, -58f, 96f, 4f }, new[] { 1f, 0f, 3f, 0f }
        };

        /// <summary>A hand that reaches for something, or lets go of it.</summary>
        /// <param name="share">0 leaves the hand next to the leg, and 1 is there.</param>
        private static void Grip(BodyPose pose, bool isRight, float x, float y, float z, float share, float elbow = 22f)
        {
            (float handX, float handY, float handZ) = Go((isRight ? 0.28f : -0.28f, 0.9f, 0.08f), share, 0f, 1f, (x, y, z));
            // In an arc in front of the body.
            PutHand(pose, isRight, handX, handY, handZ + 0.8f * share * (1f - share), elbow, true);
        }

        /// <summary>Takes something out, and puts it away at the end.</summary>
        private static float Busy(float share) => Smooth(share / 0.13f) * (1f - Smooth((share - 0.87f) / 0.13f));

        /// <summary>1 while hands and feet are on the rungs.</summary>
        private static float OnLadder(float share) => Smooth(share / 0.17f) * (1f - Smooth((share - 0.8f) / 0.2f));

        private static float LadderPhase(float share) => share * 26f;

        /// <summary>From standing at 0 to sitting on the ground at 1, while a leg is freed from a trap.</summary>
        private static float SitShare(float share) => Smooth(share / 0.14f) * (1f - Smooth((share - 0.82f) / 0.18f));

        /// <summary>How far apart somebody has pulled the jaws of a trap, from 0 to 1. They slip out of the hands twice.</summary>
        public static float TrapOpen(float share)
        {
            float first = Smooth((share - 0.2f) / 0.14f) * (1f - Smooth((share - 0.35f) / 0.04f)) * 0.45f;
            float second = Smooth((share - 0.44f) / 0.14f) * (1f - Smooth((share - 0.6f) / 0.04f)) * 0.7f;
            return first + second + Smooth((share - 0.64f) / 0.13f);
        }

        /// <summary>On the ground with both knees up. The left foot is in the jaws until they are open.</summary>
        private static void SitInTrap(BodyPose pose, in BodyState state, float thigh, float shin)
        {
            float share = SitShare(state.Reload), free = Smooth((state.Reload - 0.76f) / 0.07f);
            float left = PlaceLeg(pose, Bone.LegL, Bone.ShinL, share, -112f - 18f * free, 68f + 34f * free, -3f, 0f, thigh, shin);
            float right = PlaceLeg(pose, Bone.LegR, Bone.ShinR, share, -128f, 104f, 20f, 0f, thigh, shin);
            pose.HipsDrop = thigh + shin - Math.Max(left, right);
        }

        /// <summary>Knees at the tank and feet on the pegs.</summary>
        private static void Ride(BodyPose pose, in BodyState state, float breath)
        {
            bool isDriver = state.Arms == ArmPose.Ride;
            // From the hips of somebody standing down to the seat.
            pose.HipsDrop = isDriver ? 0.11f : 0.07f;
            pose.Set(Bone.Hips, 0f);
            pose.Set(Bone.Chest, isDriver ? 24f + breath : 10f + breath);
            pose.Set(Bone.Head, isDriver ? -18f : -4f);
            foreach (float side in new[] { -1f, 1f })
            {
                bool isLeft = side < 0f;
                pose.Set(isLeft ? Bone.LegL : Bone.LegR, -58f, side * 9f, side * 13f);
                pose.Set(isLeft ? Bone.ShinL : Bone.ShinR, 82f);
                if (isDriver) PutHand(pose, !isLeft, side * 0.31f, 1.13f, 0.56f, 28f);
                else PutHand(pose, !isLeft, side * 0.17f, 1.12f, 0.36f, 24f);
            }
        }

        /// <summary>Pulls itself forward with its arms, and the head looks up at its prey.</summary>
        private static void Crawl(BodyPose pose, in BodyState state, float beat)
        {
            float moving = Math.Min(1f, state.Speed * 4f);
            bool isRaised = state.Arms == ArmPose.Raise, isStriking = state.Arms == ArmPose.Slam;
            pose.HipsDrop = 0.76f;
            pose.Set(Bone.Hips, 80f, beat * 9f * moving, 0f);
            pose.Set(Bone.Chest, isRaised ? -40f : isStriking ? -8f : -24f, 0f, beat * 12f * moving);
            pose.Set(Bone.Head, isRaised ? -46f : -38f, beat * -10f, 0f);
            float left = isRaised ? -172f : isStriking ? -118f : -138f - beat * 30f * moving;
            float right = isRaised ? -166f : isStriking ? -112f : -138f + beat * 30f * moving;
            pose.Set(Bone.ArmL, left, 0f, -12f);
            pose.Set(Bone.ForearmL, isStriking ? -8f : -34f + beat * 22f * moving);
            pose.Set(Bone.ArmR, right, 0f, 12f);
            pose.Set(Bone.ForearmR, isStriking ? -8f : -34f - beat * 22f * moving);
            pose.Set(Bone.LegL, 6f - beat * 5f * moving, 0f, -9f);
            pose.Set(Bone.ShinL, 9f);
            pose.Set(Bone.LegR, 6f + beat * 5f * moving, 0f, 9f);
            pose.Set(Bone.ShinR, 9f);
        }

        /// <summary>The knees hit the ground first, then the body falls, and the face stops it.</summary>
        private static void DieForward(BodyPose pose, in BodyState state)
        {
            const float kneeling = 0.42f;
            // A crawling one is down already.
            float time = state.IsCrawling ? kneeling + (1f - kneeling) * state.Dying : state.Dying;
            float knees = Smooth(time / (kneeling * 0.8f));
            float fall = Math.Max(0f, Math.Min(1f, (time - kneeling) / 0.38f));
            // Like a tree: slowly at first.
            fall *= fall;
            // The head bounces once.
            float bounce = Sin(180f * Math.Max(0f, Math.Min(1f, (time - kneeling - 0.38f) / 0.16f)));
            float upright = knees * (1f - fall);
            float side = state.Variant % 2 == 0 ? 1f : -1f;
            pose.HipsDrop = 0.45f * upright + 0.79f * fall;
            pose.Set(Bone.Hips, 87f * fall, side * 10f * fall, 0f);
            pose.Set(Bone.Chest, 20f * upright + 2f * fall, side * 9f * upright, side * 7f * fall);
            pose.Set(Bone.Head, 32f * upright - 14f * bounce, side * 48f * fall * fall, 0f);
            // Nothing holds the arms any more.
            pose.Set(Bone.ArmL, -16f * upright + (side > 0f ? 10f : -128f) * fall, 0f, -10f * upright - 26f * fall);
            pose.Set(Bone.ForearmL, -10f * upright - (side > 0f ? 14f : 48f) * fall);
            pose.Set(Bone.ArmR, -10f * upright + (side > 0f ? -136f : 14f) * fall, 0f, 10f * upright + 24f * fall);
            pose.Set(Bone.ForearmR, -14f * upright - (side > 0f ? 52f : 18f) * fall);
            pose.Set(Bone.LegL, -4f * upright + 4f * fall, 0f, -6f * knees - 6f * fall);
            pose.Set(Bone.ShinL, 94f * upright + 4f * fall);
            pose.Set(Bone.LegR, 6f * upright + 2f * fall, 0f, 6f * knees + 8f * fall);
            pose.Set(Bone.ShinR, 86f * upright + 16f * fall);
        }

        private static void PoseDead(BodyPose pose)
        {
            pose.HipsDrop = 0f;
            pose.Set(Bone.Hips, 0f);
            pose.Set(Bone.Chest, 0f, 6f, 5f);
            pose.Set(Bone.Head, 0f, 32f, 0f);
            pose.Set(Bone.ArmL, 0f, 0f, -34f);
            pose.Set(Bone.ForearmL, 0f, 0f, -20f);
            pose.Set(Bone.ArmR, 0f, 0f, 22f);
            pose.Set(Bone.ForearmR, 0f, 0f, 30f);
            pose.Set(Bone.LegL, 0f, 0f, -12f);
            pose.Set(Bone.ShinL, 0f);
            pose.Set(Bone.LegR, 0f, 0f, 16f);
            pose.Set(Bone.ShinR, 0f, 0f, -26f);
        }

        /// <summary>Straight, with the hands on the belly, which goes up and down.</summary>
        private static void PoseAsleep(BodyPose pose, float breath)
        {
            pose.HipsDrop = 0f;
            pose.Set(Bone.Hips, 0f);
            pose.Set(Bone.Chest, breath * 1.5f);
            pose.Set(Bone.Head, 8f, 14f, 0f);
            PutHand(pose, true, 0.04f, 1.1f, 0.19f + breath * 0.008f, 50f);
            PutHand(pose, false, -0.05f, 1.16f, 0.19f + breath * 0.008f, 50f);
            pose.Set(Bone.LegL, 0f, 0f, -3f);
            pose.Set(Bone.ShinL, 0f);
            pose.Set(Bone.LegR, -4f, 0f, 4f);
            pose.Set(Bone.ShinR, 8f);
        }

        private static float Degrees(double radians) => (float)(radians * 180.0 / Math.PI);

        private static double Clamp(double cosine) => Math.Max(-1.0, Math.Min(1.0, cosine));

        private static float Wave(float angle) => (float)Math.Sin(angle);

        private static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180.0);

        private static float Cos(float degrees) => (float)Math.Cos(degrees * Math.PI / 180.0);
    }
}

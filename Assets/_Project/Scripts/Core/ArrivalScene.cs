using System;
using ProjectZ.TownPlan;

namespace ProjectZ.Core
{
    /// <summary>One moment of the scene between the opening film and the game, in which the character gets up.</summary>
    public struct ScenePose
    {
        public BodyState State;

        /// <summary>Metres behind the place where the game begins. Below 0 it is ahead.</summary>
        public float Back;

        /// <summary>Metres above the ground.</summary>
        public float Height;

        /// <summary>Degrees that the whole body tips over: 90 lies on the belly, -90 on the back.</summary>
        public float Pitch;
    }

    /// <summary>
    /// Out of the plane on the belly, on the back at the beach, or out of a laboratory that blows up. Only the
    /// computer of the player shows it. For everybody else the character stands there already.
    /// </summary>
    public static class ArrivalScene
    {
        public const float Seconds = 12f;

        /// <summary>When the bunker blows up, and the metres it was left behind before.</summary>
        public const float BlastAt = 2.4f;
        public const float RunMetres = 9f;
        private const float CrawlMetres = 5f, LegLength = 0.9f;

        /// <summary>When the bird sits down and when it is scared away.</summary>
        public const float PerchAt = 3f, ScareAt = 7.2f;

        public static float Length(ArrivalKind kind) => kind == ArrivalKind.PlaneCrash ? CrawlMetres : kind == ArrivalKind.Bunker ? RunMetres : 0f;

        /// <param name="kind">Which of the three.</param>
        /// <param name="t">Seconds since it began.</param>
        /// <param name="metres">How far there is room behind the place, at most Length.</param>
        public static ScenePose At(ArrivalKind kind, float t, float metres)
        {
            var pose = new ScenePose { State = new BodyState { Time = t } };
            // It gets up a step ahead of where its feet lay.
            float lies = Math.Min(metres, GettingUp.BackOnBelly);
            switch (kind)
            {
                case ArrivalKind.PlaneCrash:
                    const float pulls = 5f, start = 0.8f, end = 7.4f;
                    float way = Limit((t - start) / (end - start)) * pulls;
                    // It goes on with every pull, and rests in between.
                    float pulled = (float)Math.Floor(way) + Smooth(way - (float)Math.Floor(way), 0.15f, 0.85f);
                    pose.Back = lies + (metres - lies) * (1f - pulled / pulls);
                    pose.State.Phase = pulled * (float)Math.PI;
                    GetUp(ref pose, t, 8f, ArmPose.Drag, lies);
                    break;

                case ArrivalKind.Shipwreck:
                    pose.State.Flinch = t > 5f && t < ScareAt ? Math.Max(0f, (float)Math.Sin((t - 5f) * 5f)) * 0.5f : 0f;
                    pose.Back = GettingUp.BackOnBack;
                    GetUp(ref pose, t, 7.5f, ArmPose.Spread, pose.Back);
                    break;

                default:
                    const float landed = BlastAt + 0.75f, thrown = 2f;
                    float run = Limit(t / BlastAt);
                    pose.Back = Math.Min(metres, thrown) + Math.Max(0f, metres - thrown) * (1f - run);
                    if (t < BlastAt)
                    {
                        pose.State.Speed = Math.Max(0f, metres - thrown) / BlastAt;
                        pose.State.Phase = BodyMotion.PhaseFor(Math.Max(0f, metres - thrown) * run, pose.State.Speed, LegLength);
                        break;
                    }

                    float flight = Limit((t - BlastAt) / (landed - BlastAt));
                    pose.Back = Math.Min(metres, thrown) + (lies - Math.Min(metres, thrown)) * flight;
                    if (t < landed)
                    {
                        pose.Pitch = 90f * flight * flight;
                        pose.Height = 0.45f * (float)Math.Sin(flight * Math.PI) + 0.14f * flight;
                        pose.State.Arms = ArmPose.Drag;
                        break;
                    }

                    GetUp(ref pose, t, 8.4f, ArmPose.Drag, lies);
                    break;
            }

            return pose;
        }

        /// <summary>How dark the view is, from 0 to 1.</summary>
        public static float Dark(ArrivalKind kind, float t)
        {
            float dark = 1f - Limit(t / 0.9f);
            // Eyes that fall shut for a moment, or for longer after the blast.
            if (kind == ArrivalKind.Bunker) dark = Math.Max(dark, Smooth(t, 4.6f, 5.8f) * (1f - Smooth(t, 6.9f, 8f)));
            else dark = Math.Max(dark, 0.85f * Smooth(t, 1.4f, 1.8f) * (1f - Smooth(t, 1.9f, 2.4f)));
            return dark;
        }

        /// <param name="pose">Gets everything but the crawl or the flight before.</param>
        /// <param name="t">Seconds since the scene began.</param>
        /// <param name="at">When it begins to get up.</param>
        /// <param name="arms">How it lies.</param>
        /// <param name="lies">Metres behind the place until then.</param>
        private static void GetUp(ref ScenePose pose, float t, float at, ArmPose arms, float lies)
        {
            float share = Limit((t - at) / GettingUp.Seconds);
            if (share >= 1f)
            {
                pose.Back = 0f;
                return;
            }

            pose.State.Arms = arms;
            pose.State.Rise = share;
            bool isOnBack = arms == ArmPose.Spread;
            (float pitch, float height, float back) = GettingUp.Root(isOnBack, share);
            pose.Pitch = pitch;
            pose.Height = height;
            // Less when there is no room behind.
            if (share > 0f) pose.Back = back * lies / (isOnBack ? GettingUp.BackOnBack : GettingUp.BackOnBelly);
        }

        private static float Limit(float share) => Math.Max(0f, Math.Min(1f, share));

        private static float Smooth(float t, float from, float to)
        {
            float share = Limit((t - from) / (to - from));
            return share * share * (3f - 2f * share);
        }
    }
}

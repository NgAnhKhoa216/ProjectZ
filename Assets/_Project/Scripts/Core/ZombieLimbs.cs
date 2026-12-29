using System;

namespace ProjectZ.Core
{
    /// <summary>What a zombie no longer has. The bits are used in messages.</summary>
    [Flags]
    public enum LostParts : byte
    {
        None = 0,
        Head = 1,
        LeftArm = 2,
        RightArm = 4,
        LeftLeg = 8,
        RightLeg = 16
    }

    /// <summary>Where a strike or shot lands.</summary>
    public enum HitZone
    {
        Body,
        Head,
        Arm,
        Leg
    }

    /// <summary>
    /// The parts of one zombie. A head takes much more damage and is gone if that kills. An arm or leg
    /// comes off after enough damage to it, and without a leg a zombie crawls.
    /// </summary>
    public sealed class ZombieLimbs
    {
        private const float HeadFactor = 2.5f;
        private const float LimbFactor = 0.75f;

        /// <summary>Part of the full health that one limb takes.</summary>
        private const float LimbShare = 0.27f;
        private const float ArmChance = 0.15f;
        private const float LegChance = 0.17f;

        private float armDamage;
        private float legDamage;

        public LostParts Lost { get; private set; }
        public bool IsCrawling => (Lost & (LostParts.LeftLeg | LostParts.RightLeg)) != 0;

        /// <summary>A part of the normal damage of its strikes.</summary>
        public float Strength => (Lost & (LostParts.LeftArm | LostParts.RightArm)) != 0 ? 0.65f : 1f;

        /// <summary>Picks where a hit lands.</summary>
        /// <param name="roll">A random number from 0 to 1.</param>
        /// <param name="headChance">From 0 to 1. The better somebody aims, the higher.</param>
        public static HitZone Pick(float roll, float headChance)
        {
            if (roll < headChance) return HitZone.Head;
            roll -= headChance;
            return roll < ArmChance ? HitZone.Arm : roll < ArmChance + LegChance ? HitZone.Leg : HitZone.Body;
        }

        /// <summary>Returns the damage that the zombie takes from a hit, and notes what it loses.</summary>
        /// <param name="zone">Where it lands.</param>
        /// <param name="damage">Of the weapon.</param>
        /// <param name="health">What the zombie has left.</param>
        /// <param name="maxHealth">What it had at first.</param>
        /// <param name="roll">A random number from 0 to 1 that decides between left and right.</param>
        public float Hit(HitZone zone, float damage, float health, float maxHealth, float roll)
        {
            switch (zone)
            {
                case HitZone.Head:
                    damage *= HeadFactor;
                    if (damage >= health) Lost |= LostParts.Head;
                    return damage;

                case HitZone.Arm:
                    damage *= LimbFactor;
                    armDamage += damage;
                    if (armDamage >= maxHealth * LimbShare) armDamage = Lose(roll, LostParts.LeftArm, LostParts.RightArm);
                    return damage;

                case HitZone.Leg:
                    damage *= LimbFactor;
                    legDamage += damage;
                    // One is enough to bring it down.
                    if (!IsCrawling && legDamage >= maxHealth * LimbShare) legDamage = Lose(roll, LostParts.LeftLeg, LostParts.RightLeg);
                    return damage;

                default:
                    return damage;
            }
        }

        /// <summary>Copies the host's zombie.</summary>
        public void Mirror(LostParts lost) => Lost = lost;

        private float Lose(float roll, LostParts left, LostParts right)
        {
            LostParts first = roll < 0.5f ? left : right;
            Lost |= (Lost & first) == 0 ? first : first == left ? right : left;
            return 0f;
        }
    }
}

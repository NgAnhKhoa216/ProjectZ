using System;

namespace ProjectZ.Core
{
    /// <summary>How a melee weapon is used. Only add at the end, because it is stored in the weapon.</summary>
    public enum MeleeStyle : byte
    {
        Knife,

        /// <summary>With both hands.</summary>
        Bat,
        Blade,

        /// <summary>Nothing in the hands.</summary>
        Fist
    }

    /// <summary>One strike. Only add at the end: the number is used in messages.</summary>
    public enum MeleeMove : byte
    {
        First,
        Second,

        /// <summary>From behind into somebody who has not noticed anyone.</summary>
        Stab,

        /// <summary>Takes a moment, costs stamina, and throws back whoever it hits.</summary>
        Strong,

        /// <summary>Both arms ahead. It only makes room.</summary>
        Shove,

        /// <summary>A blow landed on the guard.</summary>
        Block
    }

    /// <summary>Swing timing and wear of one melee weapon.</summary>
    public sealed class MeleeWeapon
    {
        private readonly float secondsBetweenSwings;
        private float cooldown;
        private float untilStrongHit;

        /// <summary>Whether a strong attack was started that has not landed yet.</summary>
        public bool IsWindingUp { get; private set; }

        /// <param name="secondsBetweenSwings">Pause between swings.</param>
        /// <param name="maxHits">Hits until it breaks. 0 means it never breaks.</param>
        public MeleeWeapon(float secondsBetweenSwings, int maxHits)
        {
            if (!(secondsBetweenSwings >= 0f)) throw new ArgumentOutOfRangeException(nameof(secondsBetweenSwings));
            if (maxHits < 0) throw new ArgumentOutOfRangeException(nameof(maxHits));
            this.secondsBetweenSwings = secondsBetweenSwings;
            MaxHits = maxHits;
            HitsLeft = maxHits;
        }

        public int MaxHits { get; }
        public int HitsLeft { get; private set; }
        public bool CanBreak => MaxHits > 0;
        /// <summary>Whether a strike can start now.</summary>
        public bool IsReady => cooldown <= 0f && !IsBroken;
        public bool IsBroken => CanBreak && HitsLeft == 0;

        /// <summary>Lets time pass. Returns true at the moment when a strong attack lands.</summary>
        public bool Tick(float deltaTime)
        {
            cooldown = Math.Max(0f, cooldown - deltaTime);
            if (!IsWindingUp) return false;
            untilStrongHit -= deltaTime;
            if (untilStrongHit > 0f) return false;
            IsWindingUp = false;
            return true;
        }

        /// <summary>Starts a strong attack. Returns false while cooling down or broken.</summary>
        /// <param name="windup">Seconds until it lands.</param>
        public bool TryStrong(float windup)
        {
            if (!TrySwing()) return false;
            IsWindingUp = true;
            untilStrongHit = windup;
            cooldown += windup;
            return true;
        }

        /// <summary>Puts it away before it landed.</summary>
        public void Cancel() => IsWindingUp = false;

        /// <summary>Returns false while cooling down or broken.</summary>
        public bool TrySwing()
        {
            if (!IsReady) return false;
            cooldown = secondsBetweenSwings;
            return true;
        }

        /// <summary>Wears the weapon. Call once per swing that connected.</summary>
        public void RegisterHit()
        {
            if (HitsLeft > 0) HitsLeft--;
        }

        /// <summary>Copies the host's value.</summary>
        public void Mirror(int hitsLeft) => HitsLeft = hitsLeft;

        /// <summary>Returns false when there was nothing to repair.</summary>
        public bool Repair()
        {
            if (HitsLeft == MaxHits) return false;
            HitsLeft = MaxHits;
            return true;
        }
    }
}

using System;

namespace ProjectZ.Core
{
    /// <summary>Swing timing and wear of one melee weapon.</summary>
    public sealed class MeleeWeapon
    {
        private readonly float secondsBetweenSwings;
        private float cooldown;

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
        public bool IsBroken => CanBreak && HitsLeft == 0;

        public void Tick(float deltaTime) => cooldown = Math.Max(0f, cooldown - deltaTime);

        /// <summary>Returns false while cooling down or broken.</summary>
        public bool TrySwing()
        {
            if (cooldown > 0f || IsBroken) return false;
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

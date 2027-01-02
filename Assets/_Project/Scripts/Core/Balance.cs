using System;

namespace ProjectZ.Core
{
    /// <summary>How firmly somebody stands.</summary>
    public enum Footing : byte
    {
        Steady,

        /// <summary>Stumbles back for a moment, and can do nothing with the hands.</summary>
        Staggered,

        /// <summary>On the back, and then slowly up again.</summary>
        Fallen,

        /// <summary>Stands again, but the head still spins.</summary>
        Groggy
    }

    /// <summary>Tunable numbers of blows that take the balance, and of holding against them.</summary>
    [Serializable]
    public sealed class BalanceTuning
    {
        /// <summary>Of one blow from ahead against somebody rested.</summary>
        public float fallChance = 0.16f, staggerChance = 0.5f;

        /// <summary>On top of the chance to fall: from behind, and out of breath.</summary>
        public float behindChance = 0.22f, tiredChance = 0.14f;

        public float staggerSeconds = 0.9f, fallSeconds = 0.5f, lieSeconds = 0.8f, riseSeconds = 2.5f, groggySeconds = 2.2f;

        /// <summary>After getting up nobody falls again for so long. Running away has to be possible.</summary>
        public float firmSeconds = 3f;

        /// <summary>A blow throws somebody who is getting up back down this often, and hurts this much more.</summary>
        public float backDownChance = 0.35f, lyingDamage = 1.6f;

        /// <summary>Parts of the walking speed.</summary>
        public float staggerSpeed = 0.3f, groggySpeed = 0.6f, guardSpeed = 0.5f;

        /// <summary>Degrees to each side that a guard covers.</summary>
        public float guardAngle = 75f;
        public float blockStamina = 17f, bareHandsFactor = 1.6f;

        /// <summary>How fast a blocked attacker goes back, in metres per second, and how long it takes to come again.</summary>
        public float guardPush = 3.2f, guardStagger = 1.1f;
        public float shoveStamina = 13f, shoveRange = 1.5f, shovePush = 4.6f, shoveStagger = 1f, shoveRest = 0.85f;
    }

    /// <summary>Whether somebody stands, stumbles or lies, and for how long.</summary>
    public sealed class Balance
    {
        private readonly BalanceTuning tuning;
        private float firmLeft;

        public Balance(BalanceTuning tuning) => this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));

        public Footing Footing { get; private set; }

        /// <summary>Seconds until the next change.</summary>
        public float Left { get; private set; }

        /// <summary>From the blow until standing again.</summary>
        public float DownSeconds => tuning.fallSeconds + tuning.lieSeconds + tuning.riseSeconds;

        /// <summary>Of the walking speed.</summary>
        public float SpeedFactor => Footing == Footing.Fallen ? 0f : Footing == Footing.Staggered ? tuning.staggerSpeed : Footing == Footing.Groggy ? tuning.groggySpeed : 1f;

        public void Tick(float deltaTime)
        {
            firmLeft = Math.Max(0f, firmLeft - deltaTime);
            if (Footing == Footing.Steady) return;
            Left -= deltaTime;
            if (Left > 0f) return;
            bool wasDown = Footing == Footing.Fallen;
            Footing = wasDown ? Footing.Groggy : Footing.Steady;
            Left = wasDown ? tuning.groggySeconds : 0f;
            if (wasDown) firmLeft = tuning.firmSeconds;
        }

        /// <summary>A blow that hit.</summary>
        /// <param name="roll">From 0 to 1, for falling.</param>
        /// <param name="otherRoll">From 0 to 1, for stumbling.</param>
        /// <param name="isBehind">It came from behind.</param>
        /// <param name="isTired">No breath is left.</param>
        /// <param name="force">1 for a usual zombie. More makes everybody fall.</param>
        /// <returns>Whether somebody who stood lies now.</returns>
        public bool Hit(float roll, float otherRoll, bool isBehind, bool isTired, float force)
        {
            if (Footing == Footing.Fallen)
            {
                // Only while getting up. Somebody flat on the ground cannot fall.
                if (Left < tuning.riseSeconds && roll < tuning.backDownChance) Left = tuning.riseSeconds + tuning.lieSeconds * 0.5f;
                return false;
            }

            float chance = (tuning.fallChance + (isBehind ? tuning.behindChance : 0f) + (isTired ? tuning.tiredChance : 0f)) * force;
            if (roll < chance && firmLeft <= 0f)
            {
                Footing = Footing.Fallen;
                Left = DownSeconds;
                return true;
            }

            if (otherRoll < tuning.staggerChance * force) Stagger();
            return false;
        }

        /// <summary>A blow went through the guard.</summary>
        public void Stagger()
        {
            if (Footing == Footing.Fallen) return;
            Footing = Footing.Staggered;
            Left = tuning.staggerSeconds;
        }

        /// <summary>Starts over, for example in a bed or a car.</summary>
        public void Recover()
        {
            Footing = Footing.Steady;
            Left = 0f;
        }

        /// <summary>Copies the host.</summary>
        public void Mirror(Footing footing, float left)
        {
            Footing = footing;
            Left = left;
        }

        /// <summary>Progress of lying and getting up.</summary>
        /// <param name="sinceBlow">Seconds since the fall began.</param>
        /// <returns>How far the body has tipped over, and how far it is up again, both from 0 to 1.</returns>
        public (float Fall, float Rise) ShareAt(float sinceBlow)
        {
            float fall = Math.Max(0f, Math.Min(1f, sinceBlow / tuning.fallSeconds));
            return (fall * fall, Math.Max(0f, Math.Min(1f, (sinceBlow - tuning.fallSeconds - tuning.lieSeconds) / tuning.riseSeconds)));
        }
    }
}

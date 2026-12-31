using System;

namespace ProjectZ.Core
{
    /// <summary>Sprint energy. Running dry blocks sprinting until it recovers to a threshold.</summary>
    public sealed class Stamina
    {
        private readonly float drainPerSecond;
        private readonly float regenPerSecond;
        private readonly float recoverThreshold;

        public Stamina(float max, float drainPerSecond, float regenPerSecond, float recoverThreshold)
        {
            if (!(max > 0f)) throw new ArgumentOutOfRangeException(nameof(max));
            Max = max;
            Current = max;
            this.drainPerSecond = drainPerSecond;
            this.regenPerSecond = regenPerSecond;
            this.recoverThreshold = Math.Min(recoverThreshold, max);
        }

        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsExhausted { get; private set; }

        /// <summary>How fast it comes back, as a part of the normal speed.</summary>
        public float RegenFactor { get; set; } = 1f;

        /// <summary>Sets the maximum. More of it is there at once.</summary>
        public void SetMax(float max)
        {
            if (!(max > 0f)) throw new ArgumentOutOfRangeException(nameof(max));
            Current = Math.Min(max, Current + Math.Max(0f, max - Max));
            Max = max;
        }

        /// <summary>Copies the host's values.</summary>
        public void Mirror(float current, bool isExhausted)
        {
            Current = current;
            IsExhausted = isExhausted;
        }

        /// <summary>Uses some at once, for example for a jump. Returns false when there is not enough.</summary>
        public bool TrySpend(float amount)
        {
            if (IsExhausted || Current < amount) return false;
            Current -= amount;
            return true;
        }

        /// <summary>Drains or recovers. Returns true when this tick is a sprint.</summary>
        public bool Tick(float deltaTime, bool wantsSprint)
        {
            if (wantsSprint && !IsExhausted)
            {
                Current = Math.Max(0f, Current - drainPerSecond * deltaTime);
                IsExhausted = Current <= 0f;
                return true;
            }

            Current = Math.Min(Max, Current + regenPerSecond * RegenFactor * deltaTime);
            if (Current >= recoverThreshold) IsExhausted = false;
            return false;
        }
    }
}

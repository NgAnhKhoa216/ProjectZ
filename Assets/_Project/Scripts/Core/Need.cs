using System;

namespace ProjectZ.Core
{
    /// <summary>A need such as hunger or thirst: full at first, empty after a fixed time.</summary>
    public sealed class Need
    {
        private readonly float drainPerSecond;

        public Need(float max, float secondsToEmpty)
        {
            if (!(max > 0f)) throw new ArgumentOutOfRangeException(nameof(max));
            if (!(secondsToEmpty > 0f)) throw new ArgumentOutOfRangeException(nameof(secondsToEmpty));
            Max = max;
            Current = max;
            drainPerSecond = max / secondsToEmpty;
        }

        public float Max { get; }
        public float Current { get; private set; }
        public bool IsEmpty => Current <= 0f;

        public void Tick(float deltaTime) => Current = Math.Max(0f, Current - drainPerSecond * deltaTime);

        /// <summary>Copies the host's value.</summary>
        public void Mirror(float current) => Current = current;

        /// <summary>Returns false when nothing changed: a non-positive amount, or already full.</summary>
        public bool Restore(float amount)
        {
            if (!(amount > 0f) || Current >= Max) return false;
            Current = Math.Min(Max, Current + amount);
            return true;
        }
    }
}

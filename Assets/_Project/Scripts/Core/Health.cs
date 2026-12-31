using System;

namespace ProjectZ.Core
{
    /// <summary>Hit points for anything that can be hurt. Raises each event only on a real change.</summary>
    public sealed class Health
    {
        public Health(float max)
        {
            if (!(max > 0f)) throw new ArgumentOutOfRangeException(nameof(max));
            Max = max;
            Current = max;
        }

        public event Action<float> Damaged;
        public event Action Died;

        /// <summary>Asked when a hit would kill. Returns the health to go on with, or 0 to die. Null always dies.</summary>
        public Func<float> Rescue { get; set; }

        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        /// <summary>Applies damage. Returns false when it is not positive or the target is already dead.</summary>
        public bool TakeDamage(float amount)
        {
            if (IsDead || !(amount > 0f)) return false;

            Current = Math.Max(0f, Current - amount);
            if (IsDead && Rescue != null) Current = Rescue();
            Damaged?.Invoke(amount);
            if (IsDead) Died?.Invoke();
            return true;
        }

        /// <summary>Copies the host's values. Raises the same events a local change would.</summary>
        public void Mirror(float current, float max)
        {
            bool wasDead = IsDead;
            float lost = Current - current;
            Max = max;
            Current = Math.Max(0f, current);
            if (lost > 0f) Damaged?.Invoke(lost);
            if (IsDead && !wasDead) Died?.Invoke();
        }

        /// <summary>Sets the maximum. More of it also heals by the difference. Nobody dies from less.</summary>
        public void SetMax(float max)
        {
            if (!(max > 0f)) throw new ArgumentOutOfRangeException(nameof(max));
            if (!IsDead) Current = Math.Min(max, Current + Math.Max(0f, max - Max));
            Max = max;
        }

        /// <summary>Returns false when nothing changed: a non-positive amount, full health, or dead.</summary>
        public bool Heal(float amount)
        {
            if (IsDead || !(amount > 0f) || Current >= Max) return false;
            Current = Math.Min(Max, Current + amount);
            return true;
        }
    }
}

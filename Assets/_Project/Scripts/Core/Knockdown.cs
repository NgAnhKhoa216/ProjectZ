using System;

namespace ProjectZ.Core
{
    /// <summary>Tunable numbers of the last stand on the ground.</summary>
    [Serializable]
    public sealed class KnockdownTuning
    {
        /// <summary>Health to lose on the ground before it is over.</summary>
        public float health = 80f;

        /// <summary>Until somebody bleeds to death.</summary>
        public float seconds = 60f;

        /// <summary>Every knockdown leaves less time than the one before.</summary>
        public float fewerSecondsEachTime = 15f;
        public float minSeconds = 20f;

        /// <summary>Bullets of the last pistol. After the last one it is over.</summary>
        public int rounds = 12;
        public float secondsAfterLastRound = 2f;
        public float crawlSpeed = 0.55f;

        /// <summary>For a friend to help somebody up.</summary>
        public float helpSeconds = 4f;

        /// <summary>How much longer it takes to use medicine alone on the ground.</summary>
        public float aloneFactor = 2.5f;
        public float healthAfterwards = 30f;

        /// <summary>Nothing hurts for this long after getting up.</summary>
        public float safeSeconds = 2f;
    }

    /// <summary>Whether a player lies on the ground instead of being dead, and how long that lasts.</summary>
    public sealed class Knockdown
    {
        private readonly KnockdownTuning tuning;
        private float emptyLeft;

        public Knockdown(KnockdownTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public bool IsDown { get; private set; }
        public float SecondsLeft { get; private set; }

        /// <summary>How often it happened in this run.</summary>
        public int Count { get; private set; }

        public float SafeLeft { get; private set; }

        public void Begin()
        {
            SecondsLeft = Math.Max(tuning.minSeconds, tuning.seconds - tuning.fewerSecondsEachTime * Count);
            emptyLeft = tuning.secondsAfterLastRound;
            Count++;
            IsDown = true;
        }

        /// <summary>Lets time pass. Returns true when it is over for somebody on the ground.</summary>
        /// <param name="deltaTime">Seconds.</param>
        /// <param name="hasRounds">Whether the last pistol still has a bullet.</param>
        public bool Tick(float deltaTime, bool hasRounds)
        {
            SafeLeft = Math.Max(0f, SafeLeft - deltaTime);
            if (!IsDown) return false;
            SecondsLeft = Math.Max(0f, SecondsLeft - deltaTime);
            // A moment to see what the last bullet did.
            if (!hasRounds) emptyLeft -= deltaTime;
            return SecondsLeft <= 0f || emptyLeft <= 0f;
        }

        /// <summary>After a night in a bed the next knockdown lasts as long as the first one.</summary>
        public void Rest() => Count = 0;

        public void StandUp()
        {
            IsDown = false;
            SafeLeft = tuning.safeSeconds;
        }

        /// <summary>Copies the state from the host or from a saved game.</summary>
        public void Mirror(bool isDown, float secondsLeft, int count)
        {
            IsDown = isDown;
            SecondsLeft = secondsLeft;
            Count = count;
            emptyLeft = tuning.secondsAfterLastRound;
        }
    }
}

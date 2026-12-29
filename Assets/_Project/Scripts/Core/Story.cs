using System;

namespace ProjectZ.Core
{
    /// <summary>Only add at the end: the number is used in messages and saved games.</summary>
    public enum StoryStage : byte
    {
        /// <summary>Endless Survival.</summary>
        None,
        FindParts,

        /// <summary>The helicopter is on its way.</summary>
        HoldOut,

        /// <summary>It waits for everybody.</summary>
        Landed,
        Rescued
    }

    /// <summary>Tunable numbers of the story.</summary>
    [Serializable]
    public sealed class StoryTuning
    {
        /// <summary>From the call until the helicopter lands.</summary>
        public float flightSeconds = 240f;

        /// <summary>How long everybody has to be at the helicopter.</summary>
        public float boardSeconds = 3f;
        public float boardRange = 8f;
        public float repairSeconds = 10f;

        /// <summary>How far zombies hear the radio.</summary>
        public float radioNoise = 40f;

        /// <summary>After the call. They are as large as those for players of a higher level.</summary>
        public float secondsBetweenHordes = 32f;
        public int extraHordeLevels = 2;
    }

    /// <summary>
    /// How far the team is with the radio rescue: find all parts, repair the radio, hold out, and get
    /// everybody to the helicopter. In co-op the host decides, and guests copy it.
    /// </summary>
    public sealed class Story
    {
        public const int PartCount = 4;
        private const byte AllParts = (1 << PartCount) - 1;

        private readonly StoryTuning tuning;
        private float boarding;

        public Story(StoryTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public StoryStage Stage { get; private set; }

        /// <summary>One bit for each part that was found.</summary>
        public byte Parts { get; private set; }

        /// <summary>Until the helicopter lands.</summary>
        public float SecondsLeft { get; private set; }

        public bool HasAllParts => Parts == AllParts;

        public int FoundCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PartCount; i++) count += HasPart(i) ? 1 : 0;
                return count;
            }
        }

        public bool HasPart(int part) => (Parts & (1 << part)) != 0;

        public void Begin()
        {
            Stage = StoryStage.FindParts;
            Parts = 0;
        }

        /// <summary>Returns false for one that was found already.</summary>
        public bool Take(int part)
        {
            if (Stage != StoryStage.FindParts || part < 0 || part >= PartCount || HasPart(part)) return false;
            Parts |= (byte)(1 << part);
            return true;
        }

        /// <summary>Repairs the radio and calls for help. Returns false while something is missing.</summary>
        public bool Call()
        {
            if (Stage != StoryStage.FindParts || !HasAllParts) return false;
            Stage = StoryStage.HoldOut;
            SecondsLeft = tuning.flightSeconds;
            return true;
        }

        /// <summary>Lets time pass.</summary>
        /// <param name="deltaTime">Seconds.</param>
        /// <param name="isEverybodyThere">Whether all who are alive stand at the landing place.</param>
        public void Tick(float deltaTime, bool isEverybodyThere)
        {
            if (Stage == StoryStage.HoldOut)
            {
                SecondsLeft = Math.Max(0f, SecondsLeft - deltaTime);
                if (SecondsLeft <= 0f) Stage = StoryStage.Landed;
                return;
            }

            boarding = Stage == StoryStage.Landed && isEverybodyThere ? boarding + deltaTime : 0f;
            if (boarding >= tuning.boardSeconds) Stage = StoryStage.Rescued;
        }

        /// <summary>Copies the state from the host or from a saved game.</summary>
        public void Mirror(StoryStage stage, byte parts, float secondsLeft)
        {
            Stage = stage;
            Parts = (byte)(parts & AllParts);
            SecondsLeft = secondsLeft;
        }
    }
}

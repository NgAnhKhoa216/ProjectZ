using System;

namespace ProjectZ.Core
{
    /// <summary>Experience points and levels. Each level costs a fixed factor more than the last.</summary>
    public sealed class Experience
    {
        private readonly int firstLevelCost;
        private readonly float growth;

        public Experience(int firstLevelCost, float growth)
        {
            if (firstLevelCost < 1) throw new ArgumentOutOfRangeException(nameof(firstLevelCost));
            if (!(growth >= 1f)) throw new ArgumentOutOfRangeException(nameof(growth));
            this.firstLevelCost = firstLevelCost;
            this.growth = growth;
        }

        /// <summary>Raised once per level gained.</summary>
        public event Action LeveledUp;

        public int Level { get; private set; } = 1;
        public int Points { get; private set; }
        public int PointsToNextLevel => (int)Math.Round(firstLevelCost * Math.Pow(growth, Level - 1));

        /// <summary>Copies the host's values. Does not raise LeveledUp, because its effects are copied too.</summary>
        public void Mirror(int level, int points)
        {
            Level = level;
            Points = points;
        }

        public void Add(int points)
        {
            Points += Math.Max(0, points);
            while (Points >= PointsToNextLevel)
            {
                Points -= PointsToNextLevel;
                Level++;
                LeveledUp?.Invoke();
            }
        }
    }
}

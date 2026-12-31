using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectZ.Core
{
    /// <summary>What a player can get better at. Only add at the end: the number is used in messages and saved games.</summary>
    public enum Skill : byte
    {
        Health,
        Stamina,
        Strength,
        Speed,
        Handling,
        Endurance
    }

    /// <summary>
    /// What a player did with the points of the levels: one point for every level after the first. How many
    /// are free is calculated, so a saved game from before there were skills has all of them left.
    /// </summary>
    public sealed class Skills
    {
        public const int Count = 6;
        public const int MaxLevel = 8;

        private const float HealthPerLevel = 8f, StaminaPerLevel = 10f, MeleePerLevel = 0.08f, SpeedPerLevel = 0.025f;
        private const float ReloadPerLevel = 0.07f, GunPerLevel = 0.04f, NeedsPerLevel = 0.06f;

        private readonly byte[] levels = new byte[Count];

        public int this[Skill skill] => levels[(int)skill];
        public IReadOnlyList<byte> Levels => levels;

        public float Health => HealthPerLevel * levels[(int)Skill.Health];
        public float Stamina => StaminaPerLevel * levels[(int)Skill.Stamina];

        /// <summary>Of the damage of blades and blunt weapons.</summary>
        public float Melee => 1f + MeleePerLevel * levels[(int)Skill.Strength];
        public float Speed => 1f + SpeedPerLevel * levels[(int)Skill.Speed];

        /// <summary>How fast somebody reloads, and the damage of guns, because they are held better.</summary>
        public float Reload => 1f + ReloadPerLevel * levels[(int)Skill.Handling];
        public float Gun => 1f + GunPerLevel * levels[(int)Skill.Handling];

        /// <summary>How fast hunger and thirst come.</summary>
        public float Needs => 1f - NeedsPerLevel * levels[(int)Skill.Endurance];

        /// <summary>Points that are left at a level.</summary>
        public int FreePoints(int level) => Math.Max(0, level - 1 - levels.Sum(one => one));

        /// <summary>Uses one point. Returns false when there is none, or this is as good as it gets.</summary>
        public bool TryRaise(Skill skill, int level)
        {
            if ((int)skill >= Count || levels[(int)skill] >= MaxLevel || FreePoints(level) == 0) return false;
            levels[(int)skill]++;
            return true;
        }

        /// <summary>Copies the levels from the host or from a saved game, which can have none.</summary>
        public void Mirror(IReadOnlyList<byte> from)
        {
            for (int i = 0; i < Count; i++) levels[i] = from != null && i < from.Count ? Math.Min((byte)MaxLevel, from[i]) : (byte)0;
        }
    }
}

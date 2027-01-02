namespace ProjectZ.Core
{
    /// <summary>Chosen for every new game. The number is used in messages and saved games.</summary>
    public enum Difficulty : byte
    {
        Baby,
        Nightmare
    }

    /// <summary>What the difficulty changes, each as a factor of the normal number.</summary>
    public sealed class DifficultyRules
    {
        private static readonly DifficultyRules[] All =
        {
            new DifficultyRules { ZombieDamage = 0.6f, ZombieForce = 0.6f, ZombieHealth = 0.8f, ZombieSpeed = 0.9f, ZombieSenses = 0.85f, SpawnRate = 0.6f, HordeSize = 0.55f, Needs = 0.75f },
            new DifficultyRules { ZombieDamage = 1.4f, ZombieForce = 1.3f, ZombieHealth = 1.35f, ZombieSpeed = 1.15f, ZombieSenses = 1.25f, SpawnRate = 1.6f, HordeSize = 1.5f, Needs = 1.3f }
        };

        private DifficultyRules()
        {
        }

        public float ZombieDamage { get; private set; }
        public float ZombieHealth { get; private set; }
        public float ZombieSpeed { get; private set; }

        /// <summary>How far they see.</summary>
        public float ZombieSenses { get; private set; }

        /// <summary>How easily a blow throws somebody over.</summary>
        public float ZombieForce { get; private set; }

        /// <summary>How fast new ones come, and how many there can be.</summary>
        public float SpawnRate { get; private set; }
        public float HordeSize { get; private set; }

        /// <summary>How fast players get hungry and thirsty.</summary>
        public float Needs { get; private set; }

        public static DifficultyRules Of(Difficulty difficulty) => All[(int)difficulty];
    }
}

using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    public enum CreatureKind
    {
        /// <summary>Hunts, follows noises and breaks structures. Infected animals as well.</summary>
        Zombie,

        /// <summary>Attacks whoever comes near. Does not care about noises or structures.</summary>
        Predator,

        /// <summary>Runs away.</summary>
        Prey
    }

    /// <summary>Tunable numbers of one type of zombie or animal.</summary>
    [CreateAssetMenu(menuName = "Project Z/Zombie Config")]
    public sealed class ZombieConfig : ScriptableObject
    {
        [field: SerializeField] public CreatureKind Kind { get; private set; }
        [field: SerializeField, Min(1f)] public float MaxHealth { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2.8f;
        [field: SerializeField, Min(0f)] public float CorpseSeconds { get; private set; } = 6f;
        [field: SerializeField, Min(0)] public int Experience { get; private set; } = 10;

        [field: Header("Senses")]
        [field: SerializeField, Min(0f)] public float DetectRange { get; private set; } = 14f;

        /// <summary>Field of view until it has seen someone. A chasing zombie sees all around.</summary>
        [field: SerializeField, Range(0f, 360f)] public float ViewDegrees { get; private set; } = 200f;

        [field: SerializeField, Min(0f)] public float LoseTargetSeconds { get; private set; } = 5f;
        [field: SerializeField, Min(0f)] public float SearchSeconds { get; private set; } = 8f;

        /// <summary>Seeing a player makes it scream, and this is how far others hear it. 0 means it never does.</summary>
        [field: SerializeField, Min(0f)] public float ScreamRange { get; private set; }

        [field: Header("Attack")]
        [field: SerializeField, Min(0f)] public float AttackDamage { get; private set; } = 15f;
        [field: SerializeField, Min(0f)] public float AttackRange { get; private set; } = 1.4f;
        [field: SerializeField, Min(0f)] public float AttackReach { get; private set; } = 1.8f;
        /// <summary>It strikes straight ahead, so stepping aside in time avoids the hit.</summary>
        [field: SerializeField, Range(0f, 360f)] public float AttackDegrees { get; private set; } = 110f;

        /// <summary>How fast it turns to somebody who has slipped past.</summary>
        [field: SerializeField, Min(1f)] public float TurnDegreesPerSecond { get; private set; } = 200f;

        [field: SerializeField, Min(0f)] public float WindupSeconds { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float RecoverSeconds { get; private set; } = 0.8f;

        [field: Header("Special")]
        /// <summary>It bursts when it dies and hurts everything this near. 0 means it does not.</summary>
        [field: SerializeField, Min(0f)] public float BurstRange { get; private set; }

        [field: SerializeField, Min(0f)] public float BurstDamage { get; private set; }

        /// <summary>Too heavy to be thrown back by a strong attack.</summary>
        [field: SerializeField] public bool IsUnstoppable { get; private set; }

        /// <summary>It never groans, so only its attack gives it away.</summary>
        [field: SerializeField] public bool IsSilent { get; private set; }

        /// <summary>Stands still while somebody looks at it, and comes closer when nobody does.</summary>
        [field: SerializeField] public bool IsAmbusher { get; private set; }

        /// <summary>How much harder it strikes somebody who does not see it.</summary>
        [field: SerializeField, Min(1f)] public float SurpriseFactor { get; private set; } = 1.5f;

        /// <summary>Its bite is infected at once.</summary>
        [field: SerializeField] public bool IsVenomous { get; private set; }

        /// <summary>From this far it runs into somebody in a straight line. 0 means it never does.</summary>
        [field: SerializeField, Min(0f)] public float ChargeRange { get; private set; }

        [field: SerializeField, Min(0f)] public float ChargeSpeed { get; private set; } = 9f;

        /// <summary>All its sounds. Empty uses those of a zombie, and an animal without any stays quiet.</summary>
        [field: SerializeField] public SoundSet Voice { get; private set; } = new SoundSet(0.9f, 30f);

        /// <summary>What a dead one can be searched for. None when there is nothing to take.</summary>
        [field: SerializeField] public ItemConfig Meat { get; private set; }

        /// <summary>As much as meat. Null for none.</summary>
        [field: SerializeField] public ItemConfig Hide { get; private set; }

        [field: SerializeField, Min(0)] public int MeatCount { get; private set; }

        [field: Header("Wandering and searching")]
        [field: SerializeField, Min(0f)] public float WanderRadius { get; private set; } = 7f;
        [field: SerializeField, Range(0f, 1f)] public float WanderSpeedFactor { get; private set; } = 0.4f;
        [field: SerializeField, Min(0f)] public float MaxWanderPause { get; private set; } = 5f;

        public ZombieTuning ToTuning() => new ZombieTuning(DetectRange, LoseTargetSeconds, SearchSeconds,
            AttackRange, AttackReach, WindupSeconds, RecoverSeconds);
    }
}

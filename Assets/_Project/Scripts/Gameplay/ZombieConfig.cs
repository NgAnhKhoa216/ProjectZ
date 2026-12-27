using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Tunable numbers of one zombie type.</summary>
    [CreateAssetMenu(menuName = "Project Z/Zombie Config")]
    public sealed class ZombieConfig : ScriptableObject
    {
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
        [field: SerializeField, Min(0f)] public float WindupSeconds { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float RecoverSeconds { get; private set; } = 0.8f;

        [field: Header("Special")]
        /// <summary>It bursts when it dies and hurts everything this near. 0 means it does not.</summary>
        [field: SerializeField, Min(0f)] public float BurstRange { get; private set; }

        [field: SerializeField, Min(0f)] public float BurstDamage { get; private set; }

        /// <summary>It never groans, so only its attack gives it away.</summary>
        [field: SerializeField] public bool IsSilent { get; private set; }

        [field: Header("Wandering and searching")]
        [field: SerializeField, Min(0f)] public float WanderRadius { get; private set; } = 7f;
        [field: SerializeField, Range(0f, 1f)] public float WanderSpeedFactor { get; private set; } = 0.4f;
        [field: SerializeField, Min(0f)] public float MaxWanderPause { get; private set; } = 5f;

        public ZombieTuning ToTuning() => new ZombieTuning(DetectRange, LoseTargetSeconds, SearchSeconds,
            AttackRange, AttackReach, WindupSeconds, RecoverSeconds);
    }
}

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
        [field: SerializeField, Min(0f)] public float DetectRange { get; private set; } = 14f;
        [field: SerializeField, Min(0f)] public float LoseTargetSeconds { get; private set; } = 5f;
        [field: SerializeField, Min(0f)] public float AttackDamage { get; private set; } = 15f;
        [field: SerializeField, Min(0f)] public float AttackRange { get; private set; } = 1.4f;
        [field: SerializeField, Min(0f)] public float AttackReach { get; private set; } = 1.8f;
        [field: SerializeField, Min(0f)] public float WindupSeconds { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float RecoverSeconds { get; private set; } = 0.8f;
        [field: SerializeField, Min(0f)] public float CorpseSeconds { get; private set; } = 6f;
        [field: SerializeField, Min(0)] public int Experience { get; private set; } = 10;

        public ZombieTuning ToTuning() => new ZombieTuning(
            DetectRange, LoseTargetSeconds, AttackRange, AttackReach, WindupSeconds, RecoverSeconds);
    }
}

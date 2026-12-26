using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Tunable numbers of the prototype spawner.</summary>
    [CreateAssetMenu(menuName = "Project Z/Spawn Config")]
    public sealed class SpawnConfig : ScriptableObject
    {
        [field: SerializeField, Min(0.1f)] public float SecondsBetweenSpawns { get; private set; } = 3f;
        [field: SerializeField, Min(1)] public int MaxAlive { get; private set; } = 12;
        [field: SerializeField, Min(0f)] public float MinPlayerDistance { get; private set; } = 10f;
    }
}

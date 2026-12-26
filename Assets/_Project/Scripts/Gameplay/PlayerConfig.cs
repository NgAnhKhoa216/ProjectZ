using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Tunable player numbers.</summary>
    [CreateAssetMenu(menuName = "Project Z/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [field: SerializeField, Min(1f)] public float MaxHealth { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 4.5f;
        [field: SerializeField, Min(0f)] public float TurnDegreesPerSecond { get; private set; } = 900f;
    }
}

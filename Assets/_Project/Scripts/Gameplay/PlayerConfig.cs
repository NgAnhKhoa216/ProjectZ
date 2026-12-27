using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Tunable player numbers.</summary>
    [CreateAssetMenu(menuName = "Project Z/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [field: SerializeField, Min(1f)] public float MaxHealth { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 4.5f;
        [field: SerializeField, Min(1f)] public float SprintMultiplier { get; private set; } = 1.5f;
        [field: SerializeField, Min(0f)] public float TurnDegreesPerSecond { get; private set; } = 900f;
        [field: SerializeField, Min(0f)] public float InteractRange { get; private set; } = 2f;

        [field: Header("Stamina")]
        [field: SerializeField, Min(1f)] public float MaxStamina { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float StaminaDrainPerSecond { get; private set; } = 25f;
        [field: SerializeField, Min(0f)] public float StaminaRegenPerSecond { get; private set; } = 18f;
        [field: SerializeField, Min(0f)] public float StaminaRecoverThreshold { get; private set; } = 25f;

        [field: Header("Needs")]
        [field: SerializeField, Min(1f)] public float MaxHunger { get; private set; } = 100f;
        [field: SerializeField, Min(1f)] public float SecondsToStarve { get; private set; } = 360f;
        [field: SerializeField, Min(0f)] public float StarvingDamagePerSecond { get; private set; } = 1f;
        [field: SerializeField, Min(1f)] public float MaxThirst { get; private set; } = 100f;
        [field: SerializeField, Min(1f)] public float SecondsToDehydrate { get; private set; } = 240f;
        [field: SerializeField, Min(0f)] public float DehydratedDamagePerSecond { get; private set; } = 2f;

        [field: Header("Inventory")]
        [field: SerializeField, Range(1, 8)] public int InventorySlots { get; private set; } = 8;
        [field: SerializeField, Min(0)] public int StartingRounds { get; private set; } = 24;
    }
}

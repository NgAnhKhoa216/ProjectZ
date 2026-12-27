using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One kind of item. Ammo and materials have no effect when used by hand.</summary>
    [CreateAssetMenu(menuName = "Project Z/Item Config")]
    public sealed class ItemConfig : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; } = "Item";
        [field: SerializeField, Min(1)] public int MaxStack { get; private set; } = 5;
        [field: SerializeField, Min(0f)] public float HealthRestored { get; private set; }
        [field: SerializeField, Min(0f)] public float HungerRestored { get; private set; }
        [field: SerializeField, Min(0f)] public float ThirstRestored { get; private set; }

        /// <summary>Weapon that using this item equips, or repairs when already owned.</summary>
        [field: SerializeField] public WeaponConfig Weapon { get; private set; }
    }
}

using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Tunable numbers of one gun.</summary>
    [CreateAssetMenu(menuName = "Project Z/Weapon Config")]
    public sealed class WeaponConfig : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; } = "Pistol";
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 34f;
        [field: SerializeField, Min(0f)] public float Range { get; private set; } = 25f;
        [field: SerializeField, Range(0f, 45f)] public float SpreadDegrees { get; private set; } = 2f;
        [field: SerializeField, Min(1)] public int MagazineSize { get; private set; } = 12;
        [field: SerializeField, Min(0f)] public float SecondsBetweenShots { get; private set; } = 0.25f;
        [field: SerializeField, Min(0.01f)] public float ReloadSeconds { get; private set; } = 1.4f;

        /// <summary>Item used up by reloading. None means unlimited spare rounds.</summary>
        [field: SerializeField] public ItemConfig Ammo { get; private set; }
    }
}

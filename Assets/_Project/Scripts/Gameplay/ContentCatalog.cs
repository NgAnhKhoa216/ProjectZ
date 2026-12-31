using System;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Gives items and weapons a small number, for network messages. Only add at the end: the order is
    /// the number. The setup menu keeps it complete.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Z/Content Catalog")]
    public sealed class ContentCatalog : ScriptableObject
    {
        /// <summary>The id of nothing.</summary>
        public const byte None = 0;

        [SerializeField] private ItemConfig[] items = Array.Empty<ItemConfig>();
        [SerializeField] private WeaponConfig[] weapons = Array.Empty<WeaponConfig>();

        public byte IdOf(ItemConfig item) => (byte)(Array.IndexOf(items, item) + 1);

        /// <summary>The item that puts a weapon in the hand, or null.</summary>
        public ItemConfig ItemOf(WeaponConfig weapon) => Array.Find(items, item => item != null && item.Weapon == weapon);

        /// <summary>The item that is worn as this protection, or null.</summary>
        public ItemConfig ItemOf(Gear gear) => Array.Find(items, item => item != null && item.Wears == gear);

        public byte IdOf(WeaponConfig weapon) => (byte)(Array.IndexOf(weapons, weapon) + 1);

        /// <summary>Null for None and for an unknown id.</summary>
        public ItemConfig ItemAt(byte id) => id >= 1 && id <= items.Length ? items[id - 1] : null;

        /// <summary>Null for None and for an unknown id.</summary>
        public WeaponConfig WeaponAt(byte id) => id >= 1 && id <= weapons.Length ? weapons[id - 1] : null;
    }
}

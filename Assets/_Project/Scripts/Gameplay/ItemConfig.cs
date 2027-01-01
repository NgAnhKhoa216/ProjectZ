using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One kind of item. Ammo and materials have no effect when used by hand.</summary>
    [CreateAssetMenu(menuName = "Project Z/Item Config")]
    public sealed class ItemConfig : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; } = "Item";
        [field: SerializeField] public Texture2D Picture { get; private set; }
        [field: SerializeField, Min(1)] public int MaxStack { get; private set; } = 5;
        [field: SerializeField, Min(0f)] public float HealthRestored { get; private set; }
        [field: SerializeField, Min(0f)] public float HungerRestored { get; private set; }
        [field: SerializeField, Min(0f)] public float ThirstRestored { get; private set; }

        /// <summary>What it does to one wound. Such an item takes a moment to use.</summary>
        [field: SerializeField] public Treatment Treats { get; private set; }

        /// <summary>Whether it treats all wounds at once.</summary>
        [field: SerializeField] public bool TreatsWholeBody { get; private set; }

        /// <summary>How long wounds hurt less.</summary>
        [field: SerializeField, Min(0f)] public float PainReliefSeconds { get; private set; }

        /// <summary>Of a car, as a part of a full tank and of its health. Used next to it or in it.</summary>
        [field: SerializeField, Range(0f, 1f)] public float FuelRestored { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float CarRepair { get; private set; }

        /// <summary>Played when it goes into the bag. Empty plays the general sound.</summary>
        [field: SerializeField] public SoundSet PickupSound { get; private set; } = new SoundSet(0.7f, 10f);

        /// <summary>Played when it is eaten, drunk, applied or equipped. Empty plays the general sound.</summary>
        [field: SerializeField] public SoundSet UseSound { get; private set; } = new SoundSet(0.8f, 14f);

        /// <summary>Weapon that using this item equips, or repairs when already owned.</summary>
        [field: SerializeField] public WeaponConfig Weapon { get; private set; }

        /// <summary>Protection that using this item puts on.</summary>
        [field: SerializeField] public Gear Wears { get; private set; }

        /// <summary>What it does when it is thrown. None for everything that is not thrown.</summary>
        [field: SerializeField] public ThrowKind Throws { get; private set; }

        /// <summary>What is seen on the ground, and in the hand and in the air when it is thrown. A weapon has its own.</summary>
        [field: SerializeField] public Mesh Model { get; private set; }

        /// <summary>Something large needs both hands and a quiet place. Everything else also works while walking.</summary>
        public bool NeedsRest => TreatsWholeBody || HealthRestored > 50f;

        /// <summary>Whether it is eaten, drunk or swallowed, and not put on a wound.</summary>
        public bool IsConsumed => Treats == Treatment.None && Weapon == null && Wears == Gear.None
            && (HungerRestored > 0f || ThirstRestored > 0f || PainReliefSeconds > 0f || HealthRestored > 0f);

        /// <summary>For a bag: the slots its owner has from then on. It is worn as soon as it is crafted.</summary>
        [field: SerializeField, Min(0)] public int BagSlots { get; private set; }
    }
}

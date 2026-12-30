using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    public enum WeaponKind
    {
        Gun,
        Melee
    }

    /// <summary>Tunable numbers of one weapon.</summary>
    [CreateAssetMenu(menuName = "Project Z/Weapon Config")]
    public sealed class WeaponConfig : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; } = "Pistol";
        [field: SerializeField] public WeaponKind Kind { get; private set; }

        /// <summary>Per pellet for a gun, per target for a melee weapon.</summary>
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 34f;

        [field: SerializeField, Min(0f)] public float Range { get; private set; } = 25f;

        /// <summary>Pause between shots or swings.</summary>
        [field: SerializeField, Min(0f)] public float SecondsBetweenShots { get; private set; } = 0.25f;

        /// <summary>Played per shot or swing. None is silent.</summary>
        [field: SerializeField] public AudioClip AttackSound { get; private set; }

        /// <summary>Variations that replace the attack sound when there are any.</summary>
        [field: SerializeField] public SoundSet AttackSounds { get; private set; } = new SoundSet(0.9f, 60f);

        /// <summary>Played when it is taken in hand. Empty plays the general sound.</summary>
        [field: SerializeField] public SoundSet DrawSound { get; private set; } = new SoundSet(0.8f, 12f);

        /// <summary>Pointing along z, with the grip at its origin.</summary>
        [field: SerializeField] public Mesh Model { get; private set; }

        [field: Header("Gun")]
        [field: SerializeField, Range(0f, 45f)] public float SpreadDegrees { get; private set; } = 2f;
        [field: SerializeField, Min(1)] public int Pellets { get; private set; } = 1;
        /// <summary>Zombies a bullet passes through before it stops in the next one.</summary>
        [field: SerializeField, Min(0)] public int Pierce { get; private set; }

        [field: SerializeField, Min(1)] public int MagazineSize { get; private set; } = 12;
        [field: SerializeField, Min(0.01f)] public float ReloadSeconds { get; private set; } = 1.4f;

        [field: SerializeField] public ReloadStyle ReloadStyle { get; private set; }

        /// <summary>What the left hand brings to the weapon: a magazine, a shell, or a fuel can.</summary>
        [field: SerializeField] public Mesh AmmoModel { get; private set; }

        /// <summary>Metres that the view moves towards the cursor while aiming.</summary>
        [field: SerializeField, Min(0f)] public float AimDistance { get; private set; } = 2.5f;

        /// <summary>Also makes everything larger while aiming.</summary>
        [field: SerializeField] public bool HasScope { get; private set; }

        /// <summary>How far zombies hear a shot. Melee weapons are silent.</summary>
        [field: SerializeField, Min(0f)] public float NoiseRange { get; private set; } = 22f;

        /// <summary>Played when a reload starts. Empty plays the general sound.</summary>
        [field: SerializeField] public SoundSet ReloadSound { get; private set; } = new SoundSet(0.8f, 14f);

        /// <summary>Item used up by reloading. None means unlimited spare rounds.</summary>
        [field: SerializeField] public ItemConfig Ammo { get; private set; }

        [field: Header("Melee")]
        [field: SerializeField, Range(0f, 360f)] public float ArcDegrees { get; private set; } = 90f;

        [field: SerializeField] public MeleeStyle MeleeStyle { get; private set; }

        /// <summary>The strong attack, compared with a normal one, and what it costs.</summary>
        [field: SerializeField, Min(1f)] public float StrongDamage { get; private set; } = 2.2f;
        [field: SerializeField, Min(0f)] public float StrongSeconds { get; private set; } = 0.45f;
        [field: SerializeField, Min(0f)] public float StrongStamina { get; private set; } = 28f;

        /// <summary>Speed and time with which it throws zombies back.</summary>
        [field: SerializeField, Min(0f)] public float StrongPush { get; private set; } = 5f;
        [field: SerializeField, Min(0f)] public float StaggerSeconds { get; private set; } = 1f;

        /// <summary>Damage factor for a crouching attacker against a target that has not noticed anyone.</summary>
        [field: SerializeField, Min(1f)] public float SneakMultiplier { get; private set; } = 4f;

        /// <summary>Strikes that one hit on a tree counts for. 0 cannot fell trees.</summary>
        [field: SerializeField, Min(0)] public int ChopPower { get; private set; }

        /// <summary>What a felled tree leaves.</summary>
        [field: SerializeField] public ItemConfig ChopItem { get; private set; }

        /// <summary>Hits until it breaks. 0 means it never breaks. For one with a motor, strikes until the tank is empty.</summary>
        [field: SerializeField, Min(0)] public int MaxHits { get; private set; }

        /// <summary>Cuts as long as the button is held, is heard like a gun, and needs fuel instead of breaking.</summary>
        [field: SerializeField] public bool IsMotor { get; private set; }

        /// <summary>Whether zombies hear an attack from NoiseRange metres.</summary>
        public bool IsLoud => Kind == WeaponKind.Gun || IsMotor;
    }
}

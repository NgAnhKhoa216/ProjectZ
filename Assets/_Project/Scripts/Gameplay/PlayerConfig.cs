using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Tunable player numbers.</summary>
    [CreateAssetMenu(menuName = "Project Z/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [field: SerializeField, Min(1f)] public float MaxHealth { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2.1f;
        [field: SerializeField, Min(1f)] public float SprintMultiplier { get; private set; } = 1.75f;

        /// <summary>A blade is lighter than a gun.</summary>
        [field: SerializeField, Min(1f)] public float MeleeSpeedMultiplier { get; private set; } = 1.06f;

        /// <summary>How far zombies hear sprinting. Walking is silent.</summary>
        [field: SerializeField, Min(0f)] public float SprintNoiseRange { get; private set; } = 8f;
        [field: SerializeField, Min(0.1f)] public float SecondsBetweenSprintNoises { get; private set; } = 0.5f;

        [field: SerializeField, Min(0f)] public float TurnDegreesPerSecond { get; private set; } = 270f;
        [field: SerializeField, Min(0f)] public float InteractRange { get; private set; } = 2f;

        /// <summary>From the middle of the body to the side of what is searched or picked up. Doors, windows and cars use the longer one.</summary>
        [field: SerializeField, Min(0f)] public float LootRange { get; private set; } = 1f;

        [field: Header("Walking slowly")]
        [field: SerializeField, Range(0.1f, 1f)] public float SlowWalkMultiplier { get; private set; } = 0.45f;

        /// <summary>How far zombies notice somebody who walks slowly, as a part of their normal range.</summary>
        [field: SerializeField, Range(0f, 1f)] public float SlowWalkDetectFactor { get; private set; } = 0.75f;

        [field: Header("Crouching")]
        [field: SerializeField, Range(0.1f, 1f)] public float CrouchSpeedMultiplier { get; private set; } = 0.5f;

        /// <summary>Body height while crouching, as a part of the standing height.</summary>
        [field: SerializeField, Range(0.4f, 1f)] public float CrouchHeight { get; private set; } = 0.7f;

        /// <summary>How far zombies notice a crouching player, as a part of their normal range.</summary>
        [field: SerializeField, Range(0f, 1f)] public float CrouchDetectFactor { get; private set; } = 0.5f;

        [field: Header("Aiming")]
        /// <summary>From raising the gun to a steady hand.</summary>
        [field: SerializeField, Min(0.01f)] public float AimSeconds { get; private set; } = 0.35f;

        /// <summary>Of the spread of the gun, with a steady hand.</summary>
        [field: SerializeField, Range(0f, 1f)] public float AimSpreadFactor { get; private set; } = 0.4f;

        /// <summary>On top of the spread of the gun, without aiming.</summary>
        [field: SerializeField, Range(0f, 45f)] public float HipSpreadDegrees { get; private set; } = 4f;
        /// <summary>How often a shot hits the head, from the hip and with a steady hand.</summary>
        [field: SerializeField, Range(0f, 1f)] public float HipHeadChance { get; private set; } = 0.07f;
        [field: SerializeField, Range(0f, 1f)] public float AimHeadChance { get; private set; } = 0.28f;
        [field: SerializeField, Range(0.1f, 1f)] public float AimSpeedMultiplier { get; private set; } = 0.5f;

        [field: Header("Jumping and climbing")]
        [field: SerializeField, Min(0f)] public float JumpHeight { get; private set; } = 1f;

        /// <summary>How far shots go to either side in the air, on top of the spread of the gun.</summary>
        [field: SerializeField, Range(0f, 90f)] public float AirSpreadDegrees { get; private set; } = 16f;

        /// <summary>Stronger than on Earth, or a jump feels like floating.</summary>
        [field: SerializeField, Min(1f)] public float Gravity { get; private set; } = 18f;

        /// <summary>Crates are up to 2 m high.</summary>
        [field: SerializeField, Min(0f)] public float MaxClimbHeight { get; private set; } = 2.05f;
        [field: SerializeField, Min(0.1f)] public float MinClimbSeconds { get; private set; } = 1.1f;
        [field: SerializeField, Min(0f)] public float ClimbSecondsPerMetre { get; private set; } = 0.95f;

        [field: SerializeField, Min(0.1f)] public float VaultSeconds { get; private set; } = 1.6f;

        /// <summary>Up to here somebody goes over a fence in one move.</summary>
        [field: SerializeField, Min(0f)] public float MaxVaultHeight { get; private set; } = 1.5f;

        [field: Header("Falling")]
        /// <summary>From the highest point of the jump. A window on the ground floor is harmless.</summary>
        [field: SerializeField, Min(0f)] public float SafeFall { get; private set; } = 2.5f;
        [field: SerializeField, Min(0f)] public float FallDamagePerMetre { get; private set; } = 18f;

        [field: Header("Stamina")]
        [field: SerializeField, Min(1f)] public float MaxStamina { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float StaminaDrainPerSecond { get; private set; } = 25f;
        [field: SerializeField, Min(0f)] public float StaminaRegenPerSecond { get; private set; } = 18f;
        [field: SerializeField, Min(0f)] public float StaminaRecoverThreshold { get; private set; } = 25f;
        [field: SerializeField, Min(0f)] public float JumpStamina { get; private set; } = 25f;

        /// <summary>From landing to the next jump. Climbing does not wait.</summary>
        [field: SerializeField, Min(0f)] public float JumpRestSeconds { get; private set; } = 0.8f;

        [field: Header("Needs")]
        [field: SerializeField, Min(1f)] public float MaxHunger { get; private set; } = 100f;
        [field: SerializeField, Min(1f)] public float SecondsToStarve { get; private set; } = 1500f;
        [field: SerializeField, Min(0f)] public float StarvingDamagePerSecond { get; private set; } = 1f;
        [field: SerializeField, Min(1f)] public float MaxThirst { get; private set; } = 100f;
        [field: SerializeField, Min(1f)] public float SecondsToDehydrate { get; private set; } = 1000f;
        [field: SerializeField, Min(0f)] public float DehydratedDamagePerSecond { get; private set; } = 2f;

        [field: Header("Wounds")]
        [field: SerializeField] public WoundTuning Wounds { get; private set; } = new WoundTuning();

        /// <summary>How long it takes to eat, to drink, and to swallow pills.</summary>
        [field: SerializeField, Min(0.1f)] public float EatSeconds { get; private set; } = 3.4f;
        [field: SerializeField, Min(0.1f)] public float DrinkSeconds { get; private set; } = 2.8f;
        [field: SerializeField, Min(0.1f)] public float SwallowSeconds { get; private set; } = 2.6f;

        /// <summary>To bandage, disinfect or splint something.</summary>
        [field: SerializeField, Min(0f)] public float TreatSeconds { get; private set; } = 2.2f;

        /// <summary>A part of the walking speed while treating a wound.</summary>
        [field: SerializeField, Range(0.1f, 1f)] public float TreatSpeedFactor { get; private set; } = 0.45f;

        /// <summary>How much further zombies notice somebody who bleeds.</summary>
        [field: SerializeField, Min(1f)] public float BleedingDetectFactor { get; private set; } = 1.25f;

        [field: Header("Cold, heat and illness")]
        [field: SerializeField] public BodyHeatTuning BodyHeat { get; private set; } = new BodyHeatTuning();

        /// <summary>How far zombies hear a cough.</summary>
        [field: SerializeField, Min(0f)] public float CoughNoise { get; private set; } = 9f;

        /// <summary>Below this part of the water, stamina comes back at half the speed.</summary>
        [field: SerializeField, Range(0f, 1f)] public float DryShare { get; private set; } = 0.25f;

        [field: Header("Knocked down")]
        /// <summary>To pour a can into a tank, or to repair an engine.</summary>
        [field: SerializeField, Min(0.1f)] public float ServiceSeconds { get; private set; } = 4f;

        [field: SerializeField] public BalanceTuning Balance { get; private set; } = new BalanceTuning();

        [field: SerializeField] public KnockdownTuning Knockdown { get; private set; } = new KnockdownTuning();

        [field: Header("Sleeping")]
        /// <summary>Health per second of the night, which passes faster.</summary>
        [field: SerializeField, Min(0f)] public float SleepHealing { get; private set; } = 0.35f;

        /// <summary>How hungry and thirsty somebody gets asleep, compared with awake.</summary>
        [field: SerializeField, Range(0f, 1f)] public float SleepNeedsFactor { get; private set; } = 0.35f;
        [field: SerializeField, Range(0f, 1f)] public float SleepDetectFactor { get; private set; } = 0.4f;

        [field: Header("Inventory")]
        /// <summary>Pockets only. Bags are crafted.</summary>
        [field: SerializeField, Range(1, 8)] public int InventorySlots { get; private set; } = 4;

        /// <summary>What is used without any weapon. Use one that never breaks.</summary>
        [field: SerializeField] public WeaponConfig StartingMelee { get; private set; }

        /// <summary>What somebody has with them.</summary>
        [Serializable]
        public sealed class Kit
        {
            [Tooltip("In the hand, or none.")]
            public WeaponConfig weapon;
            public RecipeConfig.Ingredient[] items = Array.Empty<RecipeConfig.Ingredient>();

            [Tooltip("In a box or on the ground next to the place where the game begins.")]
            public RecipeConfig.Ingredient[] nearby = Array.Empty<RecipeConfig.Ingredient>();
        }

        [Tooltip("In the order of ArrivalKind.")]
        [SerializeField] private Kit[] arrivalKits = Array.Empty<Kit>();

        [Tooltip("In the order of Role. The first one is for nobody.")]
        [SerializeField] private Kit[] roleKits = Array.Empty<Kit>();

        public IReadOnlyList<Kit> ArrivalKits => arrivalKits;
        public IReadOnlyList<Kit> RoleKits => roleKits;

        [SerializeField] private RecipeConfig[] recipes = Array.Empty<RecipeConfig>();

        [field: Header("Progression")]
        [field: SerializeField, Min(1)] public int FirstLevelCost { get; private set; } = 50;
        [field: SerializeField, Min(1f)] public float LevelCostGrowth { get; private set; } = 1.4f;

        /// <summary>Tells the setup menu whether these numbers are from an older balance.</summary>
        [SerializeField, HideInInspector] private int balanceVersion;

        public IReadOnlyList<RecipeConfig> Recipes => recipes;
    }
}

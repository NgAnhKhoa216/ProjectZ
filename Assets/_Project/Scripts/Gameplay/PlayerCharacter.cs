using System;
using System.Collections;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One survivor: applies a <see cref="PlayerIntent"/> to movement, weapons, needs and inventory.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerCharacter : MonoBehaviour, IDamageable, IInteractable
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private WeaponConfig weapon;

        [Tooltip("Chest-height point on the body axis. Shots start here, so the gun cannot poke through a wall.")]
        [SerializeField] private Transform shotOrigin;

        private const float MinAirTime = 0.12f;
        private const float NearDeathShare = 0.3f;

        private const float VisiblePain = 0.2f;

        private readonly Collider[] nearby = new Collider[96];
        private CharacterController controller;
        private Light flashlight;
        private float sprintNoiseLeft;
        private VerticalMotion vertical;

        // The climb going on. It takes no seconds while there is none.
        private Vector3 climbFrom;
        private Vector3 climbTo;
        private float climbSeconds;
        private float climbTime;
        private float climbTop;
        private float fallen;
        private float airTime;
        private bool hasJumped;
        private float jumpRestLeft;
        private float steadiness;
        private bool isShownReloading;

        // The box that is being searched, or null.
        private IInteractable searched;
        private float searchTime;

        // The item that is being used on a wound, or null. Without a part it only gives health.
        private ItemConfig treatItem;

        /// <summary>The box that holds what is being used, or null for the bag.</summary>
        private IContainer usedFrom;
        private BodyPart? treatPart;
        private float treatTime;
        private Knockdown knockdown;
        private Gear worn;

        private bool isSprinting;
        private bool isSleeping;
        private Vector3 besideBed;
        private IContainer storage;

        // The open box as the host reports it, on a guest's computer.
        private Inventory<ItemConfig> shownBox;

        // Of a teammate on a guest's computer, as the host reports it.
        private PlayerCondition? shownCondition;
        private Vehicle serviced;

        // Seconds of fire and of poisonous air that are left, until the next cough, and until the next throw.
        private float burnLeft;
        private float chokeLeft;
        private float untilCough;
        private float throwRest;
        private ItemConfig serviceItem;
        private float serviceTime;

        // Of a teammate, as the host reports it.
        private bool isShownClimbing;
        private bool isShownSearching;

        /// <summary>Raised for anything zombies can hear, with the place and how far it carries.</summary>
        public event Action<Vector3, float> NoiseMade;

        /// <summary>Raised when an item was used up: eaten, drunk, applied or equipped.</summary>
        public event Action<ItemConfig> ItemUsed;

        /// <summary>Raised when something leaves the hand, with the hand and the place where it lands.</summary>
        public event Action<ItemConfig, Vector3, Vector3> Thrown;

        public event Action<RecipeConfig> Crafted;
        public event Action Coughed;

        /// <summary>Raised with a short message for this player.</summary>
        public event Action<PlayerNotice> Noticed;

        public Health Health { get; private set; }
        public Stamina Stamina { get; private set; }
        public Need Hunger { get; private set; }
        public Need Thirst { get; private set; }
        public Wounds Wounds { get; private set; }
        public BodyHeat Heat { get; private set; }

        /// <summary>Whether there is so little water left that it shows.</summary>
        public bool IsDry => Thirst.Current < Thirst.Max * config.DryShare;
        public Inventory<ItemConfig> Inventory { get; private set; }
        public PlayerWeapons Weapons { get; private set; }
        public Experience Experience { get; private set; }
        public IReadOnlyList<RecipeConfig> Recipes => config.Recipes;
        public Vector3 ShotOrigin => shotOrigin.position;
        public bool IsCrouching { get; private set; }
        public bool IsLightOn => flashlight.enabled;
        public bool IsClimbing => climbSeconds > 0f || isShownClimbing;

        /// <summary>How long the climb takes that is going on, or for a teammate about.</summary>
        public float ClimbSeconds => climbSeconds > 0f ? climbSeconds : config.VaultSeconds;

        /// <summary>The one it climbs right now. Null for a teammate.</summary>
        private Ladder ladder;
        public bool IsOnLadder => Has(PlayerCondition.OnLadder, ladder != null);
        public bool IsGoingDown => ladder != null && ladder.IsTop;

        /// <summary>From the feet up to the edge, or 0 when only the host knows it.</summary>
        public float ClimbRise => climbSeconds > 0f ? climbTop - climbFrom.y : 0f;

        /// <summary>Jumping or falling. A small step down does not count.</summary>
        public bool IsAirborne { get; private set; }

        /// <summary>Holding up a gun for a more exact shot.</summary>
        public bool IsAiming { get; private set; }

        public bool IsReloading => isShownReloading || (Weapons.Current.Gun?.IsReloading ?? false);

        /// <summary>Climbing through a window.</summary>
        public bool IsVaulting { get; private set; }

        /// <summary>Whether it moves in a way that makes little noise.</summary>
        public bool IsCareful => IsCrouching || IsWalkingSlowly;
        public bool IsWalkingSlowly { get; private set; }

        /// <summary>How far the search of a box is, from 0 to 1.</summary>
        public float SearchProgress { get; private set; }

        /// <summary>Everybody in this game. Set by the session.</summary>
        public IReadOnlyList<PlayerCharacter> Team { get; set; }

        /// <summary>Set by the session itself.</summary>
        public GameSession Session { get; set; }

        /// <summary>On the ground with a last pistol, and dead unless somebody helps.</summary>
        public bool IsDown => Has(PlayerCondition.Down, knockdown.IsDown);

        private bool hasActed;

        /// <summary>What it does in the scene after the opening film, or null. Only shown at this computer.</summary>
        public ScenePose? Scene { get; set; }

        /// <summary>What this player learned with the points of the levels.</summary>
        public Skills Skills { get; } = new Skills();
        public int FreePoints => Skills.FreePoints(Experience.Level);

        /// <summary>What this player was before. None outside of co-op.</summary>
        public Role Role { get; private set; }
        private RoleTraits Traits => RoleTraits.Of(Role);

        /// <summary>Call before the game begins.</summary>
        public void TakeRole(Role role)
        {
            Role = role;
            ApplyTraits();
        }

        /// <summary>Copies the skills from the host.</summary>
        public void MirrorSkills(IReadOnlyList<byte> levels)
        {
            Skills.Mirror(levels);
            ApplyTraits();
        }

        private void ApplyTraits()
        {
            // The health of a guest comes from the host.
            if (Session == null || !Session.IsReplica) Health.SetMax(config.MaxHealth + Traits.Health + Skills.Health);
            Stamina.SetMax(config.MaxStamina + Skills.Stamina);
            Weapons.GunFactor = Traits.Gun * Skills.Gun;
            Weapons.MeleeFactor = Traits.Melee * Skills.Melee;
            Weapons.ReloadSpeed = Traits.Reload * Skills.Reload;
        }

        public bool IsSleeping => Has(PlayerCondition.Sleeping, isSleeping);

        /// <summary>Who decides about sleep. Set by the manager itself. Null in a scene without one.</summary>
        public RestManager Rest { get; set; }

        /// <summary>How much faster time goes for the needs and wounds of this player.</summary>
        public float TimeFactor { get; set; } = 1f;

        /// <summary>The slots of the storage box that this player has open, or null.</summary>
        public IReadOnlyList<ItemStack<ItemConfig>> OpenBox => shownBox != null ? shownBox.Slots : storage != null ? storage.Items.Slots : null;

        /// <summary>The car that this player sits in, or null.</summary>
        public Vehicle Car { get; private set; }

        /// <summary>Seconds until it is over, while down.</summary>
        public float DownSecondsLeft => knockdown.SecondsLeft;

        /// <summary>On fire, also for a moment after leaving the flames.</summary>
        public bool IsBurning => Has(PlayerCondition.Burning, burnLeft > 0f);

        public bool IsBleeding => Has(PlayerCondition.Bleeding, Wounds.IsBleeding);
        public float LimpLeft => shownCondition.HasValue ? Has(PlayerCondition.LimpsLeft, false) ? 0.7f : 0f : Wounds.Pain(BodyPart.LeftLeg);
        public float LimpRight => shownCondition.HasValue ? Has(PlayerCondition.LimpsRight, false) ? 0.7f : 0f : Wounds.Pain(BodyPart.RightLeg);

        /// <summary>Whether a wound shows. Legs have their own numbers.</summary>
        public bool Hurts(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return Has(PlayerCondition.HurtsHead, HurtsMuch(part));
                case BodyPart.Chest: return Has(PlayerCondition.HurtsChest, HurtsMuch(part));
                case BodyPart.Stomach: return Has(PlayerCondition.HurtsBelly, HurtsMuch(part));
                case BodyPart.LeftArm: return Has(PlayerCondition.HurtsArmLeft, HurtsMuch(part));
                case BodyPart.RightArm: return Has(PlayerCondition.HurtsArmRight, HurtsMuch(part));
                default: return false;
            }
        }

        private bool HurtsMuch(BodyPart part) => Wounds.Pain(part) > VisiblePain;

        /// <summary>Protection that this player has on.</summary>
        public Gear Worn => shownCondition.HasValue
            ? (Has(PlayerCondition.Vest, false) ? Gear.Vest : Gear.None) | (Has(PlayerCondition.Helmet, false) ? Gear.Helmet : Gear.None)
            : worn;

        /// <summary>0 for pockets, and then one more for each larger bag.</summary>
        public int BagLevel
        {
            get
            {
                if (shownCondition.HasValue) return (Has(PlayerCondition.BagLow, false) ? 1 : 0) + (Has(PlayerCondition.BagHigh, false) ? 2 : 0);
                int level = 0;
                foreach (RecipeConfig recipe in Recipes)
                {
                    if (recipe.Result.BagSlots > 0 && recipe.Result.BagSlots <= Inventory.Slots.Count) level++;
                }

                return level;
            }
        }

        /// <summary>Copies the protection of the player at this computer.</summary>
        public void MirrorWorn(Gear gear) => worn = gear;

        /// <summary>Everything about the wounds and the outfit that teammates can see.</summary>
        public PlayerCondition Condition
        {
            get
            {
                if (shownCondition.HasValue) return shownCondition.Value;
                var condition = PlayerCondition.None;
                if (knockdown.IsDown) condition |= PlayerCondition.Down;
                if (IsTreating) condition |= PlayerCondition.Treating;
                if (isSleeping) condition |= PlayerCondition.Sleeping;
                if (IsKneeling) condition |= PlayerCondition.Kneeling;
                if (Work == PlayerWork.Refueling) condition |= PlayerCondition.Refueling;
                if (Work == PlayerWork.Repairing) condition |= PlayerCondition.Repairing;
                if (Hurts(BodyPart.Head)) condition |= PlayerCondition.HurtsHead;
                if (Hurts(BodyPart.Chest)) condition |= PlayerCondition.HurtsChest;
                if (Hurts(BodyPart.Stomach)) condition |= PlayerCondition.HurtsBelly;
                if (Hurts(BodyPart.LeftArm)) condition |= PlayerCondition.HurtsArmLeft;
                if (Hurts(BodyPart.RightArm)) condition |= PlayerCondition.HurtsArmRight;
                if ((BagLevel & 1) != 0) condition |= PlayerCondition.BagLow;
                if ((BagLevel & 2) != 0) condition |= PlayerCondition.BagHigh;
                if ((worn & Gear.Vest) != 0) condition |= PlayerCondition.Vest;
                if ((worn & Gear.Helmet) != 0) condition |= PlayerCondition.Helmet;
                if (LimpLeft > VisiblePain) condition |= PlayerCondition.LimpsLeft;
                if (LimpRight > VisiblePain) condition |= PlayerCondition.LimpsRight;
                if (Wounds.IsBleeding) condition |= PlayerCondition.Bleeding;
                if (burnLeft > 0f) condition |= PlayerCondition.Burning;
                if (Work == PlayerWork.Freeing) condition |= PlayerCondition.Trapped;
                if (ladder != null) condition |= PlayerCondition.OnLadder;
                if (isGuarding) condition |= PlayerCondition.Guarding;
                if (balance.Footing == Footing.Staggered) condition |= PlayerCondition.Staggered;
                if (balance.Footing == Footing.Fallen) condition |= PlayerCondition.Fallen;
                if (Wounds.FindWorst(Treatment.Bandage).HasValue) condition |= PlayerCondition.NeedsBandage;
                if (Wounds.FindWorst(Treatment.Disinfect).HasValue) condition |= PlayerCondition.NeedsDisinfectant;
                if (Wounds.FindWorst(Treatment.Splint).HasValue) condition |= PlayerCondition.NeedsSplint;
                return condition;
            }
        }

        // What a teammate can do for this player.
        public string Verb => IsDown ? $"Help {DisplayName} up" : $"Treat {DisplayName}";
        public bool IsEmpty => false;
        public float Seconds => IsDown ? config.Knockdown.helpSeconds : config.TreatSeconds;

        /// <summary>Searching something that is too low to do it upright.</summary>
        public bool IsKneeling => Has(PlayerCondition.Kneeling, IsTreating ? !IsDown && UsedItem != null && !UsedItem.IsConsumed && UsedItem.NeedsRest
            : IsSearching && Work == PlayerWork.None && IsLow(ReachableLoot));

        private bool IsLow(IInteractable thing)
        {
            const float handHeight = 1.05f;
            if (thing is Carcass || thing is PlayerCharacter friend && friend.IsDown) return true;
            return thing is Component part && part.TryGetComponent(out Collider shape)
                && shape.bounds.max.y < transform.position.y + handHeight;
        }

        /// <summary>Using something on a wound. The progress is the one of a search.</summary>
        public bool IsTreating { get; private set; }

        /// <summary>What is being eaten, drunk or applied right now, or null.</summary>
        public ItemConfig UsedItem => treatItem != null ? treatItem : shownItem;
        private ItemConfig shownItem;

        /// <summary>Copies what the host says about it.</summary>
        public void MirrorUsed(ItemConfig item) => shownItem = item;

        /// <summary>How long it takes to use something.</summary>
        public float SecondsFor(ItemConfig item) => !item.IsConsumed ? config.TreatSeconds * Traits.Treat * (knockdown.IsDown ? config.Knockdown.aloneFactor : 1f)
            : item.HungerRestored > 0f ? config.EatSeconds : item.ThirstRestored > 0f ? config.DrinkSeconds : config.SwallowSeconds;

        public bool IsSearching => SearchProgress > 0f || isShownSearching;

        /// <summary>What this player can build on. Set by the manager itself. Null in a scene without one.</summary>
        public StructureManager Structures { get; set; }

        /// <summary>Where dropped items go. Set by the list itself. Null in a scene without one.</summary>
        public DroppedItems Drops { get; set; }

        /// <summary>Shown to teammates in co-op.</summary>
        public string DisplayName { get; set; } = "";

        /// <summary>How far zombies notice this player, as a part of their normal range.</summary>
        public float DetectFactor => (IsSleeping ? config.SleepDetectFactor : IsCrouching ? config.CrouchDetectFactor
            : IsWalkingSlowly ? config.SlowWalkDetectFactor : 1f) * (IsBleeding ? config.BleedingDetectFactor : 1f)
            * Session.Weather.SightFactor * Traits.Detect;

        public bool IsUnaware => false;
        public bool IsNearDeath => !Health.IsDead && (IsDown || Health.Current < Health.Max * NearDeathShare);

        /// <summary>With the weapon in hand.</summary>
        public float WalkSpeed =>
            config.MoveSpeed * Skills.Speed * Wounds.SpeedFactor * Heat.SpeedFactor * Session.Weather.WalkFactor * (Weapons.Current.Melee != null ? config.MeleeSpeedMultiplier : 1f);

        public float SprintSpeed => WalkSpeed * SprintFactor;
        private float SprintFactor => config.SprintMultiplier * Traits.Sprint;

        /// <summary>From skills and the role, as a part of the damage of the weapon in hand.</summary>
        public float DamageBonus => (Weapons.Current.Gun != null ? Weapons.GunFactor : Weapons.MeleeFactor) - 1f;

        public string BagName
        {
            get
            {
                foreach (RecipeConfig recipe in Recipes)
                {
                    if (recipe.Result.BagSlots == Inventory.Slots.Count) return recipe.Result.DisplayName;
                }

                return "Pockets";
            }
        }

        /// <summary>Whether a recipe makes sense now. Of the bags, only the next larger one does.</summary>
        public bool CanLearn(int index)
        {
            int slots = Recipes[index].Result.BagSlots;
            if (slots == 0) return true;
            if (slots <= Inventory.Slots.Count) return false;
            foreach (RecipeConfig other in Recipes)
            {
                int between = other.Result.BagSlots;
                if (between > Inventory.Slots.Count && between < slots) return false;
            }

            return true;
        }

        /// <summary>Closest box or carcass in reach that still holds something, or null.</summary>
        public IInteractable ReachableLoot { get; private set; }

        /// <summary>Everybody in the open scene.</summary>
        public static IReadOnlyList<PlayerCharacter> All => all;
        private static readonly List<PlayerCharacter> all = new List<PlayerCharacter>();

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            flashlight = GetComponentInChildren<Light>();
            flashlight.shadowNearPlane = 0.1f;
            flashlight.enabled = false;
            vertical = new VerticalMotion(config.Gravity, config.JumpHeight);
            Health = new Health(config.MaxHealth);
            Health.Died += OnDied;
            Health.Damaged += OnDamaged;
            Health.Rescue = GoDown;
            knockdown = new Knockdown(config.Knockdown);
            balance = new Balance(config.Balance);
            Stamina = new Stamina(config.MaxStamina, config.StaminaDrainPerSecond, config.StaminaRegenPerSecond,
                config.StaminaRecoverThreshold);
            Wounds = new Wounds(config.Wounds);
            Heat = new BodyHeat(config.BodyHeat);
            Hunger = new Need(config.MaxHunger, config.SecondsToStarve);
            Thirst = new Need(config.MaxThirst, config.SecondsToDehydrate);
            Inventory = new Inventory<ItemConfig>(config.InventorySlots, item => item.MaxStack);
            // Bare hands. What else there is depends on the arrival and the role.
            Weapons = new PlayerWeapons(transform, shotOrigin, Inventory, config.StartingMelee != null ? config.StartingMelee : weapon, Stamina.TrySpend);
            Weapons.ShotHeard += range => NoiseMade?.Invoke(transform.position, range);
            Weapons.TreeHit += Chop;
            Experience = new Experience(config.FirstLevelCost, config.LevelCostGrowth);
        }

        /// <summary>Advances this character by one tick.</summary>
        public void Simulate(in PlayerIntent intent, float deltaTime)
        {
            // The host only has teammates that it knows everything about.
            bool isOver = knockdown.Tick(deltaTime, Weapons.LastRounds > 0);
            if (!knockdown.IsDown) TickNeeds(deltaTime * TimeFactor);
            // More than is left, because on the ground nothing rescues any more.
            else if (isOver) Health.TakeDamage(Health.Current + 1f);
            TickHazards(deltaTime);
            // Only who stands on their feet can hold a guard, and TickGuard is the one place that says so.
            isGuarding = false;
            if (Health.IsDead) return;
            hasActed |= intent.Move != Vector3.zero || intent.Fire || intent.Interact;
            if (isSleeping)
            {
                Sleep(intent, deltaTime);
                return;
            }

            if (Car != null)
            {
                Ride(intent, deltaTime);
                return;
            }

            if (knockdown.IsDown)
            {
                SimulateDown(intent, deltaTime);
                return;
            }

            balance.Tick(deltaTime);
            if (balance.Footing == Footing.Fallen)
            {
                SetCrouching(false);
                flashlight.enabled = false;
                SimulateFallen(deltaTime);
                return;
            }

            TickTrap(deltaTime);
            PlayerIntent moving = intent;
            FaceWork(ref moving);
            TickGuard(intent, deltaTime);
            SetCrouching(moving.Crouch);
            flashlight.enabled = intent.Light;
            Move(moving, deltaTime);
            // A guest only predicts the movement. The host decides that it hurt.
            float fallDamage = (fallen - config.SafeFall) * config.FallDamagePerMetre;
            if (fallDamage > 0f && Health.TakeDamage(fallDamage)) Wounds.Fall(fallDamage, Roll);
            if (Health.IsDead || knockdown.IsDown) return;

            ReachableLoot = FindReachable();
            TickTreatment(intent, deltaTime);
            TickWork(intent, deltaTime);
            if (treatItem == null && Work == PlayerWork.None) TickSearch(intent, deltaTime);

            // Both hands are at the jaws.
            if (intent.UseSlot.HasValue && Work != PlayerWork.Freeing) UseSlot(intent.UseSlot.Value, intent.TreatPart, intent.AimPoint);
            TickStorage(intent);
            if (intent.MoveFrom.HasValue && intent.MoveTo.HasValue) MoveThing(intent.MoveFrom.Value, intent.MoveTo.Value);
            if (intent.DiscardSlot.HasValue) DiscardSlot(intent.DiscardSlot.Value);
            if (intent.Craft.HasValue) Craft(intent.Craft.Value);
            if (intent.RaiseSkill.HasValue && Skills.TryRaise(intent.RaiseSkill.Value, Experience.Level)) ApplyTraits();
            if (intent.Build.HasValue && Structures != null) Structures.Execute(this, intent.Build.Value);

            PlayerIntent armed = intent;
            // Both hands are busy.
            armed.Fire &= !isGuarding && balance.Footing != Footing.Staggered && !IsClimbing && !IsSearching && Work == PlayerWork.None && throwRest <= 0f;
            Weapons.Tick(armed, deltaTime);
        }

        /// <summary>
        /// Moves at once on a guest's computer, before the host answers. Only movement: the host decides
        /// everything else.
        /// </summary>
        public void PredictMovement(in PlayerIntent intent, float deltaTime)
        {
            if (Car != null) ReachableLoot = null;
            if (Health.IsDead || IsSleeping || Car != null) return;
            balance.Tick(deltaTime);
            isGuarding = false;
            if (balance.Footing == Footing.Fallen)
            {
                SimulateFallen(deltaTime);
                return;
            }

            // The host decides about everything but the speed.
            isGuarding = intent.Block && balance.Footing != Footing.Staggered && !IsDown;
            PlayerIntent moving = intent;
            FaceWork(ref moving);
            SetCrouching(moving.Crouch || IsDown);
            flashlight.enabled = intent.Light && !IsDown;
            Move(moving, deltaTime);
            ReachableLoot = IsDown ? null : FindReachable();
        }

        /// <summary>On the ground there is only crawling, the last pistol, and medicine.</summary>
        private void SimulateDown(in PlayerIntent intent, float deltaTime)
        {
            // Lowers the collider as well.
            SetCrouching(true);
            // One hand holds the gun, and the other one the body.
            flashlight.enabled = false;
            ReachableLoot = null;
            Move(intent, deltaTime);
            TickTreatment(intent, deltaTime);
            if (intent.UseSlot.HasValue) UseSlot(intent.UseSlot.Value, intent.TreatPart);

            PlayerIntent armed = intent;
            armed.Fire &= !IsTreating;
            armed.Reload = false;
            armed.SwitchWeapon = 0;
            Weapons.Tick(armed, deltaTime);
        }

        /// <summary>Called when a hit would kill. Returns the health for the last stand, or 0 to die.</summary>
        private float GoDown()
        {
            if (knockdown.IsDown) return 0f;
            WakeUp(false);
            LeaveCar();
            storage = null;
            knockdown.Begin();
            // A second blow can come before the next tick.
            isGuarding = false;
            // Whoever has no gun yet only finds a few bullets for the last one.
            bool hasGun = false;
            foreach (OwnedWeapon own in Weapons.Owned) hasGun |= own.Gun != null;
            Weapons.BeginLastStand(weapon, hasGun ? config.Knockdown.rounds : config.Knockdown.rounds / 2);
            StopSearch();
            StopTreatment();
            StopWork();
            return config.Knockdown.health;
        }

        private void StandUp()
        {
            if (!knockdown.IsDown) return;
            knockdown.StandUp();
            Weapons.EndLastStand();
            Wounds.StopBleeding();
            Health.Heal(config.Knockdown.healthAfterwards - Health.Current);
        }

        /// <summary>A teammate helps this player up, or uses medicine of their own.</summary>
        public bool Interact(PlayerCharacter helper)
        {
            if (IsDown)
            {
                StandUp();
                return true;
            }

            ItemConfig item = helper.FindMedicineFor(this);
            if (item == null || helper.Inventory.Take(item, 1) == 0) return true;
            Apply(item, Wounds.FindWorst(item.Treats));
            helper.ItemUsed?.Invoke(item);
            return true;
        }

        /// <summary>Something carried that helps a teammate, and a whole kit only when nothing else does.</summary>
        private ItemConfig FindMedicineFor(PlayerCharacter friend)
        {
            PlayerCondition condition = friend.Condition;
            var needs = Treatment.None;
            if ((condition & PlayerCondition.NeedsBandage) != 0) needs |= Treatment.Bandage;
            if ((condition & PlayerCondition.NeedsDisinfectant) != 0) needs |= Treatment.Disinfect;
            if ((condition & PlayerCondition.NeedsSplint) != 0) needs |= Treatment.Splint;
            if (needs == Treatment.None) return null;
            ItemConfig kit = null;
            foreach (ItemStack<ItemConfig> slot in Inventory.Slots)
            {
                if (slot.IsEmpty || (slot.Item.Treats & needs) == 0) continue;
                if (!slot.Item.TreatsWholeBody) return slot.Item;
                kit = slot.Item;
            }

            return kit;
        }

        /// <summary>Somebody on the ground first, then things, then a friend with a wound.</summary>
        private IInteractable FindReachable() =>
            FindFriend(friend => friend.IsDown) ?? FindReachableLoot() ?? FindFriend(friend => FindMedicineFor(friend) != null);

        private IInteractable FindFriend(Predicate<PlayerCharacter> needsHelp)
        {
            if (Team == null || Team.Count < 2) return null;
            foreach (PlayerCharacter friend in Team)
            {
                if (friend == this || friend.Health.IsDead || !needsHelp(friend)) continue;
                if (Vector3.Distance(friend.transform.position, transform.position) > config.InteractRange) continue;
                if (!Physics.Linecast(ShotOrigin, friend.ShotOrigin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return friend;
            }

            return null;
        }

        /// <summary>At night, without an open wound, and not while a zombie is after somebody.</summary>
        public void TryLieDown(Bed bed)
        {
            if (Rest == null || isSleeping) return;
            bed.GetPlace(out Vector3 feet, out Quaternion rotation);
            bool isTaken = false;
            foreach (PlayerCharacter other in Team) isTaken |= other.IsSleeping && Vector3.Distance(other.transform.position, feet) < 0.5f;
            if (!Rest.IsNight) Notice(PlayerNotice.NotTired);
            else if (isTaken) Notice(PlayerNotice.BedTaken);
            else if (Wounds.IsBleeding) Notice(PlayerNotice.StillBleeding);
            else if (Suffering.HasValue) Notice(Suffering.Value);
            else if (Rest.IsDangerNear(transform.position)) Notice(PlayerNotice.Danger);
            else if (Rest.IsCrowdNear(transform.position)) Notice(PlayerNotice.TooManyZombies);
            else
            {
                SetCrouching(false);
                IsAiming = false;
                storage = null;
                ReachableLoot = null;
                besideBed = transform.position;
                isSleeping = true;
                // It would stand on the bed and fall off.
                controller.enabled = false;
                transform.SetPositionAndRotation(feet, rotation);
            }
        }

        /// <summary>What lets nobody sleep, because it would kill them. Null when all is well.</summary>
        private PlayerNotice? Suffering => Thirst.IsEmpty ? PlayerNotice.TooThirsty
            : Hunger.IsEmpty ? PlayerNotice.TooHungry : Heat.IsFreezing ? PlayerNotice.TooColdToSleep : (PlayerNotice?)null;

        private void Sleep(in PlayerIntent intent, float deltaTime)
        {
            Health.Heal(config.SleepHealing * deltaTime * (TimeFactor > 1f ? TimeFactor : 0f));
            flashlight.enabled = false;
            if (Suffering.HasValue)
            {
                Notice(Suffering.Value);
                WakeUp(false);
            }
            else if (intent.Move != Vector3.zero || intent.Jump || intent.Interact || intent.Fire) WakeUp(false);
        }

        /// <param name="isRested">Whether the night is over, and not just the sleep.</param>
        public void WakeUp(bool isRested)
        {
            if (!isSleeping) return;
            isSleeping = false;
            TimeFactor = 1f;
            if (isRested) knockdown.Rest();
            Teleport(besideBed);
            controller.enabled = true;
        }

        /// <summary>Only the car calls it, once there is a seat.</summary>
        public void EnterCar(Vehicle car)
        {
            StopSearch();
            StopTreatment();
            SetCrouching(false);
            IsAiming = false;
            IsAirborne = false;
            isSprinting = false;
            storage = null;
            ReachableLoot = null;
            controller.enabled = false;
            Car = car;
        }

        private void LeaveCar()
        {
            if (Car == null) return;
            Vector3 exit = Car.FindExit(this);
            Car.Leave(this);
            Car = null;
            Teleport(exit);
            controller.enabled = true;
        }

        /// <summary>Off a motorbike that hit something.</summary>
        public void ThrowOff(float damage)
        {
            LeaveCar();
            if (Health.TakeDamage(damage * Armor.DamageFactor(worn))) Wounds.Fall(damage, Roll);
        }

        /// <summary>Copies from the host in which car this player sits, or null.</summary>
        public void MirrorCar(Vehicle car)
        {
            if (Car == car) return;
            if (car != null) EnterCar(car);
            else controller.enabled = !Health.IsDead;
            Car = car;
        }

        /// <summary>In a car there is only driving, eating and medicine.</summary>
        private void Ride(in PlayerIntent intent, float deltaTime)
        {
            flashlight.enabled = false;
            Stamina.Tick(deltaTime, false);
            if (intent.Interact && Car.CanGetOut)
            {
                LeaveCar();
                return;
            }

            // In a car these keys are for the car, and not for a direction in the world.
            if (Car.Driver == this) Car.Drive(intent.Move.z, intent.Move.x, intent.Crouch, intent.Light);
            TickTreatment(intent, deltaTime);
            if (intent.UseSlot.HasValue) UseSlot(intent.UseSlot.Value, intent.TreatPart);
        }

        /// <summary>What it does at a car right now.</summary>
        public PlayerWork Work { get; private set; }

        /// <summary>Copies the work of the player at this computer.</summary>
        public void MirrorWork(PlayerWork work) => Work = work;

        /// <summary>Whether this player would notice something that comes from there.</summary>
        public bool Watches(Vector3 place)
        {
            const float halfView = 70f;
            if (IsSearching || IsTreating || IsSleeping || IsDown || Work != PlayerWork.None || OpenBox != null) return false;
            Vector3 offset = place - transform.position;
            offset.y = 0f;
            return Vector3.Angle(transform.forward, offset) < halfView;
        }

        /// <summary>The bite of a snake.</summary>
        public void Poison()
        {
            if (Health.IsDead || IsDown) return;
            Wounds.Poison(Roll);
            Notice(PlayerNotice.Poisoned);
        }

        // ---- Balance and guard ----

        private Balance balance;
        private float shoveRest;
        private bool wasBlocking;

        /// <summary>How firmly this player stands. Of a teammate only what can be seen.</summary>
        public Footing Footing => !shownCondition.HasValue ? balance.Footing
            : Has(PlayerCondition.Fallen, false) ? Footing.Fallen : Has(PlayerCondition.Staggered, false) ? Footing.Staggered : Footing.Steady;

        public float FootingLeft => balance.Left;

        /// <summary>How far somebody has fallen and got up again after so many seconds.</summary>
        public (float Fall, float Rise) FallShareAt(float sinceBlow) => balance.ShareAt(sinceBlow);

        /// <summary>From 0 to 1 on the way from the blow to standing.</summary>
        public float FallProgress => 1f - balance.Left / balance.DownSeconds;

        /// <summary>Holds the weapon or the arms in the way.</summary>
        public bool IsGuarding => Has(PlayerCondition.Guarding, isGuarding);
        private bool isGuarding;

        public void MirrorFooting(Footing footing, float left) => balance.Mirror(footing, left);

        /// <summary>A zombie or an animal reaches this player. A guard can hold it back, and a hit can take the balance.</summary>
        /// <param name="attacker">Who it is.</param>
        /// <param name="amount">Of damage.</param>
        /// <param name="force">1 for a usual blow. More makes it harder to stay on the feet.</param>
        /// <returns>Whether it hurt.</returns>
        public bool TakeBlow(ZombieController attacker, float amount, float force)
        {
            BalanceTuning tuning = config.Balance;
            Vector3 way = attacker.transform.position - transform.position;
            way.y = 0f;
            bool isBehind = Vector3.Angle(transform.forward, way) > 100f;
            if (isGuarding && !IsDown && Vector3.Angle(transform.forward, way) <= tuning.guardAngle)
            {
                bool hasBareHands = Weapons.Current.Config.Model == null;
                if (Stamina.TrySpend(tuning.blockStamina * force * (hasBareHands ? tuning.bareHandsFactor : 1f)))
                {
                    attacker.Stagger(way.normalized * tuning.guardPush, tuning.guardStagger);
                    Weapons.Block();
                    return false;
                }

                // No strength left to hold it.
                isGuarding = false;
                balance.Stagger();
            }

            bool canFall = Car == null && !IsClimbing && !isSleeping && !knockdown.IsDown && knockdown.SafeLeft <= 0f && Session.Arrival == 0;
            TakeDamage(amount * (balance.Footing == Footing.Fallen ? tuning.lyingDamage : 1f));
            if (!canFall || Health.IsDead || knockdown.IsDown) return true;
            if (balance.Hit(Roll(), Roll(), isBehind, Stamina.IsExhausted, force * Session.Rules.ZombieForce)) DropEverything();
            return true;
        }

        private void DropEverything()
        {
            isGuarding = false;
            StopSearch();
            StopTreatment();
            if (Work != PlayerWork.Freeing) StopWork();
            storage = null;
            ReachableLoot = null;
        }

        /// <summary>On the ground there is nothing to do but to get up.</summary>
        private void SimulateFallen(float deltaTime)
        {
            ReachableLoot = null;
            Move(new PlayerIntent { AimPoint = transform.position + transform.forward }, deltaTime);
        }

        private void TickGuard(in PlayerIntent intent, float deltaTime)
        {
            shoveRest -= deltaTime;
            bool canHold = intent.Block && balance.Footing != Footing.Staggered && !IsClimbing && !IsSearching && !IsTreating && Work == PlayerWork.None && !IsReloading && throwRest <= 0f;
            bool isNew = canHold && !wasBlocking;
            wasBlocking = intent.Block;
            isGuarding = canHold;
            BalanceTuning tuning = config.Balance;
            if (!isNew || shoveRest > 0f || !Stamina.TrySpend(tuning.shoveStamina)) return;
            shoveRest = tuning.shoveRest;
            Weapons.Shove(tuning);
        }

        public void ToggleBox(IContainer box) => storage = storage == box ? null : box;

        private void TickStorage(in PlayerIntent intent)
        {
            // It can have been broken in the meantime.
            if (storage == null) return;
            const float margin = 0.8f;
            // An interface does not know that Unity has destroyed it.
            var place = (MonoBehaviour)storage;
            bool isGone = place == null || Vector3.Distance(place.transform.position, transform.position) > config.InteractRange + margin;
            if (intent.CloseBox || isGone)
            {
                storage = null;
                return;
            }

            if (intent.StoreSlot.HasValue) MoveStack(Inventory, storage.Items, intent.StoreSlot.Value);
            if (intent.TakeSlot.HasValue)
            {
                bool isAll = intent.TakeSlot.Value == PlayerIntent.TakeAll, hasRoom = true;
                for (int i = 0; i < storage.Items.Slots.Count; i++) if (isAll || i == intent.TakeSlot.Value) hasRoom &= MoveStack(storage.Items, Inventory, i);
                if (!hasRoom) Notice(PlayerNotice.BagFull);
            }

            if (intent.StoreSlot.HasValue || intent.TakeSlot.HasValue) storage.OnItemsMoved();
            // Nothing is left to look at. The inventory closes with it.
            if (intent.TakeSlot == PlayerIntent.TakeAll && storage.Items.IsEmpty) storage = null;
        }

        /// <summary>Moves what fits. Returns false when something had to stay.</summary>
        private static bool MoveStack(Inventory<ItemConfig> from, Inventory<ItemConfig> to, int index)
        {
            // From the network it can be any number.
            if (index < 0 || index >= from.Slots.Count || from.Slots[index].IsEmpty) return true;
            ItemStack<ItemConfig> stack = from.Slots[index];
            int left = to.Add(stack.Item, stack.Count);
            from.RemoveAt(index, stack.Count - left);
            return left == 0;
        }

        /// <summary>Copies the sleep of the player at this computer. The host also decides how they lie.</summary>
        public void MirrorSleep(bool isAsleep)
        {
            // A hit wakes up here too, before the host says so.
            if (isAsleep && !isSleeping) besideBed = transform.position;
            isSleeping = isAsleep;
        }

        /// <summary>Copies one slot of the open box. MirrorBoxClosed closes it.</summary>
        public void MirrorBoxSlot(int index, ItemConfig item, int count)
        {
            if (shownBox == null) shownBox = new Inventory<ItemConfig>(Storage.SlotCount, kind => kind.MaxStack);
            if (index < shownBox.Slots.Count) shownBox.MirrorSlot(index, item, count);
        }

        public void MirrorBoxClosed() => shownBox = null;

        private bool Has(PlayerCondition condition, bool own) =>
            shownCondition.HasValue ? (shownCondition.Value & condition) != 0 : own;

        /// <summary>Copies what the host says about a teammate.</summary>
        public void MirrorCondition(PlayerCondition condition)
        {
            shownCondition = condition;
            IsTreating = (condition & PlayerCondition.Treating) != 0;
            Work = (condition & PlayerCondition.Refueling) != 0 ? PlayerWork.Refueling : (condition & PlayerCondition.Repairing) != 0 ? PlayerWork.Repairing
                : (condition & PlayerCondition.Trapped) != 0 ? PlayerWork.Freeing : PlayerWork.None;
        }

        /// <summary>Copies the last stand of the player at this computer.</summary>
        public void MirrorKnockdown(bool isDown, float secondsLeft, int rounds)
        {
            knockdown.Mirror(isDown, secondsLeft, knockdown.Count);
            if (isDown) Weapons.BeginLastStand(weapon, rounds);
            else Weapons.EndLastStand();
        }

        /// <summary>Shifts the character a little, but not through walls. Returns how far it really went.</summary>
        public Vector3 Nudge(Vector3 offset)
        {
            Vector3 before = transform.position;
            if (!Health.IsDead && !IsClimbing && !IsSleeping && Car == null) controller.Move(offset);
            return transform.position - before;
        }

        private void Chop(ChopTree tree, WeaponConfig axe, bool isStrong)
        {
            const int strongFactor = 2;
            const float noise = 15f;
            MakeNoise(noise);
            Vector3 way = tree.transform.position - transform.position;
            way.y = 0f;
            if (tree.Strike(axe.ChopPower * (isStrong ? strongFactor : 1), way) && Drops != null) StartCoroutine(DropWood(tree.Foot, way.normalized, axe.ChopItem));
        }

        /// <summary>Along the trunk, once it lies there.</summary>
        private IEnumerator DropWood(Vector3 foot, Vector3 way, ItemConfig wood)
        {
            const float untilItLies = 1.5f;
            yield return new WaitForSeconds(untilItLies);
            foreach (float along in new[] { 1.2f, 2.5f, 3.8f }) Drops.Restore(wood, UnityEngine.Random.Range(1, 4), foot + way * along);
        }

        /// <summary>Puts the character somewhere else.</summary>
        public void Teleport(Vector3 position)
        {
            climbSeconds = 0f;
            IsVaulting = false;
            vertical.Land();
            PutAt(position);
        }

        private void PutAt(Vector3 position)
        {
            // The controller would otherwise overwrite the new position with its own.
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = wasEnabled;
        }

        /// <summary>Copies the host's pose of a teammate.</summary>
        public void MirrorPose(Vector3 position, Quaternion rotation, bool isCrouching, bool isLightOn,
            bool isClimbing, bool isVaulting, bool isSearching, bool isAirborne, bool isAiming, bool isReloading)
        {
            if (Health.IsDead) return;
            isShownClimbing = isClimbing;
            IsVaulting = isVaulting;
            IsAirborne = isAirborne;
            IsAiming = isAiming;
            isShownReloading = isReloading;
            isShownSearching = isSearching;
            SetCrouching(isCrouching);
            flashlight.enabled = isLightOn;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>What is saved of this player.</summary>
        public PlayerSave Describe(ContentCatalog catalog)
        {
            var save = new PlayerSave
            {
                name = DisplayName,
                place = GameSaver.ToSave(isSleeping ? besideBed : Car != null ? Car.FindExit(this) : transform.position),
                health = Health.Current, maxHealth = Health.Max,
                hunger = Hunger.Current, thirst = Thirst.Current,
                level = Experience.Level, points = Experience.Points
            };
            foreach (ItemStack<ItemConfig> slot in Inventory.Slots)
            {
                save.slots.Add(new StackSave { item = catalog.IdOf(slot.Item), count = slot.Count });
            }

            save.wounds.AddRange(Wounds.Parts);
            save.painRelief = Wounds.PainReliefLeft;
            save.wetness = Heat.Wetness;
            save.bodyTemperature = Heat.Temperature;
            save.sickness = Heat.Sickness;
            save.worn = worn;
            save.skills.AddRange(Skills.Levels);
            save.isDown = knockdown.IsDown;
            save.downLeft = knockdown.SecondsLeft;
            save.downCount = knockdown.Count;
            save.lastRounds = Weapons.LastRounds;
            foreach (OwnedWeapon owned in Weapons.Owned)
            {
                if (owned == Weapons.Current) save.currentWeapon = save.weapons.Count;
                save.weapons.Add(new WeaponSave
                {
                    weapon = catalog.IdOf(owned.Config), left = owned.Gun?.Rounds ?? owned.Melee.HitsLeft
                });
            }

            return save;
        }

        /// <summary>Goes on as a saved player. Call before anything else starts.</summary>
        public void Restore(PlayerSave save, ContentCatalog catalog)
        {
            Teleport(GameSaver.ToVector(save.place));
            Health.Mirror(save.health, save.maxHealth);
            Hunger.Mirror(save.hunger);
            Thirst.Mirror(save.thirst);
            Experience.Mirror(save.level, save.points);
            Skills.Mirror(save.skills);
            ApplyTraits();
            for (int i = 0; i < Mathf.Min(save.wounds.Count, Core.Wounds.PartCount); i++) Wounds.Mirror((BodyPart)i, save.wounds[i]);
            Wounds.RelievePain(save.painRelief);
            Heat.Mirror(save.wetness, save.bodyTemperature, save.sickness);
            worn = save.worn;
            knockdown.Mirror(save.isDown, save.downLeft, save.downCount);
            if (save.isDown) Weapons.BeginLastStand(weapon, save.lastRounds);
            Inventory.Grow(save.slots.Count);
            for (int i = 0; i < save.slots.Count; i++)
            {
                Inventory.MirrorSlot(i, catalog.ItemAt(save.slots[i].item), save.slots[i].count);
            }

            WeaponConfig hands = Weapons.Owned[0].Config;
            var owned = new List<(WeaponConfig, int, bool)> { (hands, 0, false) };
            int current = 0;
            for (int i = 0; i < save.weapons.Count; i++)
            {
                WeaponConfig config = catalog.WeaponAt(save.weapons[i].weapon);
                if (config == null || config == hands) continue;
                if (owned.Count <= PlayerWeapons.SlotCount)
                {
                    if (i == save.currentWeapon) current = owned.Count;
                    owned.Add((config, save.weapons[i].left, false));
                }
                // A file from before there were slots can have more.
                else if (catalog.ItemOf(config) is ItemConfig item && Inventory.Add(item, 1) != 0) tooMany.Add(item);
            }

            Weapons.Mirror(owned, current);
        }

        private readonly List<ItemConfig> tooMany = new List<ItemConfig>();

        /// <summary>Weapons of an old saved game that fit nowhere.</summary>
        public IReadOnlyList<ItemConfig> Leftover => tooMany;

        /// <summary>Gives somebody new their things.</summary>
        /// <param name="kit">Null gives nothing.</param>
        public void Give(PlayerConfig.Kit kit)
        {
            if (kit == null) return;
            foreach (RecipeConfig.Ingredient part in kit.items) if (part.item != null) Inventory.Add(part.item, part.count);
            if (kit.weapon != null) Weapons.Acquire(kit.weapon, out _);
        }

        public PlayerConfig Config => config;

        /// <summary>How somebody is after a crash, a night on the beach, or an explosion. Nobody dies of it.</summary>
        public void Suffer(ArrivalKind arrival)
        {
            const float crashHealth = 0.55f, beachThirst = 0.5f, smoke = 0.8f;
            switch (arrival)
            {
                case ArrivalKind.PlaneCrash:
                    Health.Mirror(Health.Max * crashHealth, Health.Max);
                    // None of these bleed any more, or the film alone would cost health.
                    Wounds.Mirror(BodyPart.LeftLeg, new Wound { kind = WoundKind.Fracture, healLeft = config.Wounds.fractureHealSeconds });
                    Wounds.Mirror(BodyPart.RightArm, new Wound { kind = WoundKind.Cut, healLeft = config.Wounds.cutHealSeconds });
                    Wounds.Mirror(BodyPart.Head, new Wound { kind = WoundKind.Scratch, healLeft = config.Wounds.scratchHealSeconds });
                    break;
                case ArrivalKind.Shipwreck:
                    Thirst.Mirror(Thirst.Max * beachThirst);
                    Heat.Mirror(1f, BodyHeat.Normal, 0f);
                    break;
                default:
                    // Coughs, which the dead hear, until it is over or a painkiller calms it.
                    Heat.Mirror(0f, BodyHeat.Normal, smoke);
                    Stamina.Mirror(0f, true);
                    break;
            }
        }

        /// <summary>Copies how far the host is with searching a box.</summary>
        public void MirrorSearch(float progress, bool isTreating)
        {
            SearchProgress = progress;
            IsTreating = isTreating;
        }

        /// <summary>Tells this player something. On a guest's computer it repeats the host.</summary>
        public void Notice(PlayerNotice notice) => Noticed?.Invoke(notice);

        /// <summary>Shows that the host's copy of this player used an item.</summary>
        public void ShowItemUsed(ItemConfig item) => ItemUsed?.Invoke(item);

        /// <summary>Shows that the host's copy of this player coughed.</summary>
        public void ShowCough() => Coughed?.Invoke();

        /// <summary>Shows that the host's copy of this player crafted something.</summary>
        public void ShowCrafted(RecipeConfig recipe) => Crafted?.Invoke(recipe);

        /// <summary>
        /// The key starts a search. Moving, shooting, getting hurt or pressing the key again stops it.
        /// </summary>
        private void TickSearch(in PlayerIntent intent, float deltaTime)
        {
            if (searched == null)
            {
                if (!intent.Interact || ReachableLoot == null) return;
                if (ReachableLoot.Seconds <= 0f)
                {
                    Take(ReachableLoot);
                    return;
                }

                searched = ReachableLoot;
                searchTime = 0f;
            }
            else if (intent.Interact || intent.Fire || intent.Move != Vector3.zero || ReachableLoot != searched)
            {
                StopSearch();
                return;
            }

            searchTime += deltaTime;
            SearchProgress = Mathf.Clamp01(searchTime / (searched.Seconds * (searched is PlayerCharacter ? Traits.Treat : Traits.Search)));
            if (SearchProgress < 1f) return;
            IInteractable box = searched;
            StopSearch();
            Take(box);
        }

        private void Take(IInteractable from)
        {
            if (!from.Interact(this)) Notice(PlayerNotice.BagFull);
        }

        private void StopSearch()
        {
            searched = null;
            SearchProgress = 0f;
        }

        private void OnDamaged(float amount)
        {
            // Hunger hurts a little all the time.
            if (amount < 1f) return;
            WakeUp(false);
            if (searched != null) StopSearch();
            StopWork();
            if (treatItem != null && treatItem.NeedsRest) StopTreatment();
        }

        private void OnDied()
        {
            StopSearch();
            StopTreatment();
            StopWork();
            LeaveCar();
            IsAiming = false;
            controller.enabled = false;
            transform.rotation *= Quaternion.Euler(-90f, 0f, 0f);
        }

        /// <summary>Moves the flashlight to its lens, but not into a wall or door, which it would shine through.</summary>
        public void PlaceLight(Vector3 lens)
        {
            // Further from a wall than the distance at which the light begins to see shadows.
            const float margin = 0.15f;
            Vector3 body = transform.position;
            body.y = lens.y;
            Vector3 way = lens - body;
            float reach = way.magnitude;
            if (Physics.Raycast(body, way, out RaycastHit wall, reach + margin, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                reach = Mathf.Max(0f, Mathf.Min(reach, wall.distance - margin));
            }

            flashlight.transform.position = body + way.normalized * reach;
        }

        /// <summary>The same for something at another place, such as an explosion.</summary>
        public void MakeNoise(Vector3 place, float range) => NoiseMade?.Invoke(place, range);

        /// <summary>Shows that the host's copy of this player threw something.</summary>
        public void ShowThrown(ItemConfig item, Vector3 from, Vector3 to) => Thrown?.Invoke(item, from, to);

        /// <summary>Stands in a fire. It goes on burning for a moment after leaving it.</summary>
        public void Ignite()
        {
            const float seconds = 2.2f, firstPain = 6f;
            if (Health.IsDead || Car != null || knockdown.SafeLeft > 0f || Session.Arrival != 0 && !hasActed) return;
            bool wasBurning = burnLeft > 0f;
            burnLeft = seconds;
            if (wasBurning) return;
            Notice(PlayerNotice.OnFire);
            TakeDamage(firstPain * Traits.Fire);
        }

        /// <summary>Copies from the host whether the player at this computer burns.</summary>
        public void MirrorBurning(bool isBurning) => burnLeft = isBurning ? 1f : 0f;

        /// <summary>Stands in a poisonous cloud.</summary>
        public void Choke()
        {
            if (Health.IsDead || Car != null && !Car.IsOpen || Session.Arrival != 0 && !hasActed) return;
            chokeLeft = 0.5f;
        }

        private void TickHazards(float deltaTime)
        {
            const float burning = 9f, choking = 6f, betweenCoughs = 1.7f;
            throwRest -= deltaTime;
            burnLeft -= deltaTime;
            chokeLeft -= deltaTime;
            untilCough -= deltaTime;
            // On the ground the time that is left is punishment enough.
            if (Health.IsDead || knockdown.IsDown) return;
            if (burnLeft > 0f) Health.TakeDamage(burning * Traits.Fire * deltaTime);
            if (chokeLeft <= 0f) return;
            Health.TakeDamage(choking * deltaTime);
            if (untilCough > 0f) return;
            untilCough = betweenCoughs;
            Coughed?.Invoke();
            MakeNoise(config.CoughNoise);
        }

        /// <summary>Lets everything within this many metres hear that somebody is here.</summary>
        public void MakeNoise(float range) => NoiseMade?.Invoke(transform.position, range);

        /// <summary>Somebody or something hit this player, which leaves a wound.</summary>
        public void TakeDamage(float amount)
        {
            // Nobody is bitten while the story of the arrival is told.
            if (Session.Arrival != 0 && !hasActed) return;
            if (knockdown.SafeLeft > 0f || (Car != null && Car.TryAbsorb(amount))) return;
            bool wasDown = knockdown.IsDown;
            amount *= Armor.DamageFactor(worn);
            if (Health.TakeDamage(amount) && !wasDown) Wounds.Attack(amount, Roll, worn);
        }

        /// <summary>How long it takes to get a leg out of a bear trap.</summary>
        public const float TrapSeconds = 5.5f;

        // The last trap. Whoever got out of it is safe until they walk away.
        private Vector3? trap;

        /// <summary>Its jaws close around a leg, and the player has to sit down and open them. The noise carries far.</summary>
        /// <returns>False when this trap does not catch the player.</returns>
        public bool StepIntoTrap(Vector3 place, float damage)
        {
            const float noise = 18f;
            if (trap.HasValue || Car != null || IsClimbing || isSleeping || knockdown.IsDown) return false;
            MakeNoise(noise);
            Notice(PlayerNotice.BearTrap);
            if (Health.TakeDamage(damage)) Wounds.Fall(damage, Roll);
            if (Health.IsDead || knockdown.IsDown) return true;
            StopSearch();
            StopTreatment();
            StopWork();
            storage = null;
            trap = place;
            serviceTime = 0f;
            Work = PlayerWork.Freeing;
            return true;
        }

        private void TickTrap(float deltaTime)
        {
            const float away = 1.3f;
            if (Work == PlayerWork.Freeing)
            {
                serviceTime += deltaTime;
                SearchProgress = Mathf.Clamp01(serviceTime / TrapSeconds);
                if (SearchProgress >= 1f) StopWork();
            }
            else if (trap.HasValue && Vector3.Distance(trap.Value, transform.position) > away) trap = null;
        }

        /// <summary>The leg holds the player back. The body shuffles until the foot and the trap are in one place.</summary>
        private void StayInTrap(ref PlayerIntent intent)
        {
            const float foot = 0.55f, pullSeconds = 0.9f;
            intent.Jump = intent.Interact = intent.Sprint = intent.Crouch = intent.Aim = false;
            intent.AimPoint = transform.position + transform.forward * 5f;
            intent.Move = Vector3.zero;
            if (!trap.HasValue || serviceTime > pullSeconds) return;
            Vector3 way = trap.Value - transform.forward * foot - transform.position;
            way.y = 0f;
            intent.Move = Vector3.ClampMagnitude(way * 2f, 0.35f);
        }

        private static float Roll() => UnityEngine.Random.value;

        private void TickNeeds(float deltaTime)
        {
            float needs = deltaTime * (isSleeping ? config.SleepNeedsFactor : 1f) * Session.Rules.Needs * Traits.Needs * Skills.Needs;
            bool hasMedicine = Wounds.PainReliefLeft > 0f;
            Health.TakeDamage(Heat.Tick(deltaTime, FeelSurroundings(), hasMedicine));
            Hunger.Tick(needs * Heat.HungerFactor);
            Thirst.Tick(needs * Heat.ThirstFactor);
            Stamina.RegenFactor = Wounds.StaminaFactor * Heat.StaminaFactor * (IsDry ? 0.5f : 1f);
            if (!isSleeping && Heat.TickCough(deltaTime, hasMedicine, Roll))
            {
                Coughed?.Invoke();
                MakeNoise(config.CoughNoise);
            }

            Health.TakeDamage(Wounds.Tick(deltaTime));
            if (Hunger.IsEmpty) Health.TakeDamage(config.StarvingDamagePerSecond * deltaTime);
            if (Thirst.IsEmpty) Health.TakeDamage(config.DehydratedDamagePerSecond * deltaTime);
        }

        private Surroundings FeelSurroundings() => new Surroundings
        {
            Temperature = Session.Weather.Temperature(Session.Clock.Hour),
            // Snow makes less wet than rain.
            Rain = Mathf.Max(Session.Weather.Rain, Session.Weather.Snowfall * 0.35f),
            Fire = Mathf.Max(Campfire.WarmthAt(transform.position), Hazards.WarmthAt(transform.position)),
            IsIndoors = Car != null && !Car.IsOpen || BuildingRoof.AreaAround(transform.position) > 0f,
            IsRunning = isSprinting,
            IsAsleep = isSleeping
        };

        private void SetCrouching(bool isCrouching)
        {
            if (IsCrouching == isCrouching) return;
            IsCrouching = isCrouching;
            // Lowers the collider and the point zombies look for too, so low cover hides a crouching player.
            // The controller remembers its middle, not its feet. Without starting over it would stand 28 cm too low
            // or too high for one frame, which is enough to be below the floor.
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.localScale = new Vector3(1f, isCrouching ? config.CrouchHeight : 1f, 1f);
            controller.enabled = wasEnabled;
        }

        private void Move(in PlayerIntent intent, float deltaTime)
        {
            // Clamped here, not in the input code: an intent from the network is not trusted.
            Vector3 move = Vector3.ClampMagnitude(new Vector3(intent.Move.x, 0f, intent.Move.z), 1f);
            IsWalkingSlowly = intent.Walk && !intent.Sprint && !IsCrouching;
            IsAiming = intent.Aim && Weapons.Current.Gun != null && !IsClimbing && !IsSearching;
            steadiness = Mathf.MoveTowards(steadiness, IsAiming ? 1f : 0f, deltaTime / config.AimSeconds);
            bool sprinting = Stamina.Tick(deltaTime, intent.Sprint && balance.Footing == Footing.Steady && !isGuarding && !IsDown && !IsTreating && Wounds.CanSprint && !IsCrouching && !IsAiming && move != Vector3.zero);
            isSprinting = sprinting;
            float factor = sprinting ? SprintFactor : IsCrouching ? config.CrouchSpeedMultiplier
                : IsWalkingSlowly ? config.SlowWalkMultiplier : 1f;
            float speed = IsDown ? config.Knockdown.crawlSpeed : WalkSpeed * (IsAiming ? Mathf.Min(factor, config.AimSpeedMultiplier) : factor);
            if (IsTreating) speed *= config.TreatSpeedFactor;
            if (!IsDown) speed *= balance.SpeedFactor * (isGuarding ? config.Balance.guardSpeed : 1f);
            fallen = 0f;
            if (vertical.IsGrounded && !IsClimbing && !IsDown && !TryStartLadder(intent) && !TryStartVault(intent) && intent.Jump) TryStartClimb(move);
            if (IsClimbing)
            {
                airTime = 0f;
                Climb(deltaTime);
            }
            else
            {
                Vector3 step = move * (speed * deltaTime);
                bool isJumping = intent.Jump && !IsDown && vertical.IsGrounded && jumpRestLeft <= 0f
                    && Stamina.TrySpend(config.JumpStamina);
                step.y = vertical.Tick(deltaTime, isJumping);
                float wanted = step.y;
                (float rise, bool isFree) = Headroom.Limit(transform.position.y, wanted, BuildingRoof.FeetLimitAt(transform.position), BuildingRoof.FeetLimitAt(transform.position + step));
                step = isFree ? new Vector3(step.x, rise, step.z) : Vector3.up * rise;
                CollisionFlags touched = controller.Move(step);
                fallen = vertical.Moved((touched & CollisionFlags.Below) != 0, (touched & CollisionFlags.Above) != 0 || rise < wanted,
                    transform.position.y);
                airTime = vertical.IsGrounded ? 0f : isJumping ? MinAirTime : airTime + deltaTime;
                hasJumped |= isJumping;
                jumpRestLeft -= deltaTime;
                if (hasJumped && vertical.IsGrounded)
                {
                    hasJumped = false;
                    jumpRestLeft = config.JumpRestSeconds;
                }
            }

            IsAirborne = airTime >= MinAirTime;
            Weapons.HeadChance = Mathf.Lerp(config.HipHeadChance, config.AimHeadChance, steadiness);
            Weapons.SpreadFactor = Mathf.Lerp(1f, config.AimSpreadFactor, steadiness) * Traits.Spread;
            Weapons.ExtraSpread = (IsAirborne ? config.AirSpreadDegrees : 0f) + config.HipSpreadDegrees * (1f - steadiness)
                + Wounds.SpreadDegrees + Heat.SpreadDegrees;

            sprintNoiseLeft -= deltaTime;
            if (sprinting && sprintNoiseLeft <= 0f)
            {
                sprintNoiseLeft = config.SecondsBetweenSprintNoises;
                NoiseMade?.Invoke(transform.position, config.SprintNoiseRange);
            }

            Vector3 aim = ladder != null ? ladder.Direction : intent.AimPoint - transform.position;
            aim.y = 0f;
            transform.rotation = Quaternion.Euler(0f, Turning.Next(transform.eulerAngles.y, aim.x, aim.z, move.x, move.z,
                config.TurnDegreesPerSecond, deltaTime), 0f);
        }

        /// <summary>
        /// Goes through a window in reach: with the jump key, and with the interact key once the glass is out.
        /// </summary>
        private bool TryStartVault(in PlayerIntent intent)
        {
            if (!(ReachableLoot is WindowPane window)) return false;
            if (!intent.Jump && !(intent.Interact && window.IsBroken)) return false;
            if (!window.TryGetOtherSide(transform.position, out Vector3 landing)) return false;

            Vector3 way = landing - transform.position;
            way.y = 0f;
            // The jump key can also mean something that is next to the window.
            if (!intent.Interact && Vector3.Dot(way.normalized, transform.forward) < 0.3f) return false;
            if (!Ledge.HasRoom(controller, transform.position, landing, way.normalized, way.magnitude)) return false;

            window.Smash();
            StartVault(landing.y, Ledge.TryFindFloor(controller, landing, out Vector3 floor) ? floor : landing);
            return true;
        }

        private bool TryStartLadder(in PlayerIntent intent)
        {
            if (!(ReachableLoot is Ladder found) || !intent.Jump && !intent.Interact) return false;
            ladder = found;
            climbFrom = transform.position;
            climbTime = 0f;
            climbSeconds = LadderPath.SecondsFor(found.Height);
            return true;
        }

        private void StartVault(float top, Vector3 landing)
        {
            IsVaulting = true;
            climbFrom = transform.position;
            climbTo = landing;
            climbTop = top;
            climbTime = 0f;
            climbSeconds = config.VaultSeconds;
        }

        private void TryStartClimb(Vector3 move)
        {
            Vector3 direction = move == Vector3.zero ? transform.forward : move.normalized;
            if (!Ledge.TryFind(controller, direction, config.MaxClimbHeight, out climbTo)) return;
            // Up the wall and through the roof.
            if (climbTo.y > BuildingRoof.FeetLimitAt(climbTo)) return;
            WindowPane.SmashAt(climbTo);
            // Something thin, such as a fence, is not a place to stand on.
            if (climbTo.y - transform.position.y <= config.MaxVaultHeight
                && Ledge.TryFindFarSide(controller, climbTo, direction, out Vector3 far))
            {
                StartVault(climbTo.y, far);
                return;
            }

            climbTop = climbTo.y;
            climbFrom = transform.position;
            climbTime = 0f;
            climbSeconds = Mathf.Max(config.MinClimbSeconds, (climbTo.y - climbFrom.y) * config.ClimbSecondsPerMetre);
        }

        private void Climb(float deltaTime)
        {
            climbTime += deltaTime;
            float share = Mathf.Clamp01(climbTime / climbSeconds);
            if (ladder != null)
            {
                // First to the place where the ladder begins.
                PutAt(Vector3.Lerp(climbFrom, ladder.PlaceAt(share), Mathf.SmoothStep(0f, 1f, share / 0.08f)));
                if (share < 1f) return;
                ladder = null;
                climbSeconds = 0f;
                vertical.Land();
                return;
            }

            (float forward, float height) = ClimbPath.At(share, climbFrom.y, climbTop, climbTo.y);
            Vector3 position = Vector3.Lerp(climbFrom, climbTo, forward);
            position.y = height;
            PutAt(position);
            if (share < 1f) return;
            climbSeconds = 0f;
            IsVaulting = false;
            vertical.Land();
        }

        private IInteractable FindReachableLoot()
        {
            IInteractable nearest = null;
            float nearestDistance = float.PositiveInfinity;
            int count = Physics.OverlapSphereNonAlloc(transform.position, config.InteractRange, nearby,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (!nearby[i].TryGetComponent(out IInteractable loot) || loot.IsEmpty) continue;
                if (!(loot is Door || loot is WindowPane || loot is Vehicle) && !IsWithinReach(nearby[i])) continue;

                float distance = Vector3.Distance(transform.position, nearby[i].transform.position);
                // A box below a window is meant more often than the window.
                if (loot is WindowPane) distance += config.InteractRange;
                if (distance >= nearestDistance || IsBehindWall(nearby[i])) continue;
                nearest = loot;
                nearestDistance = distance;
            }

            return nearest;
        }

        /// <summary>Along the ground, because something can hang on a wall.</summary>
        private bool IsWithinReach(Collider loot)
        {
            Vector3 offset = loot.bounds.ClosestPoint(transform.position) - transform.position;
            offset.y = 0f;
            return offset.magnitude <= config.LootRange;
        }

        private bool IsBehindWall(Collider loot) =>
            Physics.Linecast(ShotOrigin, loot.bounds.center, out RaycastHit hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider != loot;

        /// <summary>Whether it can throw something at the moment. A guest asks the host, who asks this again.</summary>
        public bool CanThrow => Car == null && !IsDown && !IsClimbing && !IsSleeping && !IsTreating && !Health.IsDead && Work == PlayerWork.None && throwRest <= 0f;

        private void Throw(int index, ItemConfig item, Vector3 aim)
        {
            if (!CanThrow)
            {
                if (Car != null) Notice(PlayerNotice.GetOutFirst);
                return;
            }

            StopSearch();
            throwRest = Throwing.RestSeconds;
            Inventory.RemoveAt(index, 1);
            Hazards.Aim(this, aim, true, out Vector3 from, out Vector3 to);
            Thrown?.Invoke(item, from, to);
        }

        /// <summary>Uses something in the bag, or in the open box without taking it first.</summary>
        private void UseSlot(int place, BodyPart? part, Vector3 aim = default)
        {
            if (treatItem != null || Work != PlayerWork.None || !FindSlot(place, out Inventory<ItemConfig> from, out int index) || from.Slots[index].IsEmpty) return;

            ItemConfig item = from.Slots[index].Item;
            usedFrom = from == Inventory ? null : storage;
            // On the ground only what stops the bleeding.
            if (knockdown.IsDown && (item.Treats & Treatment.Bandage) == 0) return;
            if (item.Throws != ThrowKind.None)
            {
                // The throw key only knows the bag.
                if (usedFrom == null) Throw(index, item, aim);
                return;
            }

            if (item.FuelRestored > 0f || item.CarRepair > 0f)
            {
                UseOnCar(item);
                return;
            }

            if (item.Treats != Treatment.None)
            {
                StartTreatment(item, part);
                return;
            }

            if (item.IsConsumed)
            {
                // Something that would change nothing is kept.
                if (WouldHelp(item)) StartUsing(item, null);
                return;
            }

            // Single | on purpose: both must run.
            WeaponConfig replaced = null;
            bool used = (item.Weapon != null && Weapons.Acquire(item.Weapon, out replaced))
                | (worn & item.Wears) != item.Wears;
            if (!used) return;
            worn |= item.Wears;
            from.RemoveAt(index, 1);
            // Into the place that just got free.
            if (replaced != null && Session.Catalog.ItemOf(replaced) is ItemConfig back) from.Add(back, 1);
            usedFrom?.OnItemsMoved();
            ItemUsed?.Invoke(item);
        }

        /// <summary>Drags something from one place to another. Whatever is there comes back the same way.</summary>
        private void MoveThing(int from, int to)
        {
            if (from == to) return;
            bool isFromSlot = FindSlot(from, out Inventory<ItemConfig> source, out int first), isToSlot = FindSlot(to, out Inventory<ItemConfig> target, out int second);
            if (isFromSlot && isToSlot) source.Move(first, target, second);
            else if (isFromSlot && ItemPlace.IsWorn(to)) PutOn(source, first, to);
            else if (ItemPlace.IsWorn(from) && ItemPlace.IsWorn(to))
            {
                if (from < ItemPlace.Head && to < ItemPlace.Head) Weapons.SwapSlots();
            }
            else if (ItemPlace.IsWorn(from))
            {
                // Onto something that fits there: they change places.
                if (isToSlot && !target.Slots[second].IsEmpty && Fits(target.Slots[second].Item, from)) PutOn(target, second, from);
                else if (isToSlot || to == ItemPlace.AnyInBag || to == ItemPlace.Below) TakeOff(from, to, isToSlot ? target : null, second);
            }

            storage?.OnItemsMoved();
        }

        /// <summary>The slot of the bag or of the open box at a place. From the network it can be any number.</summary>
        private bool FindSlot(int place, out Inventory<ItemConfig> items, out int index)
        {
            items = ItemPlace.IsBag(place) ? Inventory : ItemPlace.IsBox(place) ? storage?.Items : null;
            index = ItemPlace.IsBox(place) ? place - ItemPlace.Box : place;
            return items != null && index < items.Slots.Count;
        }

        /// <summary>What is worn or carried ready at a place, or null.</summary>
        public ItemConfig WornAt(int place)
        {
            if (place >= ItemPlace.Weapon && place < ItemPlace.Head)
            {
                OwnedWeapon weapon = Weapons.InSlot(place - ItemPlace.Weapon);
                return weapon == null ? null : Session.Catalog.ItemOf(weapon.Config);
            }

            Gear gear = GearAt(place);
            return gear != Gear.None && (Worn & gear) != 0 ? Session.Catalog.ItemOf(gear) : null;
        }

        private static Gear GearAt(int place) => place == ItemPlace.Head ? Gear.Helmet : place == ItemPlace.Torso ? Gear.Vest : Gear.None;

        private static bool Fits(ItemConfig item, int place) =>
            place < ItemPlace.Head ? item.Weapon != null && place < ItemPlace.Weapon + PlayerWeapons.SlotCount : item.Wears != Gear.None && item.Wears == GearAt(place);

        private void PutOn(Inventory<ItemConfig> from, int index, int place)
        {
            ItemConfig item = from.Slots[index].Item;
            if (item == null || !Fits(item, place)) return;
            ItemConfig back = null;
            if (item.Weapon != null)
            {
                if (Weapons.Has(item.Weapon))
                {
                    // The same one again only repairs it.
                    if (!Weapons.Acquire(item.Weapon, out _)) return;
                }
                else
                {
                    WeaponConfig replaced = Weapons.Put(place - ItemPlace.Weapon, item.Weapon);
                    back = replaced == null ? null : Session.Catalog.ItemOf(replaced);
                }
            }
            else
            {
                if ((worn & item.Wears) != 0) return;
                worn |= item.Wears;
            }

            from.RemoveAt(index, 1);
            if (back != null) from.MirrorSlot(index, back, 1);
            ItemUsed?.Invoke(item);
        }

        private void TakeOff(int place, int to, Inventory<ItemConfig> target, int slot)
        {
            ItemConfig item = WornAt(place);
            if (item == null) return;
            if (target != null && target.Slots[slot].IsEmpty) target.MirrorSlot(slot, item, 1);
            else if (target == null && to == ItemPlace.Below && storage == null)
            {
                if (Drops == null) return;
                Drops.Drop(this, item, 1);
            }
            else if ((target ?? (to == ItemPlace.Below ? storage.Items : Inventory)).Add(item, 1) != 0)
            {
                Notice(PlayerNotice.BagFull);
                return;
            }

            if (place < ItemPlace.Head) Weapons.Stow(place - ItemPlace.Weapon);
            else worn &= ~GearAt(place);
        }

        /// <summary>Takes one of what was used from where it was. False when it is gone.</summary>
        private bool TakeUsed(ItemConfig item)
        {
            if (usedFrom == null) return Inventory.Take(item, 1) > 0;
            // An interface does not know that Unity has destroyed it.
            if ((MonoBehaviour)usedFrom == null || usedFrom.Items.Take(item, 1) == 0) return false;
            usedFrom.OnItemsMoved();
            return true;
        }

        private void UseOnCar(ItemConfig item)
        {
            Vehicle car = Car != null ? Car : Vehicle.FindNear(transform.position, config.InteractRange);
            if (Car != null)
            {
                Notice(PlayerNotice.GetOutFirst);
                return;
            }

            if (car != null && car.Needs(item))
            {
                StopSearch();
                StopTreatment();
                serviced = car;
                serviceItem = item;
                serviceTime = 0f;
                Work = item.FuelRestored > 0f ? PlayerWork.Refueling : PlayerWork.Repairing;
                return;
            }

            // A can also fills a chainsaw, when no car needs it.
            if (item.FuelRestored <= 0f || !Weapons.Refuel())
            {
                Notice(car == null ? PlayerNotice.NoCar : PlayerNotice.CarIsFine);
                return;
            }

            TakeUsed(item);
            ItemUsed?.Invoke(item);
        }

        /// <summary>Pours or hammers for a while. Walking away, shooting or getting hurt stops it, and then nothing is used up.</summary>
        private void TickWork(in PlayerIntent intent, float deltaTime)
        {
            if (Work == PlayerWork.None || Work == PlayerWork.Freeing) return;
            bool isGone = serviced == null || serviced.DistanceTo(transform.position) > config.InteractRange || serviced.Driver != null;
            if (isGone || intent.Fire || intent.Interact || intent.Jump || intent.Move != Vector3.zero || knockdown.IsDown)
            {
                StopWork();
                return;
            }

            serviceTime += deltaTime;
            SearchProgress = Mathf.Clamp01(serviceTime / Mathf.Max(0.1f, config.ServiceSeconds * Traits.Repair));
            if (SearchProgress < 1f) return;
            Vehicle car = serviced;
            ItemConfig item = serviceItem;
            StopWork();
            // It can have been dropped in the meantime.
            if (!TakeUsed(item)) return;
            car.Service(item, Traits.RepairShare);
            ItemUsed?.Invoke(item);
        }

        private void StopWork()
        {
            if (Work == PlayerWork.None) return;
            Work = PlayerWork.None;
            serviced = null;
            SearchProgress = 0f;
        }

        /// <summary>Whoever works on a car looks at it, wherever the pointer is.</summary>
        private void FaceWork(ref PlayerIntent intent)
        {
            if (Work == PlayerWork.None) return;
            if (Work == PlayerWork.Freeing)
            {
                StayInTrap(ref intent);
                return;
            }

            Vehicle car = Vehicle.FindNear(transform.position, config.InteractRange);
            if (car != null) intent.AimPoint = car.TankFor(transform.position);
        }

        private void StartTreatment(ItemConfig item, BodyPart? part)
        {
            // The part can come from the network, or have healed since the click.
            if (!knockdown.IsDown && part.HasValue && ((int)part.Value >= Core.Wounds.PartCount || !Wounds.CanTreat(part.Value, item.Treats))) return;
            part = part ?? Wounds.FindWorst(item.Treats);
            bool givesHealth = item.HealthRestored > 0f && Health.Current < Health.Max;
            if (!part.HasValue && !givesHealth && !knockdown.IsDown) return;
            StartUsing(item, part);
        }

        private bool WouldHelp(ItemConfig item) => item.HealthRestored > 0f && Health.Current < Health.Max || item.HungerRestored > 0f && Hunger.Current < Hunger.Max
            || item.ThirstRestored > 0f && Thirst.Current < Thirst.Max || item.PainReliefSeconds > 0f && (Wounds.HasAny || Heat.IsSick);

        private void StartUsing(ItemConfig item, BodyPart? part)
        {
            StopSearch();
            StopWork();
            treatItem = item;
            treatPart = part;
            treatTime = 0f;
        }

        /// <summary>
        /// Shooting stops it, and then nothing is used up. Moving only slows down, except on the ground or with
        /// something that needs rest. Getting hurt also stops only the latter.
        /// </summary>
        private void TickTreatment(in PlayerIntent intent, float deltaTime)
        {
            if (treatItem == null) return;
            bool mustRest = treatItem.NeedsRest || knockdown.IsDown;
            if (intent.Fire || intent.Interact || intent.Jump || mustRest && intent.Move != Vector3.zero)
            {
                StopTreatment();
                return;
            }

            treatTime += deltaTime;
            IsTreating = true;
            SearchProgress = Mathf.Clamp01(treatTime / Mathf.Max(0.01f, SecondsFor(treatItem)));
            if (SearchProgress < 1f) return;

            ItemConfig item = treatItem;
            BodyPart? part = treatPart;
            StopTreatment();
            // It can have been dropped in the meantime.
            if (!TakeUsed(item)) return;
            if (item.IsConsumed) Consume(item);
            else Apply(item, part);
            ItemUsed?.Invoke(item);
        }

        private void Consume(ItemConfig item)
        {
            Health.Heal(item.HealthRestored * Traits.Healing);
            Hunger.Restore(item.HungerRestored);
            Thirst.Restore(item.ThirstRestored);
            if (item.PainReliefSeconds > 0f) Wounds.RelievePain(item.PainReliefSeconds);
        }

        private void Apply(ItemConfig item, BodyPart? part)
        {
            StandUp();
            Health.Heal(item.HealthRestored * Traits.Healing);
            for (int i = 0; i < Core.Wounds.PartCount; i++)
            {
                if (item.TreatsWholeBody || (part.HasValue && i == (int)part.Value)) Wounds.Treat((BodyPart)i, item.Treats);
            }
        }

        private void StopTreatment()
        {
            if (treatItem == null) return;
            treatItem = null;
            IsTreating = false;
            SearchProgress = 0f;
        }

        private void DiscardSlot(int index)
        {
            if (!IsFilledSlot(index) || Drops == null) return;
            ItemStack<ItemConfig> stack = Inventory.Slots[index];
            Inventory.RemoveAt(index, stack.Count);
            Drops.Drop(this, stack.Item, stack.Count);
        }

        private bool IsFilledSlot(int index) =>
            index >= 0 && index < Inventory.Slots.Count && !Inventory.Slots[index].IsEmpty;

        private void Craft(int index)
        {
            if (index < 0 || index >= Recipes.Count || !CanLearn(index)) return;

            RecipeConfig recipe = Recipes[index];
            if (recipe.TryCraft(Inventory)) Crafted?.Invoke(recipe);
            else if (recipe.HasIngredients(Inventory)) Notice(PlayerNotice.BagFull);
        }
    }
}

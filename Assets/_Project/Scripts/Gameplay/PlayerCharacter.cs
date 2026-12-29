using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One survivor: applies a <see cref="PlayerIntent"/> to movement, weapons, needs and inventory.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerCharacter : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private WeaponConfig weapon;

        [Tooltip("Chest-height point on the body axis. Shots start here, so the gun cannot poke through a wall.")]
        [SerializeField] private Transform shotOrigin;

        private const float MinAirTime = 0.12f;
        private const float NearDeathShare = 0.3f;

        private readonly Collider[] nearby = new Collider[16];
        private CharacterController controller;
        private Light flashlight;
        private float sprintNoiseLeft;
        private VerticalMotion vertical;

        // The climb going on. It takes no seconds while there is none.
        private Vector3 climbFrom;
        private Vector3 climbTo;
        private float climbSeconds;
        private float climbTime;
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
        private BodyPart? treatPart;
        private float treatTime;

        // Of a teammate, as the host reports it.
        private bool isShownClimbing;
        private bool isShownSearching;

        /// <summary>Raised for anything zombies can hear, with the place and how far it carries.</summary>
        public event Action<Vector3, float> NoiseMade;

        /// <summary>Raised when an item was used up: eaten, drunk, applied or equipped.</summary>
        public event Action<ItemConfig> ItemUsed;

        public event Action<RecipeConfig> Crafted;

        /// <summary>Raised when loot or a crafted item did not fit.</summary>
        public event Action BagFull;

        public Health Health { get; private set; }
        public Stamina Stamina { get; private set; }
        public Need Hunger { get; private set; }
        public Need Thirst { get; private set; }
        public Wounds Wounds { get; private set; }
        public Inventory<ItemConfig> Inventory { get; private set; }
        public PlayerWeapons Weapons { get; private set; }
        public Experience Experience { get; private set; }
        public IReadOnlyList<RecipeConfig> Recipes => config.Recipes;
        public Vector3 ShotOrigin => shotOrigin.position;
        public bool IsCrouching { get; private set; }
        public bool IsLightOn => flashlight.enabled;
        public bool IsClimbing => climbSeconds > 0f || isShownClimbing;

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

        /// <summary>Using something on a wound. The progress is the one of a search.</summary>
        public bool IsTreating { get; private set; }

        public bool IsSearching => SearchProgress > 0f || isShownSearching;

        /// <summary>What this player can build on. Set by the manager itself. Null in a scene without one.</summary>
        public StructureManager Structures { get; set; }

        /// <summary>Where dropped items go. Set by the list itself. Null in a scene without one.</summary>
        public DroppedItems Drops { get; set; }

        /// <summary>Shown to teammates in co-op.</summary>
        public string DisplayName { get; set; } = "";

        /// <summary>How far zombies notice this player, as a part of their normal range.</summary>
        public float DetectFactor => (IsCrouching ? config.CrouchDetectFactor
            : IsWalkingSlowly ? config.SlowWalkDetectFactor : 1f) * (Wounds.IsBleeding ? config.BleedingDetectFactor : 1f);

        public bool IsUnaware => false;
        public bool IsNearDeath => !Health.IsDead && Health.Current < Health.Max * NearDeathShare;

        /// <summary>With the weapon in hand.</summary>
        public float WalkSpeed =>
            config.MoveSpeed * Wounds.SpeedFactor * (Weapons.Current.Melee != null ? config.MeleeSpeedMultiplier : 1f);

        public float SprintSpeed => WalkSpeed * config.SprintMultiplier;

        /// <summary>From levels, as a part of the weapon's damage.</summary>
        public float DamageBonus => config.DamageBonusPerLevel * (Experience.Level - 1);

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
            Stamina = new Stamina(config.MaxStamina, config.StaminaDrainPerSecond, config.StaminaRegenPerSecond,
                config.StaminaRecoverThreshold);
            Wounds = new Wounds(config.Wounds);
            Hunger = new Need(config.MaxHunger, config.SecondsToStarve);
            Thirst = new Need(config.MaxThirst, config.SecondsToDehydrate);
            Inventory = new Inventory<ItemConfig>(config.InventorySlots, item => item.MaxStack);
            if (weapon.Ammo != null) Inventory.Add(weapon.Ammo, config.StartingRounds);

            Weapons = new PlayerWeapons(transform, shotOrigin, Inventory, weapon);
            if (config.StartingMelee != null) Weapons.Acquire(config.StartingMelee, equip: false);
            Weapons.ShotHeard += range => NoiseMade?.Invoke(transform.position, range);
            Experience = new Experience(config.FirstLevelCost, config.LevelCostGrowth);
            Experience.LeveledUp += OnLeveledUp;
        }

        /// <summary>Advances this character by one tick.</summary>
        public void Simulate(in PlayerIntent intent, float deltaTime)
        {
            TickNeeds(deltaTime);
            if (Health.IsDead) return;

            SetCrouching(intent.Crouch);
            flashlight.enabled = intent.Light;
            Move(intent, deltaTime);
            // A guest only predicts the movement. The host decides that it hurt.
            float fallDamage = (fallen - config.SafeFall) * config.FallDamagePerMetre;
            if (fallDamage > 0f && Health.TakeDamage(fallDamage)) Wounds.Fall(fallDamage, Roll);
            if (Health.IsDead) return;

            ReachableLoot = FindReachableLoot();
            TickTreatment(intent, deltaTime);
            if (treatItem == null) TickSearch(intent, deltaTime);

            if (intent.UseSlot.HasValue) UseSlot(intent.UseSlot.Value, intent.TreatPart);
            if (intent.DiscardSlot.HasValue) DiscardSlot(intent.DiscardSlot.Value);
            if (intent.Craft.HasValue) Craft(intent.Craft.Value);
            if (intent.Build.HasValue && Structures != null) Structures.Execute(this, intent.Build.Value);

            PlayerIntent armed = intent;
            // Both hands are busy.
            armed.Fire &= !IsClimbing && !IsSearching;
            Weapons.Tick(armed, deltaTime);
        }

        /// <summary>
        /// Moves at once on a guest's computer, before the host answers. Only movement: the host decides
        /// everything else.
        /// </summary>
        public void PredictMovement(in PlayerIntent intent, float deltaTime)
        {
            if (Health.IsDead) return;
            SetCrouching(intent.Crouch);
            flashlight.enabled = intent.Light;
            Move(intent, deltaTime);
            ReachableLoot = FindReachableLoot();
        }

        /// <summary>Shifts the character a little, but not through walls. Returns how far it really went.</summary>
        public Vector3 Nudge(Vector3 offset)
        {
            Vector3 before = transform.position;
            if (!Health.IsDead && !IsClimbing) controller.Move(offset);
            return transform.position - before;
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
                place = GameSaver.ToSave(transform.position),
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
            Weapons.DamageMultiplier = 1f + DamageBonus;
            for (int i = 0; i < Mathf.Min(save.wounds.Count, Core.Wounds.PartCount); i++) Wounds.Mirror((BodyPart)i, save.wounds[i]);
            Wounds.RelievePain(save.painRelief);
            Inventory.Grow(save.slots.Count);
            for (int i = 0; i < save.slots.Count; i++)
            {
                Inventory.MirrorSlot(i, catalog.ItemAt(save.slots[i].item), save.slots[i].count);
            }

            var owned = new List<(WeaponConfig, int, bool)>();
            foreach (WeaponSave part in save.weapons)
            {
                WeaponConfig config = catalog.WeaponAt(part.weapon);
                if (config != null) owned.Add((config, part.left, false));
            }

            if (owned.Count > 0) Weapons.Mirror(owned, Mathf.Clamp(save.currentWeapon, 0, owned.Count - 1));
        }

        /// <summary>Copies how far the host is with searching a box.</summary>
        public void MirrorSearch(float progress, bool isTreating)
        {
            SearchProgress = progress;
            IsTreating = isTreating;
        }

        /// <summary>Repeats the host's notice that something did not fit.</summary>
        public void MirrorBagFull() => BagFull?.Invoke();

        /// <summary>Shows that the host's copy of this player used an item.</summary>
        public void ShowItemUsed(ItemConfig item) => ItemUsed?.Invoke(item);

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
            SearchProgress = Mathf.Clamp01(searchTime / searched.Seconds);
            if (SearchProgress < 1f) return;
            IInteractable box = searched;
            StopSearch();
            Take(box);
        }

        private void Take(IInteractable from)
        {
            if (!from.Interact(this)) BagFull?.Invoke();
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
            if (searched != null) StopSearch();
            StopTreatment();
        }

        private void OnDied()
        {
            StopSearch();
            StopTreatment();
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

        /// <summary>Lets everything within this many metres hear that somebody is here.</summary>
        public void MakeNoise(float range) => NoiseMade?.Invoke(transform.position, range);

        /// <summary>Somebody or something hit this player, which leaves a wound.</summary>
        public void TakeDamage(float amount)
        {
            if (Health.TakeDamage(amount)) Wounds.Attack(amount, Roll);
        }

        private static float Roll() => UnityEngine.Random.value;

        private void TickNeeds(float deltaTime)
        {
            Hunger.Tick(deltaTime);
            Thirst.Tick(deltaTime);
            Stamina.RegenFactor = Wounds.StaminaFactor;
            Health.TakeDamage(Wounds.Tick(deltaTime));
            if (Hunger.IsEmpty) Health.TakeDamage(config.StarvingDamagePerSecond * deltaTime);
            if (Thirst.IsEmpty) Health.TakeDamage(config.DehydratedDamagePerSecond * deltaTime);
        }

        private void SetCrouching(bool isCrouching)
        {
            if (IsCrouching == isCrouching) return;
            IsCrouching = isCrouching;
            // Lowers the collider and the point zombies look for too, so low cover hides a crouching player.
            transform.localScale = new Vector3(1f, isCrouching ? config.CrouchHeight : 1f, 1f);
        }

        private void Move(in PlayerIntent intent, float deltaTime)
        {
            // Clamped here, not in the input code: an intent from the network is not trusted.
            Vector3 move = Vector3.ClampMagnitude(new Vector3(intent.Move.x, 0f, intent.Move.z), 1f);
            IsWalkingSlowly = intent.Walk && !intent.Sprint && !IsCrouching;
            IsAiming = intent.Aim && Weapons.Current.Gun != null && !IsClimbing && !IsSearching;
            steadiness = Mathf.MoveTowards(steadiness, IsAiming ? 1f : 0f, deltaTime / config.AimSeconds);
            bool sprinting = Stamina.Tick(deltaTime, intent.Sprint && Wounds.CanSprint && !IsCrouching && !IsAiming && move != Vector3.zero);
            float factor = sprinting ? config.SprintMultiplier : IsCrouching ? config.CrouchSpeedMultiplier
                : IsWalkingSlowly ? config.SlowWalkMultiplier : 1f;
            float speed = WalkSpeed * (IsAiming ? Mathf.Min(factor, config.AimSpeedMultiplier) : factor);
            fallen = 0f;
            if (vertical.IsGrounded && !IsClimbing && !TryStartVault(intent) && intent.Jump) TryStartClimb(move);
            if (IsClimbing)
            {
                airTime = 0f;
                Climb(deltaTime);
            }
            else
            {
                Vector3 step = move * (speed * deltaTime);
                bool isJumping = intent.Jump && vertical.IsGrounded && jumpRestLeft <= 0f
                    && Stamina.TrySpend(config.JumpStamina);
                step.y = vertical.Tick(deltaTime, isJumping);
                CollisionFlags touched = controller.Move(step);
                fallen = vertical.Moved((touched & CollisionFlags.Below) != 0, (touched & CollisionFlags.Above) != 0,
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
            Weapons.SpreadFactor = Mathf.Lerp(1f, config.AimSpreadFactor, steadiness);
            Weapons.ExtraSpread = (IsAirborne ? config.AirSpreadDegrees : 0f) + config.HipSpreadDegrees * (1f - steadiness)
                + Wounds.SpreadDegrees;

            sprintNoiseLeft -= deltaTime;
            if (sprinting && sprintNoiseLeft <= 0f)
            {
                sprintNoiseLeft = config.SecondsBetweenSprintNoises;
                NoiseMade?.Invoke(transform.position, config.SprintNoiseRange);
            }

            Vector3 aim = intent.AimPoint - transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(aim), config.TurnDegreesPerSecond * deltaTime);
            }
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
            IsVaulting = true;
            climbFrom = transform.position;
            climbTo = landing;
            climbTime = 0f;
            climbSeconds = config.VaultSeconds;
            return true;
        }

        private void TryStartClimb(Vector3 move)
        {
            Vector3 direction = move == Vector3.zero ? transform.forward : move.normalized;
            if (!Ledge.TryFind(controller, direction, config.MaxClimbHeight, out climbTo)) return;
            WindowPane.SmashAt(climbTo);
            climbFrom = transform.position;
            climbTime = 0f;
            climbSeconds = Mathf.Max(config.MinClimbSeconds, (climbTo.y - climbFrom.y) * config.ClimbSecondsPerMetre);
        }

        /// <summary>First up, then over the edge.</summary>
        private void Climb(float deltaTime)
        {
            const float upShare = 0.65f;
            climbTime += deltaTime;
            float share = Mathf.Clamp01(climbTime / climbSeconds);
            Vector3 position = Vector3.Lerp(climbFrom, climbTo, (share - upShare) / (1f - upShare));
            position.y = Mathf.Lerp(climbFrom.y, climbTo.y, share / upShare);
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

                float distance = Vector3.Distance(transform.position, nearby[i].transform.position);
                // A box below a window is meant more often than the window.
                if (loot is WindowPane) distance += config.InteractRange;
                if (distance >= nearestDistance || IsBehindWall(nearby[i])) continue;
                nearest = loot;
                nearestDistance = distance;
            }

            return nearest;
        }

        private bool IsBehindWall(Collider loot) =>
            Physics.Linecast(ShotOrigin, loot.bounds.center, out RaycastHit hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider != loot;

        private void UseSlot(int index, BodyPart? part)
        {
            if (!IsFilledSlot(index) || treatItem != null) return;

            ItemConfig item = Inventory.Slots[index].Item;
            if (item.Treats != Treatment.None)
            {
                StartTreatment(item, part);
                return;
            }

            // Single | on purpose: every effect must run. An item that would change nothing is kept.
            bool used = Health.Heal(item.HealthRestored)
                | Hunger.Restore(item.HungerRestored)
                | Thirst.Restore(item.ThirstRestored)
                | (item.PainReliefSeconds > 0f && Wounds.HasAny)
                | (item.Weapon != null && Weapons.Acquire(item.Weapon));
            if (!used) return;
            if (item.PainReliefSeconds > 0f) Wounds.RelievePain(item.PainReliefSeconds);
            Inventory.RemoveAt(index, 1);
            ItemUsed?.Invoke(item);
        }

        private void StartTreatment(ItemConfig item, BodyPart? part)
        {
            // The part can come from the network, or have healed since the click.
            if (part.HasValue && ((int)part.Value >= Core.Wounds.PartCount || !Wounds.CanTreat(part.Value, item.Treats))) return;
            part = part ?? Wounds.FindWorst(item.Treats);
            bool givesHealth = item.HealthRestored > 0f && Health.Current < Health.Max;
            if (!part.HasValue && !givesHealth) return;

            StopSearch();
            treatItem = item;
            treatPart = part;
            treatTime = 0f;
        }

        /// <summary>Like a search, moving, shooting or getting hurt stops it, and then nothing is used up.</summary>
        private void TickTreatment(in PlayerIntent intent, float deltaTime)
        {
            if (treatItem == null) return;
            if (intent.Fire || intent.Interact || intent.Jump || intent.Move != Vector3.zero)
            {
                StopTreatment();
                return;
            }

            treatTime += deltaTime;
            IsTreating = true;
            SearchProgress = Mathf.Clamp01(treatTime / Mathf.Max(0.01f, config.TreatSeconds));
            if (SearchProgress < 1f) return;

            ItemConfig item = treatItem;
            BodyPart? part = treatPart;
            StopTreatment();
            // It can have been dropped in the meantime.
            if (Inventory.Take(item, 1) == 0) return;
            Health.Heal(item.HealthRestored);
            for (int i = 0; i < Core.Wounds.PartCount; i++)
            {
                if (item.TreatsWholeBody || (part.HasValue && i == (int)part.Value)) Wounds.Treat((BodyPart)i, item.Treats);
            }

            ItemUsed?.Invoke(item);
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
            else if (recipe.HasIngredients(Inventory)) BagFull?.Invoke();
        }

        private void OnLeveledUp()
        {
            Health.RaiseMax(config.HealthPerLevel);
            Weapons.DamageMultiplier += config.DamageBonusPerLevel;
        }
    }
}

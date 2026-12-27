using System;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One survivor: applies a <see cref="PlayerIntent"/> to movement, gun, needs and inventory.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerCharacter : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private WeaponConfig weapon;

        [Tooltip("Chest-height point on the body axis. Shots start here, so the gun cannot poke through a wall.")]
        [SerializeField] private Transform shotOrigin;

        private readonly Collider[] nearby = new Collider[16];
        private CharacterController controller;

        /// <summary>Raised per shot with its start and end point.</summary>
        public event Action<Vector3, Vector3> Fired;

        public Health Health { get; private set; }
        public Stamina Stamina { get; private set; }
        public Need Hunger { get; private set; }
        public Need Thirst { get; private set; }
        public Inventory<ItemConfig> Inventory { get; private set; }
        public Firearm Gun { get; private set; }
        public WeaponConfig Weapon => weapon;
        public Vector3 ShotOrigin => shotOrigin.position;

        /// <summary>Rounds left in the inventory, or null when the gun needs no ammo item.</summary>
        public int? SpareRounds => weapon.Ammo == null ? (int?)null : Inventory.Count(weapon.Ammo);

        /// <summary>Closest container in reach that still holds something, or null.</summary>
        public LootContainer ReachableLoot { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            Health = new Health(config.MaxHealth);
            Stamina = new Stamina(config.MaxStamina, config.StaminaDrainPerSecond, config.StaminaRegenPerSecond,
                config.StaminaRecoverThreshold);
            Hunger = new Need(config.MaxHunger, config.SecondsToStarve);
            Thirst = new Need(config.MaxThirst, config.SecondsToDehydrate);
            Inventory = new Inventory<ItemConfig>(config.InventorySlots, item => item.MaxStack);
            Gun = new Firearm(weapon.MagazineSize, weapon.SecondsBetweenShots, weapon.ReloadSeconds);
            if (weapon.Ammo != null) Inventory.Add(weapon.Ammo, config.StartingRounds);
        }

        /// <summary>Advances this character by one tick.</summary>
        public void Simulate(in PlayerIntent intent, float deltaTime)
        {
            TickNeeds(deltaTime);
            if (Health.IsDead) return;

            Move(intent, deltaTime);

            ReachableLoot = FindReachableLoot();
            if (intent.Interact && ReachableLoot != null) ReachableLoot.TakeAll(Inventory);
            if (intent.UseSlot.HasValue) UseSlot(intent.UseSlot.Value);

            int spare = SpareRounds ?? Gun.MagazineSize;
            if (Gun.Tick(deltaTime))
            {
                Gun.Load(weapon.Ammo == null ? Gun.MissingRounds : Inventory.Take(weapon.Ammo, Gun.MissingRounds));
            }

            if (intent.Reload || Gun.Rounds == 0) Gun.TryReload(spare);
            if (intent.Fire && Gun.TryFire()) Shoot();
        }

        public void TakeDamage(float amount) => Health.TakeDamage(amount);

        private void TickNeeds(float deltaTime)
        {
            Hunger.Tick(deltaTime);
            Thirst.Tick(deltaTime);
            if (Hunger.IsEmpty) Health.TakeDamage(config.StarvingDamagePerSecond * deltaTime);
            if (Thirst.IsEmpty) Health.TakeDamage(config.DehydratedDamagePerSecond * deltaTime);
        }

        private void Move(in PlayerIntent intent, float deltaTime)
        {
            // Clamped here, not in the input code: an intent from the network is not trusted.
            Vector3 move = Vector3.ClampMagnitude(new Vector3(intent.Move.x, 0f, intent.Move.z), 1f);
            bool sprinting = Stamina.Tick(deltaTime, intent.Sprint && move != Vector3.zero);
            float speed = config.MoveSpeed * (sprinting ? config.SprintMultiplier : 1f);
            controller.Move((move * speed + Physics.gravity) * deltaTime);

            Vector3 aim = intent.AimPoint - transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(aim), config.TurnDegreesPerSecond * deltaTime);
            }
        }

        private LootContainer FindReachableLoot()
        {
            LootContainer nearest = null;
            float nearestDistance = float.PositiveInfinity;
            int count = Physics.OverlapSphereNonAlloc(transform.position, config.InteractRange, nearby,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!nearby[i].TryGetComponent(out LootContainer loot) || loot.IsEmpty) continue;

                float distance = Vector3.Distance(transform.position, loot.transform.position);
                if (distance >= nearestDistance || IsBehindWall(nearby[i])) continue;
                nearest = loot;
                nearestDistance = distance;
            }

            return nearest;
        }

        private bool IsBehindWall(Collider loot) =>
            Physics.Linecast(ShotOrigin, loot.bounds.center, out RaycastHit hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider != loot;

        private void UseSlot(int index)
        {
            if (index < 0 || index >= Inventory.Slots.Count || Inventory.Slots[index].IsEmpty) return;

            ItemConfig item = Inventory.Slots[index].Item;
            // Single | on purpose: every effect must run. An item that would change nothing is kept.
            bool used = Health.Heal(item.HealthRestored)
                | Hunger.Restore(item.HungerRestored)
                | Thirst.Restore(item.ThirstRestored);
            if (used) Inventory.RemoveAt(index, 1);
        }

        private void Shoot()
        {
            float spread = UnityEngine.Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees);
            Vector3 origin = ShotOrigin;
            Vector3 direction = Quaternion.Euler(0f, spread, 0f) * transform.forward;
            Vector3 end = origin + direction * weapon.Range;

            // All layers: characters sit on Ignore Raycast, which the default mask skips.
            if (Physics.Raycast(origin, direction, out RaycastHit hit, weapon.Range, Physics.AllLayers,
                    QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(weapon.Damage);
            }

            Fired?.Invoke(origin, end);
        }
    }
}

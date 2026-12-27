using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>One weapon a player owns. Exactly one of Gun and Melee is set.</summary>
    public sealed class OwnedWeapon
    {
        public OwnedWeapon(WeaponConfig config)
        {
            Config = config;
            if (config.Kind == WeaponKind.Melee) Melee = new MeleeWeapon(config.SecondsBetweenShots, config.MaxHits);
            else Gun = new Firearm(config.MagazineSize, config.SecondsBetweenShots, config.ReloadSeconds);
        }

        public WeaponConfig Config { get; }
        public Firearm Gun { get; }
        public MeleeWeapon Melee { get; }
    }

    /// <summary>The weapons of one player: switching, shooting, swinging and wear.</summary>
    public sealed class PlayerWeapons
    {
        private readonly Transform owner;
        private readonly Transform shotOrigin;
        private readonly Inventory<ItemConfig> inventory;
        private readonly List<OwnedWeapon> owned = new List<OwnedWeapon>();
        private readonly Collider[] inReach = new Collider[32];
        private int currentIndex;

        /// <param name="owner">Root of the player. It is never hit by its own weapons.</param>
        /// <param name="shotOrigin">Point on the body axis where shots and swings start.</param>
        /// <param name="inventory">Where spare rounds come from.</param>
        /// <param name="first">Always owned, so there is always a current weapon. Use one that never breaks.</param>
        public PlayerWeapons(Transform owner, Transform shotOrigin, Inventory<ItemConfig> inventory, WeaponConfig first)
        {
            if (first.Kind == WeaponKind.Melee && first.MaxHits > 0)
            {
                throw new ArgumentException($"{first.name} can break, so it cannot be the first weapon", nameof(first));
            }

            this.owner = owner;
            this.shotOrigin = shotOrigin;
            this.inventory = inventory;
            owned.Add(new OwnedWeapon(first));
        }

        /// <summary>Raised per pellet with its start and end point.</summary>
        public event Action<Vector3, Vector3> Fired;

        public event Action Swung;

        /// <summary>Raised once per shot with how far it is heard.</summary>
        public event Action<float> ShotHeard;

        public IReadOnlyList<OwnedWeapon> Owned => owned;
        public OwnedWeapon Current => owned[currentIndex];
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>Rounds left in the inventory, or null when the current weapon needs none.</summary>
        public int? SpareRounds =>
            Current.Config.Ammo == null ? (int?)null : inventory.Count(Current.Config.Ammo);

        /// <summary>
        /// Adds a weapon, or repairs the one already owned, and by default takes it in hand.
        /// Returns false when it is owned and needs no repair, so the item is not used up.
        /// </summary>
        public bool Acquire(WeaponConfig config, bool equip = true)
        {
            int index = owned.FindIndex(weapon => weapon.Config == config);
            if (index >= 0)
            {
                if (equip && index != currentIndex) Select(index);
                return owned[index].Melee != null && owned[index].Melee.Repair();
            }

            owned.Add(new OwnedWeapon(config));
            if (equip) Select(owned.Count - 1);
            return true;
        }

        public void Tick(in PlayerIntent intent, float deltaTime)
        {
            if (intent.SwitchWeapon != 0)
            {
                // Only the sign counts: an intent from the network is not trusted.
                int step = Math.Sign(intent.SwitchWeapon);
                Select((currentIndex + step + owned.Count) % owned.Count);
            }

            if (Current.Melee != null) TickMelee(intent, deltaTime);
            else TickGun(intent, deltaTime);
        }

        private void Select(int index)
        {
            Current.Gun?.CancelReload();
            currentIndex = index;
        }

        private void TickGun(in PlayerIntent intent, float deltaTime)
        {
            Firearm gun = Current.Gun;
            ItemConfig ammo = Current.Config.Ammo;
            if (gun.Tick(deltaTime))
            {
                gun.Load(ammo == null ? gun.MissingRounds : inventory.Take(ammo, gun.MissingRounds));
            }

            if (intent.Reload || gun.Rounds == 0) gun.TryReload(SpareRounds ?? gun.MagazineSize);
            if (!intent.Fire || !gun.TryFire()) return;

            for (int i = 0; i < Current.Config.Pellets; i++) ShootPellet(Current.Config);
            ShotHeard?.Invoke(Current.Config.NoiseRange);
        }

        private void ShootPellet(WeaponConfig config)
        {
            float spread = Random.Range(-config.SpreadDegrees, config.SpreadDegrees);
            Vector3 origin = shotOrigin.position;
            Vector3 direction = Quaternion.Euler(0f, spread, 0f) * owner.forward;
            Vector3 end = origin + direction * config.Range;

            // All layers: characters sit on Ignore Raycast, which the default mask skips.
            if (Physics.Raycast(origin, direction, out RaycastHit hit, config.Range, Physics.AllLayers,
                    QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(config.Damage * DamageMultiplier);
            }

            Fired?.Invoke(origin, end);
        }

        private void TickMelee(in PlayerIntent intent, float deltaTime)
        {
            MeleeWeapon melee = Current.Melee;
            melee.Tick(deltaTime);
            if (!intent.Fire || !melee.TrySwing()) return;

            if (HitEverythingInArc(Current.Config, intent.Crouch)) melee.RegisterHit();
            Swung?.Invoke();
            if (!melee.IsBroken) return;

            owned.RemoveAt(currentIndex);
            currentIndex = 0;
        }

        private bool HitEverythingInArc(WeaponConfig config, bool isSneaking)
        {
            bool hitAny = false;
            int count = Physics.OverlapSphereNonAlloc(shotOrigin.position, config.Range, inReach,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = inReach[i];
                if (other.transform.IsChildOf(owner)) continue;
                var target = other.GetComponentInParent<IDamageable>();
                if (target == null) continue;

                Vector3 offset = other.bounds.center - owner.position;
                offset.y = 0f;
                if (Vector3.Angle(owner.forward, offset) > config.ArcDegrees * 0.5f) continue;

                // The default mask skips characters, so only the world blocks a swing.
                if (Physics.Linecast(shotOrigin.position, other.bounds.center, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;

                float sneak = isSneaking && target.IsUnaware ? config.SneakMultiplier : 1f;
                target.TakeDamage(config.Damage * DamageMultiplier * sneak);
                hitAny = true;
            }

            return hitAny;
        }
    }
}

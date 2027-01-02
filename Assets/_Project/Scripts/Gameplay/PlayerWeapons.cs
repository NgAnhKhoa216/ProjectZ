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
        /// <param name="config">What it is.</param>
        /// <param name="rounds">For a gun with another number of rounds than usual, or 0.</param>
        public OwnedWeapon(WeaponConfig config, int rounds = 0)
        {
            Config = config;
            if (config.Kind == WeaponKind.Melee) Melee = new MeleeWeapon(config.SecondsBetweenShots, config.MaxHits);
            else Gun = new Firearm(rounds > 0 ? rounds : config.MagazineSize, config.SecondsBetweenShots, config.ReloadSeconds);
        }

        public WeaponConfig Config { get; }
        public Firearm Gun { get; }
        public MeleeWeapon Melee { get; }
    }

    /// <summary>The weapons of one player: switching, shooting, swinging and wear.</summary>
    public sealed class PlayerWeapons
    {
        /// <summary>Metres from which a strike against a door is heard.</summary>
        private const float DoorNoise = 16f;
        private const float MinAimHeight = 0.25f;
        private const float MaxSlope = 1.5f;

        /// <summary>Ignore Raycast. Characters are on it.</summary>
        private const int Characters = 1 << 2;
        private readonly RaycastHit[] ahead = new RaycastHit[24];

        /// <summary>Metres that a strong attack reaches further.</summary>
        private const float StrongReach = 0.35f;
        private const float TreeRadius = 0.3f;
        private const float StrikeHeadChance = 0.1f;
        private const float StrongHeadChance = 0.4f;
        private const float ScopeHeadFactor = 1.8f;

        private readonly Transform owner;
        private readonly Transform shotOrigin;
        private readonly Inventory<ItemConfig> inventory;
        private readonly List<OwnedWeapon> owned = new List<OwnedWeapon>();
        private readonly Collider[] inReach = new Collider[64];
        private int currentIndex;
        private readonly Func<float, bool> canSpend;
        private OwnedWeapon lastStand;

        /// <summary>
        /// Rounds or hits of weapons that went back into the bag, so that this does not repair or reload them.
        /// shortcut: forgotten after loading and when somebody else picks the weapon up, save it with the item when that is abused.
        /// </summary>
        private readonly Dictionary<WeaponConfig, int> stowed = new Dictionary<WeaponConfig, int>();
        private bool wasStrongHeld;
        private bool isSecondSwing;
        private float untilMotorNoise;

        /// <param name="owner">Root of the player. It is never hit by its own weapons.</param>
        /// <param name="shotOrigin">Point on the body axis where shots and swings start.</param>
        /// <param name="inventory">Where spare rounds come from.</param>
        /// <param name="first">Always owned, so there is always a current weapon. Use one that never breaks.</param>
        /// <param name="trySpend">Takes stamina for a strong attack. Returns false when there is not enough.</param>
        public PlayerWeapons(Transform owner, Transform shotOrigin, Inventory<ItemConfig> inventory, WeaponConfig first,
            Func<float, bool> trySpend)
        {
            if (first.Kind == WeaponKind.Melee && first.MaxHits > 0)
            {
                throw new ArgumentException($"{first.name} can break, so it cannot be the first weapon", nameof(first));
            }

            this.owner = owner;
            this.shotOrigin = shotOrigin;
            this.inventory = inventory;
            canSpend = trySpend;
            owned.Add(new OwnedWeapon(first));
        }

        /// <summary>Raised per pellet with its start and end point.</summary>
        public event Action<Vector3, Vector3> Fired;

        /// <summary>Raised when an axe hits a tree, and whether that was a strong attack.</summary>
        public event Action<ChopTree, WeaponConfig, bool> TreeHit;

        /// <summary>Raised at the start of every strike.</summary>
        public event Action<MeleeMove> Swung;

        /// <summary>Raised once per shot with how far it is heard.</summary>
        public event Action<float> ShotHeard;

        /// <summary>Weapons that can be carried ready, besides the bare hands.</summary>
        public const int SlotCount = 2;

        /// <summary>The bare hands, and then what is in the slots.</summary>
        public IReadOnlyList<OwnedWeapon> Owned => owned;

        /// <summary>What is in a slot from 0, or null.</summary>
        public OwnedWeapon InSlot(int slot) => slot >= 0 && slot + 1 < owned.Count ? owned[slot + 1] : null;
        public OwnedWeapon Current => lastStand ?? owned[currentIndex];

        /// <summary>Bullets of the last pistol. 0 while standing.</summary>
        public int LastRounds => lastStand?.Gun.Rounds ?? 0;
        public float GunFactor { get; set; } = 1f;
        public float MeleeFactor { get; set; } = 1f;

        /// <summary>1 is the usual speed.</summary>
        public float ReloadSpeed { get; set; } = 1f;

        /// <summary>How often a bullet hits the head right now, from 0 to 1.</summary>
        public float HeadChance { get; set; }

        /// <summary>A part of the spread of every gun, before the extra degrees.</summary>
        public float SpreadFactor { get; set; } = 1f;

        /// <summary>Degrees added to the spread of every gun.</summary>
        public float ExtraSpread { get; set; }

        /// <summary>Rounds left in the inventory, or null when the current weapon needs none.</summary>
        public int? SpareRounds =>
            lastStand != null ? 0 : Current.Config.Ammo == null ? (int?)null : inventory.Count(Current.Config.Ammo);

        /// <summary>
        /// Takes a weapon in hand, or repairs the one already carried. With both slots full it takes the place of
        /// the one in hand. Returns false when it is carried and needs no repair, so the item is not used up.
        /// </summary>
        /// <param name="config">What to take.</param>
        /// <param name="replaced">What has to go back into the bag, or null.</param>
        public bool Acquire(WeaponConfig config, out WeaponConfig replaced)
        {
            replaced = null;
            int index = owned.FindIndex(weapon => weapon.Config == config);
            if (index >= 0)
            {
                if (index != currentIndex) Select(index);
                return owned[index].Melee != null && owned[index].Melee.Repair();
            }

            replaced = Put(owned.Count <= SlotCount ? owned.Count - 1 : currentIndex - 1, config);
            return true;
        }

        public bool Has(WeaponConfig config) => owned.Exists(weapon => weapon.Config == config);

        /// <summary>Puts a weapon that is not carried yet into a slot from 0, and takes it in hand. Returns what was there, or null.</summary>
        public WeaponConfig Put(int slot, WeaponConfig config)
        {
            var added = new OwnedWeapon(config);
            if (stowed.TryGetValue(config, out int left))
            {
                added.Gun?.Mirror(left, false);
                added.Melee?.Mirror(left);
                stowed.Remove(config);
            }

            // The first slot fills first.
            int place = Mathf.Clamp(slot + 1, 1, Mathf.Min(owned.Count, SlotCount));
            if (place == owned.Count)
            {
                owned.Add(added);
                Select(place);
                return null;
            }

            Select(place);
            OwnedWeapon before = owned[place];
            Remember(before);
            owned[place] = added;
            return before.Config;
        }

        /// <summary>The two weapons change places. What is in the hand stays there.</summary>
        public void SwapSlots()
        {
            if (owned.Count <= SlotCount) return;
            (owned[1], owned[2]) = (owned[2], owned[1]);
            if (currentIndex > 0) currentIndex = 3 - currentIndex;
        }

        /// <summary>Empties a slot from 0. Returns what was in it, or null.</summary>
        public WeaponConfig Stow(int slot)
        {
            OwnedWeapon weapon = InSlot(slot);
            if (weapon == null) return null;
            Select(0);
            owned.Remove(weapon);
            if (owned.Count > 1) currentIndex = 1;
            Remember(weapon);
            return weapon.Config;
        }

        private void Remember(OwnedWeapon weapon) => stowed[weapon.Config] = weapon.Gun?.Rounds ?? weapon.Melee.HitsLeft;

        /// <summary>Copies the host's weapons. Left is the rounds in the magazine or the hits until it breaks.</summary>
        public void Mirror(IReadOnlyList<(WeaponConfig Config, int Left, bool IsReloading)> weapons, int current)
        {
            owned.RemoveAll(weapon => !Contains(weapons, weapon.Config));
            for (int i = 0; i < weapons.Count; i++)
            {
                WeaponConfig config = weapons[i].Config;
                int index = owned.FindIndex(weapon => weapon.Config == config);
                OwnedWeapon weapon = index >= 0 ? owned[index] : new OwnedWeapon(config);
                if (index >= 0) owned.RemoveAt(index);
                owned.Insert(i, weapon);
                weapon.Gun?.Mirror(weapons[i].Left, weapons[i].IsReloading);
                weapon.Melee?.Mirror(weapons[i].Left);
            }

            currentIndex = current;
        }

        /// <summary>From now on there is only this gun, and nothing to reload it with.</summary>
        public void BeginLastStand(WeaponConfig gun, int rounds)
        {
            if (lastStand == null) Current.Gun?.CancelReload();
            // A magazine cannot be made for no rounds, for example in a saved game.
            if (lastStand == null || lastStand.Config != gun) lastStand = new OwnedWeapon(gun, Math.Max(1, rounds));
            lastStand.Gun.Mirror(rounds, false);
        }

        public void EndLastStand() => lastStand = null;

        /// <summary>Shows a shot that the host decided.</summary>
        public void ShowShot(Vector3 from, Vector3 to) => Fired?.Invoke(from, to);

        /// <summary>Shows a swing that the host decided.</summary>
        public void ShowSwing(MeleeMove move) => Swung?.Invoke(move);

        /// <summary>Both arms ahead: whoever stands there goes back.</summary>
        public void Shove(BalanceTuning tuning)
        {
            const float halfAngle = 60f;
            Swung?.Invoke(MeleeMove.Shove);
            int count = Physics.OverlapSphereNonAlloc(shotOrigin.position, tuning.shoveRange, inReach, Characters, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(inReach[i].GetComponentInParent<ZombieController>() is ZombieController zombie) || zombie.Health.IsDead) continue;
                Vector3 way = zombie.transform.position - owner.position;
                way.y = 0f;
                if (Vector3.Angle(owner.forward, way) > halfAngle) continue;
                if (Physics.Linecast(shotOrigin.position, inReach[i].bounds.center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                zombie.Stagger(way.normalized * tuning.shovePush, tuning.shoveStagger);
            }
        }

        /// <summary>A blow landed on what is held in the way, which wears it.</summary>
        public void Block()
        {
            if (Current.Melee != null && !Current.Config.IsMotor) Current.Melee.RegisterHit();
            Swung?.Invoke(MeleeMove.Block);
        }

        private static bool Contains(IReadOnlyList<(WeaponConfig Config, int Left, bool IsReloading)> weapons,
            WeaponConfig config)
        {
            foreach ((WeaponConfig other, int _, bool _) in weapons)
            {
                if (other == config) return true;
            }

            return false;
        }

        public void Tick(in PlayerIntent intent, float deltaTime)
        {
            if (intent.SwitchWeapon != 0)
            {
                // Between the two. With only one of them, the hands are the other.
                Select(owned.Count > SlotCount ? currentIndex == 1 ? 2 : 1 : owned.Count == 1 || currentIndex == 1 ? 0 : 1);
            }

            if (Current.Melee != null) TickMelee(intent, deltaTime);
            else TickGun(intent, deltaTime);
        }

        private void Select(int index)
        {
            Current.Gun?.CancelReload();
            Current.Melee?.Cancel();
            currentIndex = index;
        }

        private void TickGun(in PlayerIntent intent, float deltaTime)
        {
            Firearm gun = Current.Gun;
            ItemConfig ammo = Current.Config.Ammo;
            if (gun.Tick(gun.IsReloading ? deltaTime * ReloadSpeed : deltaTime))
            {
                gun.Load(ammo == null ? gun.MissingRounds : inventory.Take(ammo, gun.MissingRounds));
            }

            if (intent.Reload || gun.Rounds == 0) gun.TryReload(SpareRounds ?? gun.MagazineSize);
            if (!intent.Fire || !gun.TryFire()) return;

            for (int i = 0; i < Current.Config.Pellets; i++)
            {
                ShootPellet(Current.Config, intent.AimPoint);
            }

            ShotHeard?.Invoke(Current.Config.NoiseRange);
        }

        /// <summary>
        /// How much a shot goes down or up per metre, for a target on another level. A small difference
        /// is only timing or a crouch, and flat ground needs none.
        /// </summary>
        private float SlopeTo(Vector3 aimPoint)
        {
            Vector3 offset = aimPoint - shotOrigin.position;
            float height = offset.y;
            if (Mathf.Abs(height) < MinAimHeight) return 0f;
            offset.y = 0f;
            return Mathf.Clamp(height / Mathf.Max(1f, offset.magnitude), -MaxSlope, MaxSlope);
        }

        /// <summary>
        /// A level shot flies over a zombie that crawls. When one is the first thing ahead, the shot goes down to it.
        /// </summary>
        private float SlopeToCrawler(float range)
        {
            const float height = 0.35f, radius = 0.4f;
            Vector3 from = owner.position + Vector3.up * height;
            int count = Physics.SphereCastNonAlloc(from, radius, owner.forward, ahead, range, Characters, QueryTriggerInteraction.Ignore);
            ZombieController first = null;
            Vector3 middle = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (ahead[i].distance >= nearest || !(ahead[i].collider.GetComponentInParent<ZombieController>() is ZombieController zombie)) continue;
                nearest = ahead[i].distance;
                first = zombie;
                middle = ahead[i].collider.bounds.center;
            }

            if (first == null || !first.Limbs.IsCrawling) return 0f;
            Vector3 offset = middle - shotOrigin.position;
            float down = offset.y;
            offset.y = 0f;
            return Mathf.Clamp(down / Mathf.Max(0.3f, offset.magnitude), -MaxSlope, MaxSlope);
        }

        // Many small balls find the head more often than one, but not that much more often.
        private float HeadChanceOf(WeaponConfig config) =>
            HeadChance * (config.HasScope ? ScopeHeadFactor : 1f) / Mathf.Sqrt(config.Pellets);

        private void ShootPellet(WeaponConfig config, Vector3 aimPoint)
        {
            float spread = Random.Range(-1f, 1f) * (config.SpreadDegrees * SpreadFactor + ExtraSpread);
            Vector3 origin = shotOrigin.position;
            float slope = SlopeTo(aimPoint);
            Vector3 forward = (owner.forward + Vector3.up * (slope == 0f ? SlopeToCrawler(config.Range) : slope)).normalized;
            Vector3 direction = Quaternion.Euler(0f, spread, 0f) * forward;
            Vector3 start = origin;
            int passes = config.Pierce;
            Vector3 end = origin + direction * config.Range;

            // All layers: characters sit on Ignore Raycast, which the default mask skips.
            while (Physics.Raycast(start, direction, out RaycastHit hit, Vector3.Distance(start, end),
                       Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target is PlayerCharacter)
                {
                    // No friendly fire: go on from just inside the teammate, where a ray no longer hits them.
                    start = hit.point + direction * 0.05f;
                    continue;
                }

                if (target is ZombieController shot) shot.TakeHit(config.Damage * GunFactor, ZombieLimbs.Pick(Random.value, HeadChanceOf(config)));
                else target?.TakeDamage(config.Damage * GunFactor);
                // Glass does not stop a bullet.
                if (target is WindowPane || (target != null && passes-- > 0))
                {
                    start = hit.point + direction * 0.05f;
                    continue;
                }

                end = hit.point;
                break;
            }

            Fired?.Invoke(origin, end);
        }

        /// <summary>Holds the button down. Every strike takes fuel, also one that hits nothing.</summary>
        private void TickMotor(in PlayerIntent intent, float deltaTime)
        {
            const float secondsBetweenNoises = 0.6f;
            untilMotorNoise -= deltaTime;
            Current.Melee.Tick(deltaTime);
            if (!intent.Fire || !Current.Melee.TrySwing()) return;
            HitEverythingInArc(Current.Config, false, false, out _);
            Current.Melee.RegisterHit();
            Swung?.Invoke(MeleeMove.First);
            if (untilMotorNoise > 0f) return;
            untilMotorNoise = secondsBetweenNoises;
            ShotHeard?.Invoke(Current.Config.NoiseRange);
        }

        /// <summary>Fills the tank of a motor in the hands. Returns false when that helps nothing.</summary>
        public bool Refuel() => Current.Config.IsMotor && Current.Melee.Repair();

        private void TickMelee(in PlayerIntent intent, float deltaTime)
        {
            MeleeWeapon melee = Current.Melee;
            WeaponConfig config = Current.Config;
            if (config.IsMotor)
            {
                TickMotor(intent, deltaTime);
                return;
            }

            bool startsStrong = intent.Aim && !wasStrongHeld;
            wasStrongHeld = intent.Aim;
            if (melee.Tick(deltaTime))
            {
                if (HitEverythingInArc(config, false, true, out _)) melee.RegisterHit();
            }
            else if (startsStrong && melee.IsReady && canSpend(config.StrongStamina) && melee.TryStrong(config.StrongSeconds))
            {
                Swung?.Invoke(MeleeMove.Strong);
            }
            else if (intent.Fire && melee.TrySwing())
            {
                if (HitEverythingInArc(config, intent.Crouch, false, out bool isStab)) melee.RegisterHit();
                isSecondSwing = !isSecondSwing;
                Swung?.Invoke(isStab ? MeleeMove.Stab : isSecondSwing ? MeleeMove.First : MeleeMove.Second);
            }

            if (!melee.IsBroken) return;

            owned.RemoveAt(currentIndex);
            // To the other one, if there is one.
            currentIndex = owned.Count - 1;
        }

        private bool HitEverythingInArc(WeaponConfig config, bool isSneaking, bool isStrong, out bool isStab)
        {
            isStab = false;
            bool hitAny = false;
            int count = Physics.OverlapSphereNonAlloc(shotOrigin.position, config.Range + (isStrong ? StrongReach : 0f), inReach,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = inReach[i];
                var target = other.GetComponentInParent<IDamageable>();
                // Neither the attacker nor teammates.
                if (target == null || target is PlayerCharacter) continue;

                Vector3 offset = other.bounds.center - owner.position;
                offset.y = 0f;
                if (Vector3.Angle(owner.forward, offset) > config.ArcDegrees * 0.5f) continue;

                // The default mask skips characters, so only the world blocks a swing.
                if (Physics.Linecast(shotOrigin.position, other.bounds.center, out RaycastHit wall, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && wall.collider != other) continue;

                bool isUnaware = isSneaking && target.IsUnaware;
                isStab |= isUnaware;
                float sneak = isUnaware ? config.SneakMultiplier : 1f;
                float damage = config.Damage * MeleeFactor * sneak * (isStrong ? config.StrongDamage : 1f);
                if (target is ZombieController zombie)
                {
                    zombie.TakeHit(damage, ZombieLimbs.Pick(Random.value, isStrong ? StrongHeadChance : StrikeHeadChance));
                    if (isStrong) zombie.Stagger(offset.normalized * config.StrongPush, config.StaggerSeconds);
                }
                else
                {
                    target.TakeDamage(damage);
                    if (target is Door) ShotHeard?.Invoke(DoorNoise);
                }

                hitAny = true;
            }

            // A zombie comes first.
            ChopTree tree = config.ChopPower > 0 && !hitAny ? ChopTree.InFront(owner.position, owner.forward, config.Range + TreeRadius) : null;
            if (tree == null) return hitAny;
            TreeHit?.Invoke(tree, config, isStrong);
            return true;
        }
    }
}

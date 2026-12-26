using System;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One survivor: applies a <see cref="PlayerIntent"/> to movement, aim, gun and health.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerCharacter : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private WeaponConfig weapon;

        [Tooltip("Chest-height point on the body axis. Shots start here, so the gun cannot poke through a wall.")]
        [SerializeField] private Transform shotOrigin;

        private CharacterController controller;

        /// <summary>Raised per shot with its start and end point.</summary>
        public event Action<Vector3, Vector3> Fired;

        public Health Health { get; private set; }
        public Firearm Gun { get; private set; }
        public WeaponConfig Weapon => weapon;
        public Vector3 ShotOrigin => shotOrigin.position;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            Health = new Health(config.MaxHealth);
            Gun = new Firearm(weapon.MagazineSize, weapon.SecondsBetweenShots, weapon.ReloadSeconds);
        }

        /// <summary>Advances this character by one tick.</summary>
        public void Simulate(in PlayerIntent intent, float deltaTime)
        {
            if (Health.IsDead) return;

            // Clamped here, not in the input code: an intent from the network is not trusted.
            Vector3 move = Vector3.ClampMagnitude(new Vector3(intent.Move.x, 0f, intent.Move.z), 1f);
            controller.Move((move * config.MoveSpeed + Physics.gravity) * deltaTime);

            Vector3 aim = intent.AimPoint - transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(aim), config.TurnDegreesPerSecond * deltaTime);
            }

            Gun.Tick(deltaTime);
            if (intent.Reload || Gun.Rounds == 0) Gun.TryReload();
            if (intent.Fire && Gun.TryFire()) Shoot();
        }

        public void TakeDamage(float amount) => Health.TakeDamage(amount);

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

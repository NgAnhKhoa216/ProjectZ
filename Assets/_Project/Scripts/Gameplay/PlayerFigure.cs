using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Shows what a player does: walking, aiming, swinging, climbing, and the weapon in hand.</summary>
    [RequireComponent(typeof(Figure))]
    public sealed class PlayerFigure : MonoBehaviour
    {
        private const float KickSeconds = 0.12f;

        // Lying on the back, the body would sink half into the ground.
        private const float BodyThickness = 0.13f;

        /// <summary>Longer than this in the Z direction is held with both hands apart.</summary>
        private const float LongGun = 0.45f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private MeshFilter weapon;
        [SerializeField] private Material[] outfits;
        [SerializeField, Min(0.01f)] private float swingSeconds = 0.26f;

        [Tooltip("The weapon is out of sight this long while it is changed.")]
        [SerializeField, Min(0f)] private float drawSeconds = 0.18f;

        [SerializeField] private Vector3 handOffset = new Vector3(0f, -0.27f, 0.02f);

        private Figure figure;
        private WeaponConfig shownWeapon;
        private float drawLeft;
        private float swingLeft;
        private float kick;

        private void Awake() => figure = GetComponent<Figure>();

        private void Start()
        {
            shownWeapon = character.Weapons.Current.Config;
            weapon.sharedMesh = shownWeapon.Model;
            character.Weapons.Swung += () => swingLeft = swingSeconds;
            character.Weapons.Fired += (from, to) => kick = 1f;
        }

        /// <summary>Gives every player in co-op different clothes.</summary>
        public void Wear(int number) => figure.Skin.sharedMaterial = outfits[number % outfits.Length];

        private void LateUpdate()
        {
            swingLeft = Mathf.Max(0f, swingLeft - Time.deltaTime);
            kick = Mathf.Max(0f, kick - Time.deltaTime / KickSeconds);
            drawLeft -= Time.deltaTime;
            if (shownWeapon != character.Weapons.Current.Config)
            {
                shownWeapon = character.Weapons.Current.Config;
                weapon.sharedMesh = shownWeapon.Model;
                drawLeft = drawSeconds;
            }

            // Crouching squeezes the whole character. The figure bends its knees instead.
            Transform parent = transform.parent;
            transform.localScale = new Vector3(1f, 1f / Mathf.Max(0.1f, parent.localScale.y), 1f);
            bool isDead = character.Health.IsDead;
            transform.localPosition = isDead ? Vector3.forward * BodyThickness : Vector3.zero;

            figure.Show(new BodyState
            {
                Arms = PickArms(),
                Swing = swingLeft > 0f ? 1f - swingLeft / swingSeconds : 0f,
                Kick = kick,
                IsCrouching = character.IsCrouching,
                IsDead = isDead,
                Time = Time.time
            });
            HoldWeapon();
        }

        private ArmPose PickArms()
        {
            if (character.IsClimbing) return ArmPose.Climb;
            if (drawLeft > 0f) return ArmPose.Relaxed;
            if (shownWeapon.Kind == WeaponKind.Melee) return ArmPose.Blade;
            return shownWeapon.Model != null && shownWeapon.Model.bounds.size.z > LongGun ? ArmPose.Rifle : ArmPose.Pistol;
        }

        private void HoldWeapon()
        {
            bool isVisible = drawLeft <= 0f && !character.IsClimbing && !character.Health.IsDead;
            weapon.gameObject.SetActive(isVisible);
            if (!isVisible) return;

            Transform hand = figure.RightHand;
            weapon.transform.position = hand.TransformPoint(handOffset);
            // A blade follows the hand, up at rest and outward in a swing. A gun always points ahead.
            weapon.transform.rotation = shownWeapon.Kind == WeaponKind.Melee
                ? hand.rotation * Quaternion.Euler(swingLeft > 0f ? 75f : 0f, 0f, 0f)
                : character.transform.rotation * Quaternion.Euler(-12f * kick, 0f, 0f);
        }
    }
}

using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Shows what a zombie or an animal does. A warm tint marks a wind-up, so it can be dodged.</summary>
    [RequireComponent(typeof(ZombieController))]
    public sealed class ZombieView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform body;
        [SerializeField] private Figure figure;

        [Tooltip("One is chosen by the number of the zombie, so that everybody in co-op sees the same.")]
        [SerializeField] private Material[] outfits;

        [Tooltip("One for each outfit.")]
        [SerializeField] private Mesh[] bodies;
        [SerializeField] private Color windup = new Color(1f, 0.62f, 0.42f);
        [SerializeField] private Color hit = new Color(2.2f, 2f, 1.8f);
        [SerializeField] private float hitFlashSeconds = 0.08f;

        [Tooltip("How the body lies when dead. An animal falls on its side.")]
        [SerializeField] private Vector3 deadAngles = new Vector3(-90f, 0f, 0f);

        [SerializeField, Min(0.05f)] private float fallSeconds = 0.45f;

        [Tooltip("Half the thickness of the body, which would otherwise sink into the ground.")]
        [SerializeField, Min(0f)] private float lyingHeight = 0.13f;

        private ZombieController zombie;
        private MaterialPropertyBlock block;
        private const float FlinchSeconds = 0.28f;

        private float flashLeft;
        private float flinch;
        private float fallen;

        private void Start()
        {
            zombie = GetComponent<ZombieController>();
            block = new MaterialPropertyBlock();
            figure.Skin.sharedMaterial = outfits[zombie.Id % outfits.Length];
            ((SkinnedMeshRenderer)figure.Skin).sharedMesh = bodies[zombie.Id % bodies.Length];
            // An animal always falls on its side, and a zombie on its back or on its face.
            if (zombie.Kind == CreatureKind.Zombie && deadAngles.x != 0f && zombie.Id % 3 == 1) deadAngles.x = -deadAngles.x;
            zombie.Brain.StateChanged += OnStateChanged;
            zombie.Health.Damaged += OnDamaged;
        }

        private void LateUpdate()
        {
            bool isDead = zombie.Health.IsDead;
            flinch = Mathf.Max(0f, flinch - Time.deltaTime / FlinchSeconds);
            // It lies still after the fall, so nothing needs to be calculated any more.
            if (isDead && fallen >= 1f && flashLeft <= 0f) return;
            if (isDead) Fall();
            // Nobody sees how it walks. The dead still need their last pose.
            else if (!figure.Skin.isVisible) return;
            figure.Show(new BodyState
            {
                Arms = PickArms(zombie.Brain.State),
                IsUndead = zombie.Kind == CreatureKind.Zombie,
                IsDead = isDead,
                Variant = zombie.Id,
                Flinch = flinch,
                Time = Time.time + zombie.Id
            });

            if (flashLeft <= 0f) return;
            flashLeft -= Time.deltaTime;
            if (flashLeft <= 0f) Paint();
        }

        private static ArmPose PickArms(ZombieState state)
        {
            switch (state)
            {
                case ZombieState.Chase: return ArmPose.Reach;
                case ZombieState.Windup: return ArmPose.Raise;
                case ZombieState.Recover: return ArmPose.Slam;
                case ZombieState.Staggered: return ArmPose.Stagger;
                default: return ArmPose.Relaxed;
            }
        }

        private void Fall()
        {
            fallen = Mathf.Min(1f, fallen + Time.deltaTime / fallSeconds);
            // Slowly at first, like something that tips over.
            float share = fallen * fallen;
            body.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(deadAngles), share);
            body.localPosition = Vector3.up * (lyingHeight * share);
        }

        private void OnDamaged(float amount)
        {
            flashLeft = hitFlashSeconds;
            flinch = 1f;
            Paint();
        }

        private void OnStateChanged(ZombieState from, ZombieState to)
        {
            // Nothing is left of it. The blood does the rest.
            if (to == ZombieState.Dead && zombie.BurstRange > 0f) body.gameObject.SetActive(false);

            Paint();
        }

        private void Paint()
        {
            bool isWindup = zombie.Brain.State == ZombieState.Windup;
            if (flashLeft <= 0f && !isWindup)
            {
                // Without a block of its own it is drawn together with the others, which is faster.
                figure.Skin.SetPropertyBlock(null);
                return;
            }

            block.SetColor(BaseColor, flashLeft > 0f ? hit : windup);
            figure.Skin.SetPropertyBlock(block);
        }
    }
}

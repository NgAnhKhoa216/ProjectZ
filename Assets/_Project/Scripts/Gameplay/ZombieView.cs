using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Placeholder look: colour shows the state, so a wind-up can be read and dodged.</summary>
    [RequireComponent(typeof(ZombieController))]
    public sealed class ZombieView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform body;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Color normal = new Color(0.35f, 0.45f, 0.3f);
        [SerializeField] private Color windup = new Color(0.9f, 0.35f, 0.1f);
        [SerializeField] private Color chasing = new Color(0.6f, 0.2f, 0.15f);
        [SerializeField] private Color dead = new Color(0.2f, 0.2f, 0.18f);
        [SerializeField] private Color hit = Color.white;
        [SerializeField] private float hitFlashSeconds = 0.08f;

        private ZombieController zombie;
        private MaterialPropertyBlock block;
        private float flashLeft;

        private void Start()
        {
            zombie = GetComponent<ZombieController>();
            block = new MaterialPropertyBlock();
            zombie.Brain.StateChanged += OnStateChanged;
            zombie.Health.Damaged += OnDamaged;
            Paint();
        }

        private void Update()
        {
            if (flashLeft <= 0f) return;
            flashLeft -= Time.deltaTime;
            if (flashLeft <= 0f) Paint();
        }

        private void OnDamaged(float amount)
        {
            flashLeft = hitFlashSeconds;
            Paint();
        }

        private void OnStateChanged(ZombieState from, ZombieState to)
        {
            if (to == ZombieState.Dead) body.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Paint();
        }

        private void Paint()
        {
            Color color = flashLeft > 0f ? hit
                : zombie.Brain.State == ZombieState.Dead ? dead
                : zombie.Brain.State == ZombieState.Windup ? windup
                : zombie.Brain.State == ZombieState.Chase || zombie.Brain.State == ZombieState.Recover
                    ? Color.Lerp(normal, chasing, 0.5f)
                : normal;
            block.SetColor(BaseColor, color);
            bodyRenderer.SetPropertyBlock(block);
        }
    }
}

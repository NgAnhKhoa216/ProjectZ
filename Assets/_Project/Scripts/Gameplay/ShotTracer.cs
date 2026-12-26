using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Flashes a line along each shot.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ShotTracer : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter character;
        [SerializeField, Min(0f)] private float visibleSeconds = 0.05f;

        private LineRenderer line;
        private float left;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.enabled = false;
        }

        private void OnEnable() => character.Fired += Show;

        private void OnDisable() => character.Fired -= Show;

        private void Update()
        {
            if (!line.enabled) return;
            left -= Time.deltaTime;
            if (left <= 0f) line.enabled = false;
        }

        private void Show(Vector3 from, Vector3 to)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.enabled = true;
            left = visibleSeconds;
        }
    }
}

using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Flashes a line along each pellet.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ShotTracer : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter character;
        [SerializeField, Min(0f)] private float visibleSeconds = 0.05f;

        private LineRenderer line;
        private float left;
        private int shotFrame = -1;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.enabled = false;
        }

        private void Start() => character.Weapons.Fired += Show;

        private void Update()
        {
            if (!line.enabled) return;
            left -= Time.deltaTime;
            if (left <= 0f) line.enabled = false;
        }

        private void Show(Vector3 from, Vector3 to)
        {
            // Pellets of one shot share a line that runs out and back for each.
            if (shotFrame != Time.frameCount) line.positionCount = 0;
            shotFrame = Time.frameCount;

            int next = line.positionCount;
            line.positionCount = next + 3;
            line.SetPosition(next, from);
            line.SetPosition(next + 1, to);
            line.SetPosition(next + 2, from);
            line.enabled = true;
            left = visibleSeconds;
        }
    }
}

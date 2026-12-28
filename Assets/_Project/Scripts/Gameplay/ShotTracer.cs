using System.Collections.Generic;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Flashes a line from the barrel along each pellet. Runs after the figure has moved the gun.</summary>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ShotTracer : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter character;
        [SerializeField, Min(0f)] private float visibleSeconds = 0.05f;

        private readonly List<(Vector3 From, Vector3 To)> pellets = new List<(Vector3, Vector3)>();
        private LineRenderer line;
        private PlayerFigure figure;
        private float left;
        private int shotFrame = -1;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.enabled = false;
        }

        private void Start()
        {
            figure = character.GetComponentInChildren<PlayerFigure>();
            character.Weapons.Fired += Remember;
        }

        private void LateUpdate()
        {
            line.enabled = left > 0f;
            if (!line.enabled) return;
            left -= Time.deltaTime;

            // Shots are calculated from the middle of the body, so that the gun cannot poke through a wall.
            Vector3 muzzle = figure.Muzzle;
            line.positionCount = 0;
            foreach ((Vector3 from, Vector3 to) in pellets)
            {
                // It hit something nearer than the end of the barrel.
                if (Vector3.Dot(to - muzzle, to - from) <= 0f) continue;
                // Pellets of one shot share a line that runs out and back for each.
                int next = line.positionCount;
                line.positionCount = next + 3;
                line.SetPosition(next, muzzle);
                line.SetPosition(next + 1, to);
                line.SetPosition(next + 2, muzzle);
            }
        }

        private void Remember(Vector3 from, Vector3 to)
        {
            if (shotFrame != Time.frameCount) pellets.Clear();
            shotFrame = Time.frameCount;
            pellets.Add((from, to));
            left = visibleSeconds;
        }
    }
}

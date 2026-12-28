using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Hides the walls between the camera and a target, so that it is never lost behind them. They keep
    /// their shadow, so the light does not change.
    /// </summary>
    public sealed class WallCutaway : MonoBehaviour
    {
        private const float ChestHeight = 1f;
        private const float Radius = 0.5f;
        private const float Reach = 14f;

        // Something lower hides only the feet, and something thinner hardly anything.
        private const float MinHeight = 1.4f;
        private const float MinWidth = 1f;

        [SerializeField] private Transform target;

        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly List<Renderer> parts = new List<Renderer>();
        private readonly List<Renderer> hidden = new List<Renderer>();

        private void LateUpdate()
        {
            foreach (Renderer part in hidden)
            {
                // A door can have been broken since.
                if (part != null) part.shadowCastingMode = ShadowCastingMode.On;
            }

            hidden.Clear();
            Vector3 chest = target.position + Vector3.up * ChestHeight;
            Vector3 toCamera = -transform.forward;
            // The default mask skips characters.
            int count = Physics.SphereCastNonAlloc(chest, Radius, toCamera, hits, Reach, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsInTheWay(hits[i].collider, chest, toCamera)) continue;
                hits[i].collider.GetComponentsInChildren(parts);
                foreach (Renderer part in parts)
                {
                    part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    hidden.Add(part);
                }
            }
        }

        private bool IsInTheWay(Collider other, Vector3 chest, Vector3 toCamera)
        {
            Bounds bounds = other.bounds;
            if (bounds.max.y < target.position.y + MinHeight) return false;
            if (Mathf.Max(bounds.size.x, bounds.size.z) < MinWidth) return false;
            // The ball also touches a wall behind the target.
            if (Vector3.Dot(bounds.ClosestPoint(chest) - chest, toCamera) <= 0f) return false;
            // Floors and roofs hide themselves.
            return other.GetComponentInParent<BuildingRoof>() == null;
        }
    }
}

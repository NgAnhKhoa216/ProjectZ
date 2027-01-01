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

        // Above the chest.
        private static readonly float[] CrownHeights = { 1f, 2.4f, 3.8f };

        [SerializeField] private Transform target;

        private readonly RaycastHit[] hits = new RaycastHit[64];
        private readonly List<Renderer> parts = new List<Renderer>();
        private readonly List<Renderer> hidden = new List<Renderer>();

        // Trees that could be in the way soon. All of them would be too many for every frame.
        private readonly List<ChopTree> near = new List<ChopTree>();
        private float untilLook;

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
            HideCrowns(chest, toCamera);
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

        /// <summary>A crown is much wider than the trunk, which is all that a ray would find.</summary>
        private void HideCrowns(Vector3 chest, Vector3 toCamera)
        {
            const float radius = 1.9f, around = 34f, betweenLooks = 0.5f;
            untilLook -= Time.deltaTime;
            if (untilLook <= 0f)
            {
                untilLook = betweenLooks;
                near.Clear();
                foreach (ChopTree tree in ChopTree.All) if ((tree.transform.position - chest).sqrMagnitude < around * around) near.Add(tree);
            }

            foreach (ChopTree tree in near)
            {
                if (tree == null || tree.IsDown) continue;
                Vector3 offset = tree.transform.position - chest;
                // Most are far away.
                if (Mathf.Abs(offset.x) > Reach || Mathf.Abs(offset.z) > Reach) continue;
                foreach (float height in CrownHeights)
                {
                    Vector3 onTheWay = toCamera * (height / Mathf.Max(0.1f, toCamera.y));
                    float x = onTheWay.x - offset.x, z = onTheWay.z - offset.z;
                    if (x * x + z * z > radius * radius) continue;
                    tree.Look.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    hidden.Add(tree.Look);
                    break;
                }
            }
        }

        private bool IsInTheWay(Collider other, Vector3 chest, Vector3 toCamera)
        {
            // The land itself.
            if (other is MeshCollider) return false;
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

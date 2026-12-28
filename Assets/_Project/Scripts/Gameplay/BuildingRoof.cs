using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Hides a roof while the viewer is under it. The hidden roof still casts its shadow, so
    /// inside stays dark even by day.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class BuildingRoof : MonoBehaviour
    {
        private static readonly List<BuildingRoof> All = new List<BuildingRoof>();

        [SerializeField] private Transform viewer;

        // Shared, because they are only used within one call.
        private static readonly Collider[] Found = new Collider[64];
        private static readonly List<Renderer> Parts = new List<Renderer>();

        private readonly List<Renderer> hidden = new List<Renderer>();
        private Renderer roof;

        private void Awake() => roof = GetComponent<Renderer>();

        private void Update()
        {
            foreach (Renderer part in hidden)
            {
                if (part != null) part.forceRenderingOff = false;
            }

            hidden.Clear();
            bool isUnder = Covers(viewer.position);
            roof.shadowCastingMode = isUnder ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (isUnder) HideWhatStandsOnIt();
        }

        /// <summary>Boxes, zombies and teammates on the roof would otherwise float above the viewer.</summary>
        private void HideWhatStandsOnIt()
        {
            const float height = 3f;
            Bounds bounds = roof.bounds;
            // Not to the very edge, where stairs and walls begin.
            var half = new Vector3(bounds.extents.x - 0.4f, height / 2f, bounds.extents.z - 0.4f);
            var center = new Vector3(bounds.center.x, bounds.max.y + 0.1f + half.y, bounds.center.z);
            int count = Physics.OverlapBoxNonAlloc(center, half, Found, Quaternion.identity, Physics.AllLayers);
            for (int i = 0; i < count; i++)
            {
                Found[i].GetComponentsInChildren(Parts);
                foreach (Renderer part in Parts)
                {
                    part.forceRenderingOff = true;
                    hidden.Add(part);
                }
            }
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        public static IEnumerable<Bounds> Buildings
        {
            get
            {
                foreach (BuildingRoof building in All) yield return building.roof.bounds;
            }
        }

        /// <summary>Size of the building around a place in square metres, or 0 outdoors.</summary>
        public static float AreaAround(Vector3 position)
        {
            foreach (BuildingRoof building in All)
            {
                if (!building.Covers(position)) continue;
                Vector3 size = building.roof.bounds.size;
                return size.x * size.z;
            }

            return 0f;
        }

        private bool Covers(Vector3 position)
        {
            Bounds bounds = roof.bounds;
            return position.y < bounds.min.y
                && position.x > bounds.min.x && position.x < bounds.max.x
                && position.z > bounds.min.z && position.z < bounds.max.z;
        }
    }
}

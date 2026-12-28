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

        private Renderer roof;

        private void Awake() => roof = GetComponent<Renderer>();

        private void Update()
        {
            roof.shadowCastingMode = Covers(viewer.position) ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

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

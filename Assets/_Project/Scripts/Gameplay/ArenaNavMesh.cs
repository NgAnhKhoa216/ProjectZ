using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectZ.Gameplay
{
    /// <summary>Builds the walkable area from this object's child colliders when the scene loads.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class ArenaNavMesh : MonoBehaviour
    {
        [SerializeField] private Bounds bounds = new Bounds(Vector3.zero, new Vector3(60f, 10f, 60f));

        private NavMeshDataInstance instance;

        /// <summary>Parent of everything solid in the open scene.</summary>
        public static Transform World { get; private set; }

        private void OnEnable()
        {
            World = transform;
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform, Physics.AllLayers, NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(
                NavMesh.GetSettingsByIndex(0), sources, bounds, Vector3.zero, Quaternion.identity);
            instance = NavMesh.AddNavMeshData(data);
        }

        private void OnDisable() => instance.Remove();
    }
}

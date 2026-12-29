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

        /// <summary>The ways through windows, which only some zombies may take. Not named in the project settings.</summary>
        public const int WindowArea = 3;

        /// <summary>Metres of detour that a zombie prefers to a window.</summary>
        private const float WindowCost = 6f;

        /// <summary>For a crowd that keeps looking for new ways. The default of 100 lets it stand around.</summary>
        private const int PathStepsPerFrame = 500;
        private const float VoxelSize = 0.2f;

        private readonly List<NavMeshLinkInstance> links = new List<NavMeshLinkInstance>();
        private NavMeshDataInstance instance;

        /// <summary>Parent of everything solid in the open scene.</summary>
        public static Transform World { get; private set; }

        private void OnEnable()
        {
            World = transform;
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform, Physics.AllLayers, NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            // A little coarser than the default, which takes much longer on a large map.
            settings.overrideVoxelSize = true;
            settings.voxelSize = VoxelSize;
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            Debug.Log($"The ways of the zombies were found in {watch.ElapsedMilliseconds} ms.");
            instance = NavMesh.AddNavMeshData(data);
            NavMesh.pathfindingIterationsPerFrame = PathStepsPerFrame;
            foreach (WindowPane window in GetComponentsInChildren<WindowPane>()) Link(window);
        }

        private void OnDisable()
        {
            foreach (NavMeshLinkInstance link in links) NavMesh.RemoveLink(link);
            links.Clear();
            instance.Remove();
        }

        /// <summary>Lets zombies plan a way through a window that has a floor on both sides.</summary>
        private void Link(WindowPane window)
        {
            const float reach = 0.6f, maxStep = 0.4f;
            window.GetFloor(out Vector3 front, out Vector3 back);
            if (!NavMesh.SamplePosition(front, out NavMeshHit from, reach, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(back, out NavMeshHit to, reach, NavMesh.AllAreas)
                || Mathf.Abs(from.position.y - to.position.y) > maxStep) return;
            links.Add(NavMesh.AddLink(new NavMeshLinkData
            {
                startPosition = from.position, endPosition = to.position, costModifier = WindowCost,
                bidirectional = true, area = WindowArea, agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID
            }));
        }
    }
}

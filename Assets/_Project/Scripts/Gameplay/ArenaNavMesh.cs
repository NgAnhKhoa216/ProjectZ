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
            CloseInsides(sources);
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

        /// <summary>
        /// A box is hollow for the builder, so somebody could stand in a ship and strike through its side. Their insides are
        /// closed here. Their upper sides stay open.
        /// </summary>
        private void CloseInsides(List<NavMeshBuildSource> sources)
        {
            // Nobody fits into a lower or thinner one anyway.
            const float lowest = 1.6f, thinnest = 1f, above = 0.5f, below = 1f;
            const int notWalkable = 1;
            foreach (BoxCollider box in GetComponentsInChildren<BoxCollider>())
            {
                Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
                if (box.isTrigger || size.y < lowest || Mathf.Min(size.x, size.z) < thinnest) continue;
                Vector3 middle = box.transform.TransformPoint(box.center) - box.transform.up * ((above + below) / 2f);
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox, area = notWalkable, size = new Vector3(size.x, size.y - above + below, size.z),
                    transform = Matrix4x4.TRS(middle, box.transform.rotation, Vector3.one)
                });
            }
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

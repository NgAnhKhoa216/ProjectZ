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

        // Of the last scene, because a new game usually is in the same one.
        private static string knownName;
        private static NavMeshData known;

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
            string title = $"{gameObject.scene.name}-{KeyOf(settings, sources, bounds)}";
            if (known == null || knownName != title)
            {
                known = Resources.Load<NavMeshData>($"{Folder}/{title}");
                if (known == null)
                {
                    known = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                    Keep(known, title);
                }

                knownName = title;
            }

            Debug.Log($"The ways of the zombies were there after {watch.ElapsedMilliseconds} ms.");
            instance = NavMesh.AddNavMeshData(known);
            NavMesh.pathfindingIterationsPerFrame = PathStepsPerFrame;
            foreach (WindowPane window in GetComponentsInChildren<WindowPane>()) Link(window);
        }

        /// <summary>A number that changes with everything that the ways depend on.</summary>
        private static string KeyOf(in NavMeshBuildSettings settings, List<NavMeshBuildSource> sources, Bounds bounds)
        {
            const ulong start = 14695981039346656037;
            ulong key = start, all = 0;
            Add(settings.agentRadius);
            Add(settings.agentHeight);
            Add(settings.agentSlope);
            Add(settings.agentClimb);
            Add(settings.voxelSize);
            AddPlace(bounds.center);
            AddPlace(bounds.size);
            foreach (NavMeshBuildSource source in sources)
            {
                // Added up, because they do not always come in the same order.
                all = unchecked(all + key);
                key = start;
                Add((int)source.shape);
                Add(source.area);
                AddPlace(source.size);
                for (int i = 0; i < 12; i++) Add(source.transform[i % 3, i / 3]);
                if (!(source.sourceObject is Mesh mesh)) continue;
                Add(mesh.vertexCount);
                AddPlace(mesh.bounds.center);
                AddPlace(mesh.bounds.size);
            }

            return unchecked(all + key).ToString("x16");

            void AddPlace(Vector3 place)
            {
                Add(place.x);
                Add(place.y);
                Add(place.z);
            }

            // In steps of a millimetre, because computers round differently.
            void Add(float value) => key = unchecked((key ^ (ulong)(long)Mathf.RoundToInt(value * 1000f)) * 1099511628211);
        }

        private const string Folder = "Ways";

        /// <summary>
        /// Finding the ways takes seconds. The editor saves them, so that the next start and every build made on this computer
        /// only have to load them. Without the file, or after any change, they are found again.
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void Keep(NavMeshData data, string title)
        {
#if UNITY_EDITOR
            // Not while the scene is still loading.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                const string resources = "Assets/_Project/Resources";
                if (data == null || UnityEditor.AssetDatabase.Contains(data)) return;
                if (!UnityEditor.AssetDatabase.IsValidFolder($"{resources}/{Folder}")) UnityEditor.AssetDatabase.CreateFolder(resources, Folder);
                // Those from before a change of the same scene.
                string scene = title.Substring(0, title.LastIndexOf('-') + 1);
                foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:NavMeshData", new[] { $"{resources}/{Folder}" }))
                {
                    string old = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetFileName(old).StartsWith(scene, System.StringComparison.Ordinal)) UnityEditor.AssetDatabase.DeleteAsset(old);
                }

                UnityEditor.AssetDatabase.CreateAsset(data, $"{resources}/{Folder}/{title}.asset");
            };
#endif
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

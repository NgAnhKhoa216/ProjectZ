using System.Collections.Generic;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Grass, ferns and flowers around the camera. The town plan tells where something may grow. The rest
    /// follows from the place, so it is the same on every computer and after every start.
    /// </summary>
    public sealed class GrassField : MonoBehaviour
    {
        /// <summary>One draw call takes at most 1023, so a chunk has 13 x 13 cells with 2 plants.</summary>
        private const int PlantsPerCell = 2;
        private const int CellsPerChunk = 13;
        // The second is the light leaves of the first, in the same places.
        private const int Bush = 4, BushTips = 5;
        private const float ViewDistance = 46f;

        /// <summary>Snow this deep covers everything but the bushes.</summary>
        private const float BuriedBelow = 0.45f;

        [Tooltip("Short grass, tall grass, fern, flowers and bush.")]
        [SerializeField] private Mesh[] shapes;
        [SerializeField] private Material[] materials;

        private readonly Dictionary<Vector2Int, List<Matrix4x4>[]> chunks = new Dictionary<Vector2Int, List<Matrix4x4>[]>();
        private readonly Plane[] planes = new Plane[6];

        // One bit for each square metre, from the south west, row by row.
        private byte[] free;
        private readonly int size = (int)(TownLand.HalfWidth * 2f);
        private readonly int rows = (int)(TownLand.HalfDepth * 2f);

        /// <summary>From 0 to 1.</summary>
        public float SnowCover { get; set; }

        private void Awake() => free = TownShapes.Current.Grass;

        private void LateUpdate()
        {
            Camera view = Camera.main;
            if (view == null) return;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            Transform eye = view.transform;
            // Where the view meets the ground.
            Vector3 middle = eye.position;
            for (int i = 0; i < 3; i++) middle = eye.position + eye.forward * ((eye.position.y - TownView.GroundAt(middle.x, middle.z)) / Mathf.Max(0.1f, -eye.forward.y));
            int reach = Mathf.CeilToInt(ViewDistance / CellsPerChunk);
            Vector2Int center = new Vector2Int(Mathf.FloorToInt((middle.x + size / 2f) / CellsPerChunk), Mathf.FloorToInt((middle.z + rows / 2f) / CellsPerChunk));
            for (int x = center.x - reach; x <= center.x + reach; x++)
            {
                for (int z = center.y - reach; z <= center.y + reach; z++) DrawChunk(new Vector2Int(x, z));
            }
        }

        private void DrawChunk(Vector2Int chunk)
        {
            if (chunk.x < 0 || chunk.y < 0 || chunk.x * CellsPerChunk >= size || chunk.y * CellsPerChunk >= rows) return;
            var corner = new Vector3(chunk.x * CellsPerChunk - size / 2f, 0f, chunk.y * CellsPerChunk - rows / 2f);
            var bounds = new Bounds(corner + new Vector3(CellsPerChunk / 2f, 0.4f + TownView.GroundAt(corner.x + CellsPerChunk / 2f, corner.z + CellsPerChunk / 2f), CellsPerChunk / 2f), new Vector3(CellsPerChunk + 1f, 1f + CellsPerChunk * TownLayout.SteepestGround * 2f, CellsPerChunk + 1f));
            if (!GeometryUtility.TestPlanesAABB(planes, bounds)) return;
            if (!chunks.TryGetValue(chunk, out List<Matrix4x4>[] plants)) chunks.Add(chunk, plants = Grow(chunk));
            for (int kind = 0; kind < shapes.Length; kind++)
            {
                if (plants[kind].Count == 0 || kind < Bush && SnowCover > BuriedBelow) continue;
                Graphics.DrawMeshInstanced(shapes[kind], 0, materials[kind], plants[kind], null,
                    kind >= Bush ? ShadowCastingMode.On : ShadowCastingMode.Off, true);
            }
        }

        private List<Matrix4x4>[] Grow(Vector2Int chunk)
        {
            var plants = new List<Matrix4x4>[shapes.Length];
            for (int kind = 0; kind < plants.Length; kind++) plants[kind] = new List<Matrix4x4>();
            for (int x = chunk.x * CellsPerChunk; x < Mathf.Min(size, (chunk.x + 1) * CellsPerChunk); x++)
            {
                for (int z = chunk.y * CellsPerChunk; z < Mathf.Min(rows, (chunk.y + 1) * CellsPerChunk); z++)
                {
                    int bit = z * size + x;
                    if ((free[bit / 8] & (1 << (bit % 8))) == 0) continue;
                    // Meadows and bare places take turns.
                    float lush = Mathf.PerlinNoise(x * 0.07f + 40f, z * 0.07f + 90f);
                    for (int i = 0; i < PlantsPerCell; i++)
                    {
                        float roll = Roll(bit * 7 + i * 5);
                        if (roll > lush * 1.5f) continue;
                        float what = Roll(bit * 7 + i * 5 + 1);
                        int kind = what > 0.992f ? Bush : what < 0.03f ? 3 : what < 0.08f && lush > 0.5f ? 2 : what < (lush - 0.35f) * 1.1f ? 1 : 0;
                        var place = new Vector3(x + Roll(bit * 7 + i * 5 + 2) - size / 2f, 0f, z + Roll(bit * 7 + i * 5 + 3) - rows / 2f);
                        place.y = TownView.GroundAt(place.x, place.z);
                        plants[kind].Add(Matrix4x4.TRS(place, Quaternion.Euler(0f, Roll(bit * 7 + i * 5 + 4) * 360f, 0f), Vector3.one * (0.8f + 0.6f * roll)));
                    }
                }
            }

            // A scene from before they were there does not have them.
            if (plants.Length > BushTips) plants[BushTips] = plants[Bush];
            return plants;
        }

        /// <summary>Always the same number from 0 to 1 for the same seed.</summary>
        private static float Roll(int seed)
        {
            unchecked
            {
                uint n = (uint)seed * 2654435761u;
                n = (n ^ (n >> 15)) * 2246822519u;
                n ^= n >> 13;
                return (n & 0xFFFF) / 65535f;
            }
        }
    }
}

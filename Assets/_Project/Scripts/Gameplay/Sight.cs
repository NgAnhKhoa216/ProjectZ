using ProjectZ.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Darkens everything behind the player at this computer, and hides the zombies there. The shade is flat
    /// in front of the camera, which works because nothing gets smaller with distance.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class Sight : MonoBehaviour
    {
        private const float Darkness = 0.78f;
        private const float FadeSeconds = 0.35f;

        /// <summary>A zombie that is seen less than this is not drawn.</summary>
        private const float LeastSeen = 0.3f;
        private const int Segments = 72;
        private static readonly float[] Rings = { 0f, ViewCone.ClearReach, 2.1f, 2.6f, 3f, ViewCone.DarkReach, 90f };

        private static Sight current;

        private readonly Vector3[] corners = new Vector3[Rings.Length * Segments];
        private readonly Color[] colors = new Color[Rings.Length * Segments];
        private PlayerCharacter player;
        private Camera view;
        private Mesh mesh;
        private MeshRenderer shade;
        private float strength;

        /// <summary>Starts it for a camera and the player that it follows.</summary>
        public static void Begin(Camera camera, PlayerCharacter player)
        {
            // Without this material the game is from before an update, and then it is only not dark.
            if (Hazards.Current == null || Hazards.Current.Plain == null) return;
            var sight = new GameObject("Sight").AddComponent<Sight>();
            sight.transform.SetParent(camera.transform, false);
            sight.view = camera;
            sight.player = player;
            sight.Create();
            current = sight;
        }

        /// <summary>Whether the player at this computer sees somebody at a place.</summary>
        public static bool Sees(Vector3 place) => current == null || current.strength < 0.5f || current.SeenAt(place) >= LeastSeen;

        private float SeenAt(Vector3 place)
        {
            Vector3 way = place - player.transform.position;
            way.y = 0f;
            return ViewCone.At(Vector3.Angle(player.transform.forward, way), way.magnitude);
        }

        private void Create()
        {
            mesh = new Mesh { name = "Sight" };
            mesh.MarkDynamic();
            var triangles = new int[(Rings.Length - 1) * Segments * 6];
            int at = 0;
            for (int ring = 0; ring < Rings.Length - 1; ring++)
            {
                for (int i = 0; i < Segments; i++)
                {
                    int inner = ring * Segments + i, next = ring * Segments + (i + 1) % Segments;
                    foreach (int corner in new[] { inner, inner + Segments, next, next, inner + Segments, next + Segments }) triangles[at++] = corner;
                }
            }

            mesh.vertices = corners;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            shade = gameObject.AddComponent<MeshRenderer>();
            shade.sharedMaterial = Hazards.Current.Plain;
            shade.shadowCastingMode = ShadowCastingMode.Off;
            shade.receiveShadows = false;
            // Over fire, smoke and fog.
            shade.sortingOrder = 100;
        }

        private void OnDestroy() => Destroy(mesh);

        /// <summary>In a car there are mirrors, and nobody looks while asleep, dead or in a scene.</summary>
        private bool IsNeeded => player.Car == null && !player.IsSleeping && !player.Health.IsDead && !player.Scene.HasValue;

        // After the camera has moved, which is its parent.
        private void LateUpdate()
        {
            strength = Mathf.MoveTowards(strength, IsNeeded ? 1f : 0f, Time.deltaTime / FadeSeconds);
            shade.enabled = strength > 0f;
            if (!shade.enabled) return;
            const float eyes = 0.9f, distance = 0.1f;
            Transform lens = view.transform;
            Vector3 middle = lens.InverseTransformPoint(player.transform.position + Vector3.up * eyes);
            Vector3 north = lens.InverseTransformDirection(player.transform.forward), east = lens.InverseTransformDirection(player.transform.right);
            for (int i = 0; i < Segments; i++)
            {
                float angle = 360f * i / Segments, turn = angle * Mathf.Deg2Rad, away = angle > 180f ? 360f - angle : angle;
                Vector3 way = north * Mathf.Cos(turn) + east * Mathf.Sin(turn);
                for (int ring = 0; ring < Rings.Length; ring++)
                {
                    Vector3 corner = middle + way * Rings[ring];
                    corner.z = view.nearClipPlane + distance;
                    corners[ring * Segments + i] = corner;
                    colors[ring * Segments + i] = new Color(0.01f, 0.012f, 0.02f, Darkness * strength * (1f - ViewCone.At(away, Rings[ring])));
                }
            }

            mesh.vertices = corners;
            mesh.colors = colors;
        }
    }
}

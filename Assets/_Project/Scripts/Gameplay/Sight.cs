using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Everything behind the player at this computer is seen as through frosted glass, and zombies there, or behind a wall, are not drawn.
    /// The shade is flat in front of the camera, which works because nothing gets smaller with distance. The own
    /// body is drawn once more on top of it.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class Sight : MonoBehaviour
    {
        /// <summary>How dark it is instead, on a computer that cannot show the blur.</summary>
        private const float Darkness = 0.25f;
        private static readonly int Middle = Shader.PropertyToID("_Middle"), Light = Shader.PropertyToID("_Light");
        private const float FadeSeconds = 0.35f;

        /// <summary>A zombie that is seen less than this is not drawn.</summary>
        private const float LeastSeen = 0.3f;

        /// <summary>After all transparent things, and the body after the shade.</summary>
        private const int ShadeOrder = 100, BodyOrder = 101, BodyQueue = 3600;
        private const float Far = 90f;

        private static Sight current;

        /// <summary>To each side: fine steps over the edge, and a few for the rest. The edge moves, and these move with it.</summary>
        private const int EdgeSteps = 6, RestSteps = 14;
        private const int Count = (EdgeSteps + RestSteps) * 2;
        private readonly float[] angles = new float[Count];

        /// <summary>Degrees to each side that are clear right now.</summary>
        private float clear = ViewCone.ByDay;

        private readonly Vector3[] corners = new Vector3[Count * 3];
        private readonly Color[] colors = new Color[Count * 3];
        private readonly Dictionary<Material, Material> onTop = new Dictionary<Material, Material>();
        private readonly List<Renderer> parts = new List<Renderer>();
        private readonly List<Material> looks = new List<Material>();
        private PlayerCharacter player;
        private Camera view;
        private Mesh mesh;
        private MeshRenderer shade;
        private Material blur;
        private float strength;
        private float untilBody;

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

        /// <summary>From one side of the blur around the back to the other.</summary>
        private void FindAngles()
        {
            for (int i = 0; i < Count / 2; i++)
            {
                float side = i < EdgeSteps ? clear + ViewCone.Edge * i / (EdgeSteps - 1f) : Mathf.Lerp(clear + ViewCone.Edge, 180f, (i - EdgeSteps + 1f) / RestSteps);
                angles[i] = side;
                angles[Count - 1 - i] = 360f - side;
            }
        }

        /// <summary>Whether the player at this computer sees somebody at a place. Walls are in the way, and fences are not.</summary>
        public static bool Sees(Vector3 place)
        {
            const float eyes = 1.6f, head = 1.5f;
            if (current == null || current.strength < 0.5f) return true;
            Vector3 from = current.player.transform.position, way = place - from;
            way.y = 0f;
            if (way.sqrMagnitude < ViewCone.Touch * ViewCone.Touch) return true;
            if (ViewCone.At(Vector3.Angle(current.player.transform.forward, way), current.clear) < LeastSeen) return false;
            // The default mask has no characters, cars or window glass.
            return !Physics.Linecast(from + Vector3.up * eyes, place + Vector3.up * head, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                // Nobody hides behind a trunk or a post.
                || Mathf.Max(hit.collider.bounds.size.x, hit.collider.bounds.size.z) < 0.9f;
        }

        private void Create()
        {
            mesh = new Mesh { name = "Sight" };
            mesh.MarkDynamic();
            const int count = Count;
            int at = 0;
            var triangles = new int[count * 12];
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < count; i++)
                {
                    int inner = ring * count + i, next = ring * count + (i + 1) % count;
                    foreach (int corner in new[] { inner, inner + count, next, next, inner + count, next + count }) triangles[at++] = corner;
                }
            }

            mesh.vertices = corners;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            shade = gameObject.AddComponent<MeshRenderer>();
            // In Resources, so that it is in every build without a scene that knows it.
            var shader = Resources.Load<Shader>("SightBlur");
            if (shader != null && shader.isSupported)
            {
                blur = new Material(shader);
                // The picture without anything transparent, which the blur is made of.
                view.GetUniversalAdditionalCameraData().requiresColorOption = CameraOverrideOption.On;
            }

            shade.sharedMaterial = blur != null ? blur : Hazards.Current.Plain;
            shade.shadowCastingMode = ShadowCastingMode.Off;
            shade.receiveShadows = false;
            shade.sortingOrder = ShadeOrder;
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            if (blur != null) Destroy(blur);
            foreach (Material look in onTop.Values) Destroy(look);
        }

        /// <summary>In a car there are mirrors, and nobody looks while asleep, dead or in a scene.</summary>
        private bool IsNeeded => player.Car == null && !player.IsSleeping && !player.Health.IsDead && !player.Scene.HasValue;

        /// <summary>
        /// The last part of a body is drawn with every material that is left over. So one more of the same look,
        /// which comes after the shade, shows the body there without a second body.
        /// </summary>
        private void KeepBodyOnTop()
        {
            const float betweenLooks = 0.25f;
            untilBody -= Time.deltaTime;
            if (untilBody > 0f) return;
            untilBody = betweenLooks;
            player.GetComponentsInChildren(true, parts);
            foreach (Renderer part in parts)
            {
                if (part is ParticleSystemRenderer || part is LineRenderer) continue;
                part.GetSharedMaterials(looks);
                if (looks.Count == 0 || looks[looks.Count - 1] == null || looks[looks.Count - 1].renderQueue == BodyQueue) continue;
                Material look = looks[looks.Count - 1];
                if (!onTop.TryGetValue(look, out Material top)) onTop.Add(look, top = new Material(look) { renderQueue = BodyQueue });
                looks.Add(top);
                part.sharedMaterials = looks.ToArray();
                part.sortingOrder = BodyOrder;
            }
        }

        // After the camera has moved, which is its parent.
        private void LateUpdate()
        {
            strength = Mathf.MoveTowards(strength, IsNeeded ? 1f : 0f, Time.deltaTime / FadeSeconds);
            KeepBodyOnTop();
            shade.enabled = strength > 0f;
            if (!shade.enabled) return;
            const float distance = 0.1f, half = 0.9f, degreesPerSecond = 60f, darkest = 0.45f;
            float daylight = player.Session.Clock.Daylight;
            clear = Mathf.MoveTowards(clear, ViewCone.AngleAt(daylight, player.IsLightOn), degreesPerSecond * Time.deltaTime);
            FindAngles();
            Transform lens = view.transform;
            Vector3 middle = lens.InverseTransformPoint(player.transform.position);
            Vector3 north = lens.InverseTransformDirection(player.transform.forward), east = lens.InverseTransformDirection(player.transform.right);
            if (blur != null) blur.SetFloat(Light, Mathf.Lerp(darkest, 1f, daylight));
            if (blur != null) blur.SetVector(Middle, lens.InverseTransformPoint(player.transform.position + Vector3.up * half));
            float most = (blur != null ? 1f : Darkness) * strength;
            for (int i = 0; i < Count; i++)
            {
                float turn = angles[i] * Mathf.Deg2Rad;
                Vector3 way = north * Mathf.Cos(turn) + east * Mathf.Sin(turn);
                var color = new Color(0f, 0f, 0f, most * (1f - ViewCone.At(Mathf.Min(angles[i], 360f - angles[i]), clear)));
                for (int ring = 0; ring < 3; ring++)
                {
                    Vector3 corner = middle + way * (ring == 0 ? 0f : ring == 1 ? ViewCone.Feet : Far);
                    corner.z = view.nearClipPlane + distance;
                    corners[ring * Count + i] = corner;
                    colors[ring * Count + i] = ring == 0 ? Color.clear : color;
                }
            }

            mesh.vertices = corners;
            mesh.colors = colors;
        }
    }
}

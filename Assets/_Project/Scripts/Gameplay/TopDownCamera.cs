using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Follows a target from a fixed angle. Isometric: nothing gets smaller with distance.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Range(20f, 89f)] private float viewPitch = 42f;
        [SerializeField] private float viewYaw = 45f;

        [Tooltip("Metres from the middle of the screen to its upper edge.")]
        [SerializeField, Min(1f)] private float halfHeight = 9f;

        [Tooltip("Does not change the size of anything. Far enough to be above the highest roof.")]
        [SerializeField, Min(1f)] private float viewDistance = 32f;
        [SerializeField, Min(0f)] private float smoothSeconds = 0.12f;

        [Tooltip("Of the normal view, while the target is in a building, and while it looks through a scope.")]
        [SerializeField, Range(0.3f, 1f)] private float indoorView = 0.72f;
        [SerializeField, Range(0.3f, 1f)] private float scopeView = 0.8f;
        [SerializeField, Min(0.01f)] private float zoomSeconds = 0.3f;

        [Tooltip("Of the normal view, in a car at full speed, and how far ahead of it the view is.")]
        [SerializeField, Range(1f, 2f)] private float carView = 1.55f;
        [SerializeField, Min(0f)] private float carAheadSeconds = 0.45f;

        private const float ShakeSeconds = 0.45f;
        private const float ShakeRange = 26f;

        private static float shake;

        private Vector3 velocity;
        private Vector3 smooth;
        private float zoomVelocity;
        private Camera view;
        private PlayerCharacter player;
        private LocalPlayerInput input;

        private void Awake()
        {
            view = GetComponent<Camera>();
            player = target.GetComponent<PlayerCharacter>();
            input = target.GetComponent<LocalPlayerInput>();
            view.orthographic = true;
            view.orthographicSize = halfHeight;
            view.farClipPlane = viewDistance * 4f;
            // Everything is equally far away now, so fog would only make all of it grey.
            RenderSettings.fog = false;
        }

        private void Start()
        {
            shake = 0f;
            Sight.Begin(view, player);
            smooth = Goal();
            transform.SetPositionAndRotation(smooth, Rotation);
        }

        /// <summary>Something heavy happened at a place.</summary>
        /// <param name="place">Further away it shakes less.</param>
        /// <param name="strength">1 is an explosion right here.</param>
        public static void Shake(Vector3 place, float strength)
        {
            Vector3 view = Camera.main.transform.position;
            // On the ground plane of the picture. The camera itself hangs far above.
            Vector3 aside = Vector3.ProjectOnPlane(place - view, Camera.main.transform.forward);
            shake = Mathf.Clamp01(Mathf.Max(shake, strength * 1.8f * (1f - aside.magnitude / ShakeRange)));
        }

        private void LateUpdate()
        {
            transform.rotation = Rotation;
            smooth = Vector3.SmoothDamp(smooth, Goal(), ref velocity, smoothSeconds);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime / ShakeSeconds);
            float strength = shake * shake;
            transform.position = smooth + transform.right * ((Mathf.PerlinNoise(Time.time * 28f, 0f) - 0.5f) * strength)
                + transform.up * ((Mathf.PerlinNoise(0f, Time.time * 28f) - 0.5f) * strength);

            if (player.Scene.HasValue && ArrivalStage.Current != null)
            {
                view.orthographicSize = halfHeight * ArrivalStage.Current.View;
                return;
            }

            float wanted = halfHeight * GameSettings.View;
            if (player.Car == null && BuildingRoof.AreaAround(target.position) > 0f) wanted *= indoorView;
            if (player.IsAiming && player.Weapons.Current.Config.HasScope) wanted *= scopeView;
            if (player.Car != null) wanted *= Mathf.Lerp(1.15f, carView, player.Car.SpeedShare);
            // Slowly down to the body.
            const float deadView = 0.5f, deadSeconds = 1.6f;
            bool isDead = player.Health.IsDead;
            if (isDead) wanted = halfHeight * deadView;
            view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, wanted, ref zoomVelocity, isDead ? deadSeconds : zoomSeconds);
        }

        private Quaternion Rotation => Quaternion.Euler(viewPitch, viewYaw, 0f);

        private Vector3 Goal()
        {
            Vector3 middle = target.position;
            // The body is not where the character already stands.
            if (player.Scene.HasValue && ArrivalStage.Current != null) middle -= ArrivalStage.Current.Way * player.Scene.Value.Back;
            else if (player.IsAiming)
            {
                // From the place on the screen and not in the world, or the view would run after itself.
                Vector2 pointer = Vector2.ClampMagnitude(input.PointerFromMiddle, 1f);
                middle += Quaternion.Euler(0f, viewYaw, 0f) * new Vector3(pointer.x, 0f, pointer.y)
                    * player.Weapons.Current.Config.AimDistance;
            }
            // What comes is more important than what was.
            else if (player.Car != null) middle += player.Car.transform.forward * (player.Car.Speed * carAheadSeconds);

            return middle - Rotation * Vector3.forward * viewDistance;
        }
    }
}

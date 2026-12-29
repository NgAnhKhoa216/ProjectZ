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

        private Vector3 velocity;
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

        private void Start() => transform.SetPositionAndRotation(Goal(), Rotation);

        private void LateUpdate()
        {
            transform.rotation = Rotation;
            transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, smoothSeconds);

            float wanted = halfHeight * GameSettings.View;
            if (player.Car == null && BuildingRoof.AreaAround(target.position) > 0f) wanted *= indoorView;
            if (player.IsAiming && player.Weapons.Current.Config.HasScope) wanted *= scopeView;
            if (player.Car != null) wanted *= Mathf.Lerp(1.15f, carView, player.Car.SpeedShare);
            view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, wanted, ref zoomVelocity, zoomSeconds);
        }

        private Quaternion Rotation => Quaternion.Euler(viewPitch, viewYaw, 0f);

        private Vector3 Goal()
        {
            Vector3 middle = target.position;
            if (player.IsAiming)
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

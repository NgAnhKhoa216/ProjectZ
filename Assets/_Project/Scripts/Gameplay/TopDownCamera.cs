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

        private Vector3 velocity;

        private void Awake()
        {
            var view = GetComponent<Camera>();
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
        }

        private Quaternion Rotation => Quaternion.Euler(viewPitch, viewYaw, 0f);

        private Vector3 Goal() => target.position - Rotation * Vector3.forward * viewDistance;
    }
}

using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Follows a target from a fixed 3/4 angle.</summary>
    public sealed class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Range(20f, 89f)] private float pitch = 55f;
        [SerializeField] private float yaw = 45f;
        [SerializeField, Min(1f)] private float distance = 17f;
        [SerializeField, Min(0f)] private float smoothSeconds = 0.12f;

        private Vector3 velocity;

        private void Start() => transform.position = Goal();

        private void LateUpdate() =>
            transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, smoothSeconds);

        private Vector3 Goal()
        {
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            return target.position - transform.forward * distance;
        }
    }
}

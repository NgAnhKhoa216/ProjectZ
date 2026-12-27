using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Hides a roof while the viewer is under it. The hidden roof still casts its shadow, so
    /// inside stays dark even by day.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class BuildingRoof : MonoBehaviour
    {
        [SerializeField] private Transform viewer;

        private Renderer roof;

        private void Awake() => roof = GetComponent<Renderer>();

        private void Update()
        {
            Bounds bounds = roof.bounds;
            Vector3 position = viewer.position;
            bool isUnder = position.x > bounds.min.x && position.x < bounds.max.x
                && position.z > bounds.min.z && position.z < bounds.max.z;
            roof.shadowCastingMode = isUnder ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>Placeholder look: a box sized per weapon that sweeps sideways on a swing.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter character;
        [SerializeField, Min(0.01f)] private float swingSeconds = 0.18f;
        [SerializeField] private float swingDegrees = 100f;

        private Vector3 restPosition;
        private float swingLeft;

        private void Start()
        {
            restPosition = transform.localPosition;
            // It is right in front of the flashlight and would darken half of the beam.
            GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            character.Weapons.Swung += StartSwing;
        }

        private void LateUpdate()
        {
            transform.localScale = character.Weapons.Current.Config.ModelSize;

            swingLeft = Mathf.Max(0f, swingLeft - Time.deltaTime);
            float angle = swingLeft > 0f
                ? Mathf.Lerp(-swingDegrees, swingDegrees, swingLeft / swingSeconds) * 0.5f
                : 0f;
            Quaternion turn = Quaternion.Euler(0f, angle, 0f);
            transform.localPosition = turn * restPosition;
            transform.localRotation = turn;
        }

        private void StartSwing() => swingLeft = swingSeconds;
    }
}

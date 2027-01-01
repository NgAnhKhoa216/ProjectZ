using System;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A structure with two leaves that opens. While open its collider is a trigger, so everybody walks
    /// through and it can still be found. The manager decides when it moves.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Door : MonoBehaviour, IInteractable
    {
        private const float OpenDegrees = 95f;
        private const float DegreesPerSecond = 380f;
        private const float QuietDegreesPerSecond = 130f;

        [SerializeField] private Transform leftHinge;
        [SerializeField] private Transform rightHinge;

        private float degrees;

        // In its place by now.
        private void Start()
        {
            if (TownView.DressDoor(transform.position, new[] { leftHinge, rightHinge }, GetComponent<BoxCollider>().size.y)) GetComponent<Structure>().KeepLooks();
        }

        /// <summary>Raised when a player wants to open or close it.</summary>
        public event Action<PlayerCharacter> Used;

        public bool IsOpen { get; private set; }
        public bool IsQuiet { get; private set; }
        public string Verb => IsOpen ? "Close door" : "Open door";
        public bool IsEmpty => false;
        public float Seconds => 0f;

        public bool Interact(PlayerCharacter player)
        {
            Used?.Invoke(player);
            return true;
        }

        /// <param name="isOpen">Whether it is open now.</param>
        /// <param name="isQuiet">Whether it was moved carefully, which is slower.</param>
        public void SetOpen(bool isOpen, bool isQuiet)
        {
            IsOpen = isOpen;
            IsQuiet = isQuiet;
            // It turns in Update, which a door that stands still does not need.
            enabled = true;
            GetComponent<BoxCollider>().isTrigger = isOpen;
        }

        private void Update()
        {
            float wanted = IsOpen ? OpenDegrees : 0f;
            if (degrees == wanted)
            {
                enabled = false;
                return;
            }

            degrees = Mathf.MoveTowards(degrees, wanted,
                (IsQuiet ? QuietDegreesPerSecond : DegreesPerSecond) * Time.deltaTime);
            leftHinge.localRotation = Quaternion.Euler(0f, -degrees, 0f);
            rightHinge.localRotation = Quaternion.Euler(0f, degrees, 0f);
        }
    }
}

using System;
using ProjectZ.Core;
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

        [SerializeField] private Transform leftHinge;
        [SerializeField] private Transform rightHinge;

        private float degrees;

        /// <summary>Raised when a player wants to open or close it.</summary>
        public event Action Used;

        public bool IsOpen { get; private set; }
        public string Verb => IsOpen ? "Close door" : "Open door";
        public bool IsEmpty => false;
        public float Seconds => 0f;

        public bool Interact(Inventory<ItemConfig> inventory)
        {
            Used?.Invoke();
            return true;
        }

        public void SetOpen(bool isOpen)
        {
            IsOpen = isOpen;
            GetComponent<BoxCollider>().isTrigger = isOpen;
        }

        private void Update()
        {
            float wanted = IsOpen ? OpenDegrees : 0f;
            if (degrees == wanted) return;
            degrees = Mathf.MoveTowards(degrees, wanted, DegreesPerSecond * Time.deltaTime);
            leftHinge.localRotation = Quaternion.Euler(0f, -degrees, 0f);
            rightHinge.localRotation = Quaternion.Euler(0f, degrees, 0f);
        }
    }
}

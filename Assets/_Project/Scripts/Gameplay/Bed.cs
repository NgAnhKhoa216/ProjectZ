using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>A bed of the town or a built one. The head is at the negative end of its longer side.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Bed : MonoBehaviour, IInteractable
    {
        private const float MattressHeight = 0.52f;

        /// <summary>From the middle to the feet of somebody who lies in it.</summary>
        private const float FeetDistance = 0.88f;

        public string Verb => "Sleep";
        public bool IsEmpty => false;
        public float Seconds => 0f;

        public bool Interact(PlayerCharacter player)
        {
            player.TryLieDown(this);
            return true;
        }

        /// <summary>Where the feet are, and the direction from the head to the feet.</summary>
        public void GetPlace(out Vector3 feet, out Quaternion rotation)
        {
            var box = GetComponent<BoxCollider>();
            Vector3 along = box.size.x >= box.size.z ? transform.right : transform.forward;
            feet = transform.TransformPoint(box.center) + along * FeetDistance;
            feet.y = box.bounds.min.y + MattressHeight;
            rotation = Quaternion.LookRotation(along);
        }
    }
}

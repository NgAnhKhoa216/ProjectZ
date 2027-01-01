using ProjectZ.Core;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>One end of a ladder on a wall. The dead do not climb it.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Ladder : MonoBehaviour, IInteractable
    {
        /// <summary>On the ground, at the outer side of the wall.</summary>
        public Vector3 Foot { get; private set; }

        /// <summary>To the wall, and onto the roof.</summary>
        public Vector3 Direction { get; private set; }
        public float Height { get; private set; }

        /// <summary>Whether this is the end on the roof.</summary>
        public bool IsTop { get; private set; }

        public string Verb => IsTop ? "Climb down" : "Climb up";
        public bool IsEmpty => false;
        public float Seconds => 0f;

        /// <summary>For one that the game makes itself. Call right after it is created.</summary>
        public void Setup(Vector3 foot, Vector3 direction, float height, bool isTop)
        {
            (Foot, Direction, Height, IsTop) = (foot, direction, height, isTop);
        }

        // Climbing is a movement, so the player already does it. See PlayerCharacter.
        public bool Interact(PlayerCharacter player) => true;

        /// <summary>Where the body is.</summary>
        /// <param name="share">Time from 0 to 1, from the end where it starts.</param>
        public Vector3 PlaceAt(float share)
        {
            (float fromWall, float up) = LadderPath.At(IsTop ? 1f - share : share, Climb.Away, Climb.Onto);
            return Foot + Direction * fromWall + Vector3.up * (Height * up);
        }
    }
}

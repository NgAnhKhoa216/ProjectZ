using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>A part of the radio to find, or the radio itself.</summary>
    public sealed class StoryItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private StoryManager story;

        [Tooltip("Number of the part, or -1 for the radio.")]
        [SerializeField] private int part;

        [field: SerializeField] public string DisplayName { get; private set; } = "";

        /// <summary>Where it is, for the list of things to do.</summary>
        [field: SerializeField] public string PlaceName { get; private set; } = "";

        public bool IsRadio => part < 0;
        public string Verb => IsRadio ? story.DescribeRadio() : $"Take the {DisplayName}";
        public bool IsEmpty => false;
        public float Seconds => IsRadio ? story.RepairSeconds : 0f;

        public bool Interact(PlayerCharacter player)
        {
            story.Use(part, player);
            return true;
        }
    }
}

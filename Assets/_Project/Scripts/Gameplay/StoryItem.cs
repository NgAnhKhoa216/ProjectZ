using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>The broken radio of Story mode.</summary>
    public sealed class StoryItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private StoryManager story;

        public string Verb => story.DescribeRadio();
        public bool IsEmpty => false;
        public float Seconds => story.RepairSeconds;

        public bool Interact(PlayerCharacter player)
        {
            story.Call(player);
            return true;
        }
    }
}

namespace ProjectZ.Gameplay
{
    /// <summary>Something that the interact key works on, such as a loot box or a door.</summary>
    public interface IInteractable
    {
        /// <summary>What the key does here, such as "Search". Null when it does nothing at the moment.</summary>
        string Verb { get; }

        /// <summary>Whether the key would do nothing now.</summary>
        bool IsEmpty { get; }

        /// <summary>How long it takes. 0 is at once.</summary>
        float Seconds { get; }

        /// <summary>Does it, and gives the player what there is to get. False when something had to stay.</summary>
        bool Interact(PlayerCharacter player);
    }
}

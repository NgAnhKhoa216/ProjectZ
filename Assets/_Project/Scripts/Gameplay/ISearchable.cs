using ProjectZ.Core;

namespace ProjectZ.Gameplay
{
    /// <summary>Something a player can take items from with the interact key.</summary>
    public interface ISearchable
    {
        /// <summary>What the key does here, such as "Search".</summary>
        string Verb { get; }

        bool IsEmpty { get; }

        /// <summary>Moves everything that fits into the inventory. Returns false when something had to stay.</summary>
        bool TakeAll(Inventory<ItemConfig> inventory);
    }
}

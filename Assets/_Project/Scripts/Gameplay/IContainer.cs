using ProjectZ.Core;

namespace ProjectZ.Gameplay
{
    /// <summary>Something with things in it that a player can open. Only the host knows what they are.</summary>
    public interface IContainer
    {
        Inventory<ItemConfig> Items { get; }

        /// <summary>Called after somebody took something out or put something in.</summary>
        void OnItemsMoved();
    }
}

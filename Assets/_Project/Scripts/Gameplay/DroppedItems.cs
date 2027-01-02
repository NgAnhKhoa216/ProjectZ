using System.Collections.Generic;
using ProjectZ.Core.Lan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Everything that players dropped. In co-op only the host creates and removes it, and guests get
    /// the result through Mirror.
    /// </summary>
    public sealed class DroppedItems : MonoBehaviour
    {
        private const float DropDistance = 0.6f;

        [SerializeField] private GameSession session;
        [SerializeField] private DroppedItem prefab;

        public Material ThingMaterial => prefab.ThingMaterial;

        private readonly List<DroppedItem> items = new List<DroppedItem>();
        private ushort lastId;

        public IReadOnlyList<DroppedItem> Items => items;

        /// <summary>Goes up with every change, so that the host knows when to tell the guests.</summary>
        public int Version { get; private set; }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players) player.Drops = this;
        }

        /// <summary>Lays a stack on the ground in front of a player.</summary>
        public void Drop(PlayerCharacter player, ItemConfig item, int count)
        {
            // The oldest makes room, because the list has to fit in one network message.
            if (items.Count >= GameMessages.MaxDrops) Remove(items[0]);
            Create(++lastId, item, count, FindPlace(player));
            Version++;
        }

        /// <summary>Lays a stack at a place, such as a saved one.</summary>
        public void Restore(ItemConfig item, int count, Vector3 place)
        {
            if (items.Count >= GameMessages.MaxDrops) Remove(items[0]);
            Create(++lastId, item, count, place);
            Version++;
        }

        /// <summary>Copies the host's list.</summary>
        public void Mirror(IReadOnlyList<DropState> states)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                bool isKept = false;
                foreach (DropState state in states) isKept |= state.Id == items[i].Id;
                if (!isKept) Remove(items[i]);
            }

            foreach (DropState state in states)
            {
                ItemConfig item = session.Catalog.ItemAt(state.Item);
                if (item == null) continue;
                DroppedItem known = items.Find(other => other.Id == state.Id);
                if (known != null) known.Set(state.Id, item, state.Count);
                else Create(state.Id, item, state.Count, new Vector3(state.X, state.Y, state.Z));
            }
        }

        private static Vector3 FindPlace(PlayerCharacter player)
        {
            Vector3 chest = player.ShotOrigin;
            Vector3 ahead = player.transform.forward * DropDistance;
            // Not into or behind a wall.
            Vector3 above = Physics.Raycast(chest, ahead, DropDistance + 0.3f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? chest : chest + ahead;
            return Physics.Raycast(above, Vector3.down, out RaycastHit ground, 20f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? ground.point : player.transform.position;
        }

        private void Create(ushort id, ItemConfig item, int count, Vector3 place)
        {
            DroppedItem dropped = Instantiate(prefab, place, Quaternion.Euler(0f, id * 47f, 0f) * TownView.LieAt(place, id * 47f), transform);
            dropped.Set(id, item, count);
            dropped.Taken += OnTaken;
            items.Add(dropped);
        }

        private void OnTaken(DroppedItem item)
        {
            if (item.IsEmpty) Remove(item);
            Version++;
        }

        private void Remove(DroppedItem item)
        {
            items.Remove(item);
            Destroy(item.gameObject);
        }
    }
}

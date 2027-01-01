using System;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>A stack of items on the ground.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DroppedItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private MeshFilter shape;
        [SerializeField] private MeshRenderer skin;
        [SerializeField] private Material weaponMaterial;
        [SerializeField] private Material thingMaterial;

        /// <summary>Of everything that is no weapon. Null in a prefab from before things had shapes.</summary>
        public Material ThingMaterial => thingMaterial;

        /// <summary>Raised on the host when somebody took all or a part of it.</summary>
        public event Action<DroppedItem> Taken;

        public ushort Id { get; private set; }
        public ItemConfig Item { get; private set; }
        public int Count { get; private set; }

        public string Verb => $"Pick up {Item.DisplayName}  x{Count}";
        public bool IsEmpty => Count == 0;
        public float Seconds => 0f;

        public void Set(ushort id, ItemConfig item, int count)
        {
            Id = id;
            Item = item;
            Count = count;
            Show();
        }

        private void Show()
        {
            // A little larger than real, or nobody finds a knife in the grass.
            const float size = 1.35f;
            Mesh mesh = Item.Weapon != null ? Item.Weapon.Model : Item.Model;
            // A prefab from before Set Up Prototype ran again has no shape, and still shows its sack.
            if (shape == null || mesh == null || shape.sharedMesh == mesh) return;
            shape.sharedMesh = mesh;
            skin.sharedMaterial = Item.Weapon != null || Item.Throws != ThrowKind.None ? weaponMaterial : thingMaterial;
            // A weapon lies on its side. Its model has the grip in the middle, and stands on nothing.
            Quaternion turn = Quaternion.Euler(0f, 0f, Item.Weapon != null ? 90f : 0f);
            Vector3 middle = turn * mesh.bounds.center;
            float bottom = middle.y - (Item.Weapon != null ? mesh.bounds.extents.x : mesh.bounds.extents.y);
            shape.transform.localScale = Vector3.one * size;
            shape.transform.localRotation = turn;
            shape.transform.localPosition = new Vector3(-middle.x, 0.01f - bottom, -middle.z) * size;
        }

        public bool Interact(PlayerCharacter player)
        {
            int left = player.Inventory.Add(Item, Count);
            if (left == Count) return false;
            Count = left;
            Taken?.Invoke(this);
            return IsEmpty;
        }
    }
}

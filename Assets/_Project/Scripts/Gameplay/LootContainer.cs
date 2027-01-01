using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>A searchable box. In co-op only the host rolls and hands out its contents.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LootContainer : MonoBehaviour, IInteractable, IContainer
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private const float SecondsToOpen = 0.6f;
        private const float SecondsPerCubicMetre = 2f;
        private const float MaxSeconds = 3f;

        [SerializeField] private LootTable table;

        [Tooltip("Shown while there is something in it, and once it is empty. Without them the body changes its color.")]
        [SerializeField] private GameObject closed;
        [SerializeField] private GameObject opened;
        [SerializeField] private Renderer body;
        [SerializeField] private Color filled = new Color(0.75f, 0.6f, 0.2f);
        [SerializeField] private Color emptied = new Color(0.22f, 0.2f, 0.17f);

        private float restockLeft;
        private bool isSearched;
        private Action hidden;

        private bool isRestored;
        private bool hasStarted;
        private bool? mirroredEmpty;

        public string Verb { get; private set; } = "Search";

        /// <summary>Longer for a larger box. What was left after a search is taken at once.</summary>
        public float Seconds
        {
            get
            {
                if (isSearched) return 0f;
                Vector3 size = GetComponent<Collider>().bounds.size;
                return Mathf.Min(MaxSeconds, SecondsToOpen + SecondsPerCubicMetre * size.x * size.y * size.z);
            }
        }

        public Inventory<ItemConfig> Items { get; } = new Inventory<ItemConfig>(Storage.SlotCount, item => item.MaxStack);

        public bool IsEmpty => mirroredEmpty ?? Items.IsEmpty && hidden == null;

        /// <summary>For one that the game makes itself. Call right after it is created.</summary>
        /// <param name="whileFull">Null for furniture, which always looks the same.</param>
        /// <param name="onceEmpty">Null when nothing shows it.</param>
        public void Setup(LootTable contentsTable, GameObject whileFull, GameObject onceEmpty, string verb = "Search")
        {
            Verb = verb;
            table = contentsTable;
            closed = whileFull;
            opened = onceEmpty;
        }

        /// <summary>Hides something for Story mode in it. Only the host knows.</summary>
        /// <param name="onFound">Called once, by whoever searches it.</param>
        public void Hide(Action onFound)
        {
            hidden = onFound;
            Paint();
        }


        private void Start()
        {
            hasStarted = true;
            if (isRestored) Paint();
            else Restock();
        }

        private void Update()
        {
            if (!IsEmpty || table.RestockSeconds <= 0f) return;
            restockLeft -= Time.deltaTime;
            if (restockLeft <= 0f) Restock();
        }

        /// <summary>Opens it. Something hidden is found at once.</summary>
        public bool Interact(PlayerCharacter player)
        {
            isSearched = true;
            hidden?.Invoke();
            hidden = null;
            if (!Items.IsEmpty) player.ToggleBox(this);
            OnItemsMoved();
            return true;
        }

        public void OnItemsMoved()
        {
            if (IsEmpty) restockLeft = table.RestockSeconds;
            Paint();
        }

        /// <summary>From now on it rolls nothing and only shows what the host reports. Call before its Start.</summary>
        public void BecomeReplica()
        {
            enabled = false;
            Mirror(true);
        }

        /// <summary>Copies whether the host's box is empty.</summary>
        public void Mirror(bool isEmpty)
        {
            if (mirroredEmpty == isEmpty) return;
            mirroredEmpty = isEmpty;
            Paint();
        }

        public LootSave Describe(ContentCatalog catalog)
        {
            var save = new LootSave
            {
                place = GameSaver.ToSave(transform.position), restockLeft = restockLeft, isSearched = isSearched
            };
            foreach (ItemStack<ItemConfig> stack in Items.Slots)
            {
                if (!stack.IsEmpty) save.contents.Add(new StackSave { item = catalog.IdOf(stack.Item), count = stack.Count });
            }

            return save;
        }

        /// <summary>Takes the saved contents instead of rolling new ones. Call before its Start.</summary>
        public void Restore(LootSave save, ContentCatalog catalog)
        {
            isRestored = true;
            isSearched = save.isSearched;
            restockLeft = save.restockLeft;
            foreach (StackSave stack in save.contents)
            {
                ItemConfig item = catalog.ItemAt(stack.item);
                if (item != null && stack.count > 0) Items.Add(item, stack.count);
            }
        }

        private void Restock()
        {
            isSearched = false;
            foreach (ItemStack<ItemConfig> found in table.Roll()) Items.Add(found.Item, found.Count);

            // Every roll can miss. Then it counts as emptied and tries again later.
            restockLeft = table.RestockSeconds;
            Paint();
        }

        private void Paint()
        {
            // There are thousands, and only an empty one has something to wait for.
            if (hasStarted) enabled = IsEmpty && !mirroredEmpty.HasValue;
            if (closed != null) closed.SetActive(!IsEmpty);
            if (opened != null) opened.SetActive(IsEmpty);
            if (body == null) return;

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, IsEmpty ? emptied : filled);
            body.SetPropertyBlock(block);
        }
    }
}

using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Something built. A solid one stops players and zombies, a trap has a trigger collider. It is not
    /// IDamageable on purpose: only zombies damage it, never a stray shot.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Structure : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Color healthy = new Color(0.45f, 0.32f, 0.19f);
        [SerializeField] private Color broken = new Color(0.16f, 0.11f, 0.08f);

        [Tooltip("Keeps the colours of its materials, and only gets darker when damaged.")]
        [SerializeField] private bool hasOwnColors;

        public ushort Id { get; private set; }

        /// <summary>Its number in the list of what can be built.</summary>
        public byte Type { get; private set; }

        public StructureConfig Config { get; private set; }

        /// <summary>Steps of 45 degrees.</summary>
        public byte Turn { get; private set; }
        public Health Health { get; private set; }

        /// <summary>It gets less by itself.</summary>
        public bool IsFire { get; private set; }

        /// <summary>Must be called once, right after it is created.</summary>
        public void Initialize(ushort id, byte type, StructureConfig config, byte turn)
        {
            Id = id;
            Type = type;
            Config = config;
            Turn = turn;
            Health = new Health(config.MaxHealth);
            IsFire = TryGetComponent(out Campfire _);
            if (config.IsTrap && config.HoldSeconds > 0f) gameObject.AddComponent<TrapJaws>();
            Paint();
        }

        /// <summary>From now on it has several colours, and damage is only seen in how dark they are.</summary>
        public void KeepLooks()
        {
            hasOwnColors = true;
            Paint();
        }

        /// <summary>Shows the damage. Call after every change of health.</summary>
        public void Paint()
        {
            float share = Health.Current / Health.Max;
            if (!hasOwnColors)
            {
                Tint(Color.Lerp(broken, healthy, share));
                return;
            }

            var block = new MaterialPropertyBlock();
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                Material[] looks = part.sharedMaterials;
                for (int i = 0; i < looks.Length; i++)
                {
                    block.SetColor(BaseColor, looks[i].color * Mathf.Lerp(0.35f, 1f, share));
                    part.SetPropertyBlock(block, i);
                }
            }
        }

        /// <summary>Colours the whole model.</summary>
        public void Tint(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.SetPropertyBlock(block);
        }
    }
}

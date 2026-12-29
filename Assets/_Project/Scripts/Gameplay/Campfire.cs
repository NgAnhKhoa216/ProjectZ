using System.Collections.Generic;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A built fire that warms and dries. Its health is the wood that is left: the structure manager burns
    /// it down, and more wood repairs it.
    /// </summary>
    [RequireComponent(typeof(Structure))]
    public sealed class Campfire : MonoBehaviour, IInteractable
    {
        private const float WarmRange = 4.5f;
        private const float FullShare = 0.9f;

        private static readonly List<Campfire> All = new List<Campfire>();

        [SerializeField] private Transform[] flames = System.Array.Empty<Transform>();
        [SerializeField] private Light glow;

        private Structure structure;
        private float brightness;

        public string Verb => "Add wood";
        public bool IsEmpty => Fuel > FullShare;
        public float Seconds => 0f;

        /// <summary>From 0 to 1. The one that is only shown while building has none yet.</summary>
        private float Fuel => structure.Health == null ? 1f : structure.Health.Current / structure.Health.Max;

        private void Awake()
        {
            structure = GetComponent<Structure>();
            brightness = glow.intensity;
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        private void Update()
        {
            float size = 0.45f + 0.55f * Fuel;
            for (int i = 0; i < flames.Length; i++)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 4f, i * 7.3f);
                flames[i].localScale = new Vector3(0.75f, 1.3f + flicker, 0.75f) * size;
                flames[i].localRotation = Quaternion.Euler(0f, i * 72f + Time.time * 25f, (flicker - 0.5f) * 24f);
            }

            glow.intensity = brightness * size * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 5f, 0f));
        }

        public bool Interact(PlayerCharacter player)
        {
            player.Structures.Stoke(player, structure);
            return true;
        }

        /// <summary>How much the nearest fire warms somebody there, from 0 to 1.</summary>
        public static float WarmthAt(Vector3 position)
        {
            float warmth = 0f;
            foreach (Campfire fire in All)
            {
                // Only shown while somebody looks for a place to build it.
                if (fire.structure.Health == null) continue;
                float distance = Vector3.Distance(fire.transform.position, position);
                // Full warmth up to a third of the range.
                warmth = Mathf.Max(warmth, Mathf.Clamp01((WarmRange - distance) / (WarmRange * 0.67f)));
            }

            return warmth;
        }
    }
}

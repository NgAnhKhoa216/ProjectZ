using System;
using ProjectZ.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Which zombies come, how often, and how that grows by night and by day number.</summary>
    [CreateAssetMenu(menuName = "Project Z/Spawn Config")]
    public sealed class SpawnConfig : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ZombieController prefab;
            [Min(0f)] public float weight;
            [Min(1)] public int firstDay;
            public bool nightOnly;

            public bool AppearsAt(int day, bool isNight) => weight > 0f && firstDay <= day && (isNight || !nightOnly);
        }

        [SerializeField, Min(0.1f)] private float nightPressure = 1.6f;
        [SerializeField, Min(0f)] private float pressurePerDay = 0.25f;
        [SerializeField, Min(1)] private int maxAliveLimit = 40;
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        /// <summary>By day on day 1. Night and later days divide it.</summary>
        [field: SerializeField, Min(0.1f)] public float SecondsBetweenSpawns { get; private set; } = 3f;

        /// <summary>By day on day 1. Night and later days multiply it.</summary>
        [field: SerializeField, Min(1)] public int MaxAlive { get; private set; } = 12;

        [field: SerializeField, Min(0f)] public float MinPlayerDistance { get; private set; } = 10f;
        [field: SerializeField, Min(0f)] public float MaxPlayerDistance { get; private set; } = 45f;

        /// <summary>A zombie with nothing to do is removed beyond this, making room for one closer by.</summary>
        [field: SerializeField, Min(0f)] public float DespawnDistance { get; private set; } = 75f;

        public float SecondsBetweenSpawnsAt(DayClock clock) => SecondsBetweenSpawns / PressureAt(clock);

        public int MaxAliveAt(DayClock clock) =>
            Mathf.Min(maxAliveLimit, Mathf.RoundToInt(MaxAlive * PressureAt(clock)));

        /// <summary>Weighted random pick among the types that appear then, or null when there is none.</summary>
        public ZombieController PickPrefab(int day, bool isNight)
        {
            float total = 0f;
            foreach (Entry entry in entries)
            {
                if (entry.AppearsAt(day, isNight)) total += entry.weight;
            }

            float roll = Random.value * total;
            ZombieController picked = null;
            foreach (Entry entry in entries)
            {
                if (!entry.AppearsAt(day, isNight)) continue;
                picked = entry.prefab;
                roll -= entry.weight;
                if (roll <= 0f) break;
            }

            return picked;
        }

        /// <summary>The number of a type, the same on every computer.</summary>
        public byte TypeOf(ZombieController prefab) => (byte)Array.FindIndex(entries, entry => entry.prefab == prefab);

        /// <summary>Null when there is no such type.</summary>
        public ZombieController PrefabOf(byte type) => type < entries.Length ? entries[type].prefab : null;

        private float PressureAt(DayClock clock) =>
            (1f + pressurePerDay * (clock.Day - 1)) * (clock.IsNight ? nightPressure : 1f);
    }
}

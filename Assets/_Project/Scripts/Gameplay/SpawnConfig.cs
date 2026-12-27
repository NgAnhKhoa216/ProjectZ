using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Which zombies come, how often, and how that grows by night and with the level of the players.</summary>
    [CreateAssetMenu(menuName = "Project Z/Spawn Config")]
    public sealed class SpawnConfig : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ZombieController prefab;
            [Min(0f)] public float weight;
            [Min(1)] public int firstLevel;
            public bool nightOnly;

            public bool AppearsAt(int level, bool isNight) =>
                weight > 0f && firstLevel <= level && (isNight || !nightOnly);
        }

        private const int FirstAnimalType = 128;

        [SerializeField, Min(0.1f)] private float nightPressure = 1.6f;
        [SerializeField, Min(0f)] private float pressurePerLevel = 0.15f;
        [SerializeField, Min(1)] private int maxAliveLimit = 40;
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        [Tooltip("Animals. They live at an AnimalHome and are only listed here to have a number.")]
        [SerializeField] private ZombieController[] animals = Array.Empty<ZombieController>();

        /// <summary>By day at level 1. Night and higher levels divide it.</summary>
        [field: SerializeField, Min(0.1f)] public float SecondsBetweenSpawns { get; private set; } = 3f;

        /// <summary>By day at level 1. Night and higher levels multiply it.</summary>
        [field: SerializeField, Min(1)] public int MaxAlive { get; private set; } = 12;

        [field: SerializeField, Min(0f)] public float MinPlayerDistance { get; private set; } = 10f;
        [field: SerializeField, Min(0f)] public float MaxPlayerDistance { get; private set; } = 45f;

        /// <summary>A zombie with nothing to do is removed beyond this, making room for one closer by.</summary>
        [field: SerializeField, Min(0f)] public float DespawnDistance { get; private set; } = 75f;

        /// <summary>Quiet time at the start, to find the first supplies.</summary>
        [field: SerializeField, Min(0f)] public float FirstSpawnDelay { get; private set; } = 45f;

        [field: Header("Hordes")]
        [field: SerializeField, Min(1)] public int FirstHordeLevel { get; private set; } = 2;
        [field: SerializeField, Min(1f)] public float MinSecondsBetweenHordes { get; private set; } = 200f;
        [field: SerializeField, Min(1f)] public float MaxSecondsBetweenHordes { get; private set; } = 330f;
        [SerializeField, Min(1)] private int hordeSize = 8;
        [SerializeField, Min(0)] private int hordeSizePerLevel = 2;
        [SerializeField, Min(1)] private int maxHordeSize = 28;

        /// <summary>Tells the setup menu whether these numbers and those of the zombies are from an older balance.</summary>
        [SerializeField, HideInInspector] private int balanceVersion;

        public float SecondsBetweenSpawnsAt(int level, bool isNight) =>
            SecondsBetweenSpawns / PressureAt(level, isNight);

        public int MaxAliveAt(int level, bool isNight) =>
            Mathf.Min(maxAliveLimit, Mathf.RoundToInt(MaxAlive * PressureAt(level, isNight)));

        public int HordeSizeAt(int level) => Mathf.Min(maxHordeSize, hordeSize + hordeSizePerLevel * (level - 1));

        /// <summary>Weighted random pick among the types that appear then, or null when there is none.</summary>
        public ZombieController PickPrefab(int level, bool isNight)
        {
            float total = 0f;
            foreach (Entry entry in entries)
            {
                if (entry.AppearsAt(level, isNight)) total += entry.weight;
            }

            float roll = Random.value * total;
            ZombieController picked = null;
            foreach (Entry entry in entries)
            {
                if (!entry.AppearsAt(level, isNight)) continue;
                picked = entry.prefab;
                roll -= entry.weight;
                if (roll <= 0f) break;
            }

            return picked;
        }

        /// <summary>The most common type, which a horde is made of. Null when there is none.</summary>
        public ZombieController CommonPrefab => entries.Length > 0 ? entries[0].prefab : null;

        /// <summary>The number of a type, the same on every computer.</summary>
        public byte TypeOf(ZombieController prefab)
        {
            int index = Array.FindIndex(entries, entry => entry.prefab == prefab);
            return (byte)(index >= 0 ? index : FirstAnimalType + Array.IndexOf(animals, prefab));
        }

        /// <summary>Null when there is no such type.</summary>
        public ZombieController PrefabOf(byte type)
        {
            if (type < entries.Length) return entries[type].prefab;
            int animal = type - FirstAnimalType;
            return animal >= 0 && animal < animals.Length ? animals[animal] : null;
        }

        private float PressureAt(int level, bool isNight) =>
            (1f + pressurePerLevel * (level - 1)) * (isNight ? nightPressure : 1f);
    }
}

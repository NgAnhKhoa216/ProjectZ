using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Creates zombies at fixed points near the players and passes noises on to the living ones.</summary>
    public sealed class ZombieSpawner : MonoBehaviour
    {
        /// <summary>Keeps a snapshot, which also holds corpses, within one network packet.</summary>
        private const int MaxTotal = 60;

        [SerializeField] private SpawnConfig config;
        [SerializeField] private GameSession session;
        [SerializeField] private Transform[] spawnPoints;

        [Tooltip("One zombie waits at each of these when the game starts.")]
        [SerializeField] private Transform[] startPoints = new Transform[0];

        private readonly List<ZombieController> alive = new List<ZombieController>();

        // Those that waited in the buildings from the start. They stay, however far the players go.
        private readonly HashSet<ZombieController> residents = new HashSet<ZombieController>();
        private readonly List<ZombieController> spawned = new List<ZombieController>();
        private float timer;
        private ushort lastId;

        /// <summary>Raised for every new zombie, on the host and on guests.</summary>
        public event Action<ZombieController> ZombieCreated;

        /// <summary>Living zombies and corpses. Destroyed ones are dropped when this is read.</summary>
        public IReadOnlyList<ZombieController> Spawned
        {
            get
            {
                spawned.RemoveAll(zombie => zombie == null);
                return spawned;
            }
        }

        private void Start()
        {
            if (config.PickPrefab(int.MaxValue, true) == null)
            {
                Debug.LogError("No zombies to spawn. Run the menu Project Z > Set Up Prototype.", config);
                enabled = false;
                return;
            }

            foreach (PlayerCharacter player in session.Players) player.NoiseMade += OnNoise;
            foreach (Transform point in startPoints)
            {
                ZombieController resident = Spawn(point);
                if (resident != null) residents.Add(resident);
            }
        }

        private void Update()
        {
            if (session.IsOver) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            RemoveFarIdleZombies();
            if (alive.Count >= MaxTotal || CountNearPlayers() >= config.MaxAliveAt(session.Clock)) return;

            timer = config.SecondsBetweenSpawnsAt(session.Clock);
            Transform point = PickSpawnPoint();
            if (point != null) Spawn(point);
        }

        // Zombies waiting at the other end of the town must not keep new ones from coming here.
        private int CountNearPlayers()
        {
            int count = 0;
            foreach (ZombieController zombie in alive)
            {
                session.FindNearestLivingPlayer(zombie.transform.position, out float distance);
                if (distance <= config.MaxPlayerDistance) count++;
            }

            return count;
        }

        private void RemoveFarIdleZombies()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i].Brain.State != ZombieState.Idle || residents.Contains(alive[i])) continue;
                session.FindNearestLivingPlayer(alive[i].transform.position, out float distance);
                if (distance <= config.DespawnDistance) continue;
                Destroy(alive[i].gameObject);
                alive.RemoveAt(i);
            }
        }

        private ZombieController Spawn(Transform point)
        {
            // Null when no type appears at this time.
            ZombieController prefab = config.PickPrefab(session.Clock.Day, session.Clock.IsNight);
            if (prefab == null) return null;

            ZombieController zombie = Instantiate(prefab, point.position, point.rotation, transform);
            zombie.Initialize(session, ++lastId, config.TypeOf(prefab));
            zombie.Screamed += OnNoise;
            zombie.Health.Died += () => alive.Remove(zombie);
            alive.Add(zombie);
            spawned.Add(zombie);
            ZombieCreated?.Invoke(zombie);

            // By day zombies wander in. At night they head for the players.
            PlayerCharacter target = session.FindNearestLivingPlayer(point.position, out _);
            if (session.Clock.IsNight && target != null) zombie.Hear(target.transform.position);
            return zombie;
        }

        /// <summary>From now on it creates nothing by itself. Call before its Start.</summary>
        public void BecomeReplica() => enabled = false;

        /// <summary>Creates a zombie that only shows one of the host's. Null when the type is unknown.</summary>
        public ZombieController SpawnReplica(ushort id, byte type, Vector3 position, Quaternion rotation)
        {
            ZombieController prefab = config.PrefabOf(type);
            if (prefab == null) return null;

            ZombieController zombie = Instantiate(prefab, position, rotation, transform);
            zombie.Initialize(session, id, type);
            zombie.BecomeReplica();
            spawned.Add(zombie);
            ZombieCreated?.Invoke(zombie);
            return zombie;
        }

        private void OnNoise(Vector3 position, float range)
        {
            foreach (ZombieController zombie in alive)
            {
                if ((zombie.transform.position - position).sqrMagnitude <= range * range) zombie.Hear(position);
            }
        }

        /// <summary>A random point in range, or else the closest one that is not too near, or else null.</summary>
        private Transform PickSpawnPoint()
        {
            Transform closest = null;
            float closestDistance = float.PositiveInfinity;
            int start = Random.Range(0, spawnPoints.Length);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform point = spawnPoints[(start + i) % spawnPoints.Length];
                session.FindNearestLivingPlayer(point.position, out float distance);
                if (distance < config.MinPlayerDistance) continue;
                if (distance <= config.MaxPlayerDistance) return point;
                if (distance >= closestDistance) continue;
                closest = point;
                closestDistance = distance;
            }

            // Without this, a corner of the map with no point in range would be safe forever.
            return closest;
        }
    }
}

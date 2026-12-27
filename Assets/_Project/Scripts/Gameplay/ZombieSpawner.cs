using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Creates zombies at fixed points near the players and passes noises on to the living ones.</summary>
    public sealed class ZombieSpawner : MonoBehaviour
    {
        [SerializeField] private SpawnConfig config;
        [SerializeField] private GameSession session;
        [SerializeField] private Transform[] spawnPoints;

        [Tooltip("One zombie waits at each of these when the game starts.")]
        [SerializeField] private Transform[] startPoints = new Transform[0];

        private readonly List<ZombieController> alive = new List<ZombieController>();
        private float timer;

        private void Start()
        {
            if (config.PickPrefab(int.MaxValue) == null)
            {
                Debug.LogError("No zombies to spawn. Run the menu Project Z > Set Up Prototype.", config);
                enabled = false;
                return;
            }

            foreach (PlayerCharacter player in session.Players) player.NoiseMade += OnNoise;
            foreach (Transform point in startPoints) Spawn(point);
        }

        private void Update()
        {
            if (session.IsOver) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            RemoveFarIdleZombies();
            if (alive.Count >= config.MaxAliveAt(session.Clock)) return;

            timer = config.SecondsBetweenSpawnsAt(session.Clock);
            Transform point = PickSpawnPoint();
            if (point != null) Spawn(point);
        }

        private void RemoveFarIdleZombies()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i].Brain.State != ZombieState.Idle) continue;
                session.FindNearestLivingPlayer(alive[i].transform.position, out float distance);
                if (distance <= config.DespawnDistance) continue;
                Destroy(alive[i].gameObject);
                alive.RemoveAt(i);
            }
        }

        private void Spawn(Transform point)
        {
            // Null when every type first appears on a later day.
            ZombieController prefab = config.PickPrefab(session.Clock.Day);
            if (prefab == null) return;

            ZombieController zombie = Instantiate(prefab, point.position, point.rotation, transform);
            zombie.Initialize(session);
            zombie.Screamed += OnNoise;
            zombie.Health.Died += () => alive.Remove(zombie);
            alive.Add(zombie);

            // By day zombies wander in. At night they head for the players.
            PlayerCharacter target = session.FindNearestLivingPlayer(point.position, out _);
            if (session.Clock.IsNight && target != null) zombie.Hear(target.transform.position);
        }

        private void OnNoise(Vector3 position, float range)
        {
            foreach (ZombieController zombie in alive)
            {
                if ((zombie.transform.position - position).sqrMagnitude <= range * range) zombie.Hear(position);
            }
        }

        /// <summary>A random point in range, or else the closest one that is not too near. Null if all are too near.</summary>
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

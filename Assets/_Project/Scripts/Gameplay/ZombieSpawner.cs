using System.Collections.Generic;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Creates zombies at fixed points and passes noises on to the living ones.</summary>
    public sealed class ZombieSpawner : MonoBehaviour
    {
        [SerializeField] private SpawnConfig config;
        [SerializeField] private GameSession session;
        [SerializeField] private Transform[] spawnPoints;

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
        }

        private void Update()
        {
            if (session.IsOver) return;

            timer -= Time.deltaTime;
            if (timer > 0f || alive.Count >= config.MaxAliveAt(session.Clock)) return;

            timer = config.SecondsBetweenSpawnsAt(session.Clock);
            ZombieController prefab = config.PickPrefab(session.Clock.Day);
            Transform point = PickSpawnPoint();
            if (prefab != null && point != null) Spawn(prefab, point);
        }

        private void Spawn(ZombieController prefab, Transform point)
        {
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

        private Transform PickSpawnPoint()
        {
            int start = Random.Range(0, spawnPoints.Length);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform point = spawnPoints[(start + i) % spawnPoints.Length];
                session.FindNearestLivingPlayer(point.position, out float distance);
                if (distance >= config.MinPlayerDistance) return point;
            }

            return null;
        }
    }
}

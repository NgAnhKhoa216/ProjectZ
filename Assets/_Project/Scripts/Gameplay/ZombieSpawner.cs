using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Keeps zombies coming from fixed points, never right next to a player.</summary>
    public sealed class ZombieSpawner : MonoBehaviour
    {
        [SerializeField] private SpawnConfig config;
        [SerializeField] private ZombieController zombiePrefab;
        [SerializeField] private GameSession session;
        [SerializeField] private Transform[] spawnPoints;

        private float timer;
        private int alive;

        private void Update()
        {
            if (session.IsOver) return;

            timer -= Time.deltaTime;
            if (timer > 0f || alive >= config.MaxAlive) return;

            timer = config.SecondsBetweenSpawns;
            Transform point = PickSpawnPoint();
            if (point == null) return;

            ZombieController zombie = Instantiate(zombiePrefab, point.position, point.rotation, transform);
            zombie.Initialize(session);
            zombie.Hunt();
            zombie.Health.Died += () => alive--;
            alive++;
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

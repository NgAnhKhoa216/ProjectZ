using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Creates zombies at fixed points near the players and passes noises on to the living ones.</summary>
    public sealed class ZombieSpawner : MonoBehaviour
    {
        /// <summary>What a laptop can still show and calculate.</summary>
        private const int MaxTotal = 120;

        /// <summary>One in this many members of a horde is of another type, if the level allows one.</summary>
        private const int HordeMix = 5;

        private const float HordeRadius = 7f;

        /// <summary>How long a horde hunts, and how often it learns where the players are now.</summary>
        private const float HuntSeconds = 100f;
        private const float SecondsBetweenScents = 8f;

        /// <summary>Metres at which the zombies of a building appear. Further than anybody sees.</summary>
        private const float ResidentDistance = 55f;

        /// <summary>Metres at which zombies hear breaking glass.</summary>
        private const float GlassNoise = 16f;

        [SerializeField] private SpawnConfig config;
        [SerializeField] private GameSession session;
        [SerializeField] private Transform[] spawnPoints;

        [Tooltip("One zombie waits at each of these when the game starts.")]
        [SerializeField] private Transform[] startPoints = new Transform[0];

        private readonly List<ZombieController> alive = new List<ZombieController>();

        private readonly List<ZombieController> animals = new List<ZombieController>();

        // Those that wait in the buildings, with their places. They exist only while a player is not too far away,
        // because the town is large.
        private readonly Dictionary<ZombieController, Transform> residents = new Dictionary<ZombieController, Transform>();
        private readonly List<Transform> waiting = new List<Transform>();
        private float untilResidents;
        private readonly List<ZombieController> spawned = new List<ZombieController>();
        private float timer;
        private float untilHorde;
        private readonly List<ZombieController> horde = new List<ZombieController>();
        private float huntLeft;
        private float untilScent;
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

        private void Awake() => session.Spawner = this;

        private void Start()
        {
            if (config.PickPrefab(int.MaxValue, true) == null)
            {
                Debug.LogError("No zombies to spawn. Run the menu Project Z > Set Up Prototype.", config);
                enabled = false;
                return;
            }

            timer = config.FirstSpawnDelay;
            untilHorde = Random.Range(config.MinSecondsBetweenHordes, config.MaxSecondsBetweenHordes);
            foreach (PlayerCharacter player in session.Players) player.NoiseMade += OnNoise;
            foreach (WindowPane window in WindowPane.All) window.Smashed += place => OnNoise(place, GlassNoise);
            foreach (Transform point in startPoints)
            {
                session.FindNearestLivingPlayer(point.position, out float distance);
                if (!KeepsAwayAtStart || distance >= config.MinPlayerDistance) waiting.Add(point);
            }

            WakeResidents();
        }

        private void WakeResidents()
        {
            for (int i = waiting.Count - 1; i >= 0 && alive.Count < MaxTotal; i--)
            {
                session.FindNearestLivingPlayer(waiting[i].position, out float distance);
                if (distance > ResidentDistance) continue;
                ZombieController resident = Spawn(waiting[i], true);
                if (resident == null) continue;
                residents.Add(resident, waiting[i]);
                waiting.RemoveAt(i);
            }
        }

        /// <summary>For a saved game, which can go on right where zombies or animals wait. Set before its Start.</summary>
        public bool KeepsAwayAtStart { get; set; }

        private void Update()
        {
            if (session.IsOver) return;

            int level = session.TeamLevel;
            bool isNight = session.Clock.IsNight;
            TickHorde(level);
            TickHunt();
            untilResidents -= Time.deltaTime;
            if (untilResidents <= 0f)
            {
                untilResidents = 1f;
                WakeResidents();
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            RemoveFarIdleZombies();
            if (alive.Count >= MaxTotal || CountNearPlayers() >= config.MaxAliveAt(level, isNight) * session.Rules.SpawnRate) return;

            timer = config.SecondsBetweenSpawnsAt(level, isNight) / session.Rules.SpawnRate;
            Transform point = PickSpawnPoint();
            if (point != null) Spawn(point, false);
        }

        /// <summary>From time to time a crowd sets out for the place where a player is right now.</summary>
        private void TickHorde(int level)
        {
            if (level < config.FirstHordeLevel) return;
            untilHorde -= Time.deltaTime;
            if (untilHorde > 0f) return;

            untilHorde = Random.Range(config.MinSecondsBetweenHordes, config.MaxSecondsBetweenHordes);
            SendHorde(level);
        }

        /// <summary>A horde does not give up just because nobody is in sight any more.</summary>
        private void TickHunt()
        {
            if (huntLeft <= 0f) return;
            huntLeft -= Time.deltaTime;
            untilScent -= Time.deltaTime;
            if (untilScent > 0f) return;
            untilScent = SecondsBetweenScents;
            horde.RemoveAll(zombie => zombie == null || zombie.Health.IsDead);
            foreach (ZombieController zombie in horde)
            {
                PlayerCharacter target = session.FindNearestLivingPlayer(zombie.transform.position, out _);
                if (target != null) zombie.Hear(target.transform.position);
            }
        }

        /// <summary>A crowd of the size for this level sets out right now.</summary>
        public void SendHorde(int level)
        {
            Transform origin = PickSpawnPoint();
            int size = Mathf.Min(Mathf.RoundToInt(config.HordeSizeAt(level) * session.Rules.HordeSize), MaxTotal - alive.Count);
            if (origin == null || size <= 0 || config.CommonPrefab == null) return;

            PlayerCharacter target = session.FindNearestLivingPlayer(origin.position, out _);
            huntLeft = HuntSeconds;
            untilScent = SecondsBetweenScents;
            for (int i = 0; i < size; i++)
            {
                Vector2 offset = Random.insideUnitCircle * HordeRadius;
                Vector3 wanted = origin.position + new Vector3(offset.x, 0f, offset.y);
                Vector3 place = NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2f, NavMesh.AllAreas)
                    ? hit.position
                    : origin.position;
                ZombieController prefab = i % HordeMix == HordeMix - 1
                    ? config.PickPrefab(level, session.Clock.IsNight)
                    : null;
                // Also when no other type appears at this level and time.
                if (prefab == null) prefab = config.CommonPrefab;
                ZombieController member = Create(prefab, place, origin.rotation, alive);
                member.Hear(target.transform.position);
                horde.Add(member);
            }

            Vector3 from = origin.position - target.transform.position;
            int direction = Mathf.RoundToInt(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg / 45f);
            session.AnnounceHorde((byte)((direction + 8) % 8));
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
                if (alive[i].Brain.State != ZombieState.Idle) continue;
                session.FindNearestLivingPlayer(alive[i].transform.position, out float distance);
                if (distance <= config.DespawnDistance) continue;
                // It waits there again when somebody comes back.
                if (residents.TryGetValue(alive[i], out Transform home)) waiting.Add(home);
                residents.Remove(alive[i]);
                Destroy(alive[i].gameObject);
                alive.RemoveAt(i);
            }
        }

        private ZombieController Spawn(Transform point, bool isResident)
        {
            // Null when no type appears at this time.
            ZombieController prefab = config.PickPrefab(session.TeamLevel, session.Clock.IsNight);
            if (prefab == null) return null;

            ZombieController zombie = Create(prefab, point.position, point.rotation, alive);

            if (isResident) return zombie;
            // By day zombies wander in. At night they head for the players.
            PlayerCharacter target = session.FindNearestLivingPlayer(point.position, out _);
            if (session.Clock.IsNight && target != null) zombie.Hear(target.transform.position);
            return zombie;
        }

        /// <summary>From now on it creates nothing by itself. Call before its Start.</summary>
        public void BecomeReplica()
        {
            IsReplica = true;
            enabled = false;
        }

        public bool IsReplica { get; private set; }

        /// <summary>Fills up to this many zombies around a place, all on their way to it. For the speed test.</summary>
        public void SpawnCrowd(int size, Vector3 target)
        {
            const float nearest = 8f, furthest = 16f;
            for (int i = alive.Count; i < Mathf.Min(size, MaxTotal); i++)
            {
                Vector3 wanted = target + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward
                    * Random.Range(nearest, furthest);
                if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 4f, NavMesh.AllAreas)) continue;
                Create(config.CommonPrefab, hit.position, Quaternion.identity, alive).Hear(target);
            }
        }

        /// <summary>A common one that comes from a place on purpose.</summary>
        /// <param name="from">It begins there, or as far away in another direction from which it gets to the target.</param>
        /// <param name="target">Where it heard something.</param>
        public void SendOne(Vector3 from, Vector3 target)
        {
            const float reach = 3f, turn = 30f;
            if (!NavMesh.SamplePosition(target, out NavMeshHit goal, reach, NavMesh.AllAreas)) return;
            var path = new NavMeshPath();
            // To both sides in turns: 0, 30, -30, 60 and so on.
            for (int i = 0; i < 12; i++)
            {
                Vector3 place = target + Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? -turn : turn), 0f) * (from - target);
                place.y = TownView.GroundAt(place.x, place.z);
                if (!NavMesh.SamplePosition(place, out NavMeshHit hit, reach, NavMesh.AllAreas)) continue;
                // Not on a roof or a deck, from which there is no way down.
                if (!NavMesh.CalculatePath(hit.position, goal.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                Create(config.CommonPrefab, hit.position, Quaternion.identity, alive).Hear(target);
                return;
            }
        }

        /// <summary>Creates an animal. It does not count towards the limits for zombies.</summary>
        public ZombieController CreateAnimal(ZombieController prefab, Vector3 position) =>
            Create(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), animals);

        /// <summary>Takes an animal away without killing it.</summary>
        public void RemoveAnimal(ZombieController animal)
        {
            animals.Remove(animal);
            Destroy(animal.gameObject);
        }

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

        private ZombieController Create(ZombieController prefab, Vector3 position, Quaternion rotation,
            List<ZombieController> list)
        {
            ZombieController zombie = Instantiate(prefab, position, rotation, transform);
            zombie.Initialize(session, ++lastId, config.TypeOf(prefab));
            zombie.Screamed += OnNoise;
            zombie.Health.Died += () => list.Remove(zombie);
            list.Add(zombie);
            spawned.Add(zombie);
            ZombieCreated?.Invoke(zombie);
            return zombie;
        }

        private void OnNoise(Vector3 position, float range)
        {
            range *= session.Weather.HearingFactor;
            TellAll(alive);
            TellAll(animals);

            void TellAll(List<ZombieController> list)
            {
                foreach (ZombieController zombie in list)
                {
                    if ((zombie.transform.position - position).sqrMagnitude <= range * range) zombie.Hear(position);
                }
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

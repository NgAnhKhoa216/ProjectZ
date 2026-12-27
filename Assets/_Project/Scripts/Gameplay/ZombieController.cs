using System;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Gives a <see cref="ZombieBrain"/> senses and legs. In co-op only the host runs this.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Collider))]
    public sealed class ZombieController : MonoBehaviour, IDamageable
    {
        private const float RepathDistance = 0.25f;
        private const float ArriveDistance = 0.6f;

        [SerializeField] private ZombieConfig config;
        [SerializeField] private Transform eyes;
        [SerializeField] private bool logTransitions;

        private NavMeshAgent agent;
        private GameSession session;
        private Vector3 lastKnownTarget;
        private Vector3 searchCenter;
        private float wanderPause;

        /// <summary>Raised when it screams, with the place and how far it carries.</summary>
        public event Action<Vector3, float> Screamed;

        public ZombieBrain Brain { get; private set; }
        public Health Health { get; private set; }
        public bool IsUnaware => Brain.State == ZombieState.Idle || Brain.State == ZombieState.Search;

        private bool HasArrived => !agent.pathPending && agent.remainingDistance <= ArriveDistance;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            Brain = new ZombieBrain(config.ToTuning());
            Brain.StateChanged += OnStateChanged;
            Health = new Health(config.MaxHealth);
            Health.Died += OnDied;
        }

        public bool IsScreamer => config.ScreamRange > 0f;

        /// <summary>Unique in this game, to match a zombie on the host with the one a guest sees.</summary>
        public ushort Id { get; private set; }

        /// <summary>Its number in the spawn config.</summary>
        public byte Type { get; private set; }

        private bool isReplica;

        /// <summary>Must be called once, right after the zombie is created.</summary>
        public void Initialize(GameSession owner, ushort id, byte type)
        {
            session = owner;
            Id = id;
            Type = type;
        }

        /// <summary>From now on it does not think or walk. It only shows what the host reports.</summary>
        public void BecomeReplica()
        {
            isReplica = true;
            enabled = false;
            agent.enabled = false;
        }

        /// <summary>Copies the host's state. Health is a part of the maximum, from 0 to 1.</summary>
        public void Mirror(ZombieState state, float health)
        {
            Health.Mirror(health * config.MaxHealth, config.MaxHealth);
            Brain.Mirror(state);
        }

        private void Update()
        {
            if (Health.IsDead) return;

            PlayerCharacter target = session.FindNearestLivingPlayer(transform.position, out float distance);
            bool visible = target != null && CanSee(target);
            if (visible) lastKnownTarget = target.transform.position;

            if (Brain.Tick(Time.deltaTime, distance, visible, HasArrived)) target.TakeDamage(config.AttackDamage);
            Move();
        }

        public void TakeDamage(float amount)
        {
            if (!Health.TakeDamage(amount) || Health.IsDead) return;

            // Being hit gives the attacker's position away.
            PlayerCharacter target = session.FindNearestLivingPlayer(transform.position, out _);
            if (target == null) return;
            lastKnownTarget = target.transform.position;
            Brain.Alert();
        }

        /// <summary>Tells the zombie about a noise. It goes to look unless it already has a target.</summary>
        public void Hear(Vector3 position)
        {
            if (!Brain.Hear()) return;
            searchCenter = position;
            GoTo(position);
        }

        private void Move()
        {
            agent.isStopped = Brain.State == ZombieState.Windup || Brain.State == ZombieState.Recover;
            agent.speed = config.MoveSpeed * (Brain.State == ZombieState.Idle ? config.WanderSpeedFactor : 1f);

            switch (Brain.State)
            {
                case ZombieState.Chase:
                    GoTo(lastKnownTarget);
                    break;

                case ZombieState.Search:
                    if (HasArrived) GoToRandomPointNear(searchCenter);
                    break;

                case ZombieState.Idle:
                    if (!HasArrived) break;
                    wanderPause -= Time.deltaTime;
                    if (wanderPause > 0f) break;
                    wanderPause = Random.Range(0f, config.MaxWanderPause);
                    GoToRandomPointNear(transform.position);
                    break;
            }
        }

        private void GoTo(Vector3 position)
        {
            if ((agent.destination - position).sqrMagnitude > RepathDistance * RepathDistance)
            {
                agent.SetDestination(position);
            }
        }

        private void GoToRandomPointNear(Vector3 center)
        {
            Vector2 offset = Random.insideUnitCircle * config.WanderRadius;
            var wanted = new Vector3(center.x + offset.x, center.y, center.z + offset.y);
            if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2f, NavMesh.AllAreas)) GoTo(hit.position);
        }

        private bool CanSee(PlayerCharacter target)
        {
            // Once it has noticed someone, neither its back nor crouching hides them. Only walls do.
            if (IsUnaware)
            {
                Vector3 offset = target.transform.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude > config.DetectRange * target.DetectFactor) return false;
                if (Vector3.Angle(transform.forward, offset) > config.ViewDegrees * 0.5f) return false;
            }

            // The default mask skips Ignore Raycast, where characters are, so only the world blocks sight.
            return !Physics.Linecast(
                eyes.position, target.ShotOrigin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void OnStateChanged(ZombieState from, ZombieState to)
        {
            if (isReplica) return;
            if (logTransitions) Debug.Log($"{name}: {from} -> {to}", this);

            if (from == ZombieState.Chase && to == ZombieState.Search)
            {
                searchCenter = lastKnownTarget;
                GoTo(searchCenter);
            }

            bool foundTarget = to == ZombieState.Chase && (from == ZombieState.Idle || from == ZombieState.Search);
            if (foundTarget && config.ScreamRange > 0f) Screamed?.Invoke(lastKnownTarget, config.ScreamRange);
        }

        private void OnDied()
        {
            Brain.Kill();
            agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            if (isReplica) return;
            session.AddKill(config.Experience);
            // shortcut: Destroy instead of a pool, add pooling when profiling shows spawn spikes.
            Destroy(gameObject, config.CorpseSeconds);
        }

        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, config.DetectRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, config.AttackReach);
            if (Brain == null || Brain.State != ZombieState.Search) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, searchCenter);
        }
    }
}

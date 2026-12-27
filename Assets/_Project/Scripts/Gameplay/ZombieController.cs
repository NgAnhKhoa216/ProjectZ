using ProjectZ.Core;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectZ.Gameplay
{
    /// <summary>Gives a <see cref="ZombieBrain"/> senses and legs. In co-op only the host runs this.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Collider))]
    public sealed class ZombieController : MonoBehaviour, IDamageable
    {
        private const float RepathDistance = 0.25f;

        [SerializeField] private ZombieConfig config;
        [SerializeField] private Transform eyes;
        [SerializeField] private bool logTransitions;

        private NavMeshAgent agent;
        private GameSession session;
        private Vector3 lastKnownTarget;

        public ZombieBrain Brain { get; private set; }
        public Health Health { get; private set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = config.MoveSpeed;
            Brain = new ZombieBrain(config.ToTuning());
            Brain.StateChanged += OnStateChanged;
            Health = new Health(config.MaxHealth);
            Health.Died += OnDied;
        }

        /// <summary>Must be called once, right after the zombie is created.</summary>
        public void Initialize(GameSession owner) => session = owner;

        private void Update()
        {
            if (Health.IsDead) return;

            PlayerCharacter target = session.FindNearestLivingPlayer(transform.position, out float distance);
            bool visible = target != null && CanSee(target);
            if (visible) lastKnownTarget = target.transform.position;

            if (Brain.Tick(Time.deltaTime, distance, visible)) target.TakeDamage(config.AttackDamage);

            bool chasing = Brain.State == ZombieState.Chase;
            agent.isStopped = !chasing;
            if (chasing && (agent.destination - lastKnownTarget).sqrMagnitude > RepathDistance * RepathDistance)
            {
                agent.SetDestination(lastKnownTarget);
            }
        }

        public void TakeDamage(float amount)
        {
            if (!Health.TakeDamage(amount) || Health.IsDead) return;

            Hunt();
        }

        /// <summary>Sends the zombie after the nearest player, seen or not: on spawn and when shot.</summary>
        public void Hunt()
        {
            PlayerCharacter target = session.FindNearestLivingPlayer(transform.position, out _);
            if (target == null) return;

            lastKnownTarget = target.transform.position;
            Brain.Alert();
        }

        // The default mask skips Ignore Raycast, where characters are, so only the world blocks sight.
        private bool CanSee(PlayerCharacter target) => !Physics.Linecast(
            eyes.position, target.ShotOrigin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private void OnStateChanged(ZombieState from, ZombieState to)
        {
            if (logTransitions) Debug.Log($"{name}: {from} -> {to}", this);
        }

        private void OnDied()
        {
            Brain.Kill();
            agent.enabled = false;
            GetComponent<Collider>().enabled = false;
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
        }
    }
}

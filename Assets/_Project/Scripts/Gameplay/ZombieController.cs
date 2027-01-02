using System;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Gives a <see cref="ZombieBrain"/> senses and legs, and lets prey run away. In co-op only the host runs this.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Collider))]
    public sealed class ZombieController : MonoBehaviour, IDamageable
    {
        /// <summary>Time to search a body that has something.</summary>
        private const float SecondsWithPockets = 45f;

        /// <summary>Metres at which animals run from a car with its engine on.</summary>
        private const float CarFear = 20f;

        private const float CrawlingEyes = 0.5f;
        private const float CrawlingSpeed = 0.5f;
        private const float RepathDistance = 0.25f;

        /// <summary>Far away a rough direction is enough, and a crowd has less to calculate.</summary>
        private const float RepathShare = 0.08f;


        private const float ArriveDistance = 0.6f;

        // A ball in front of the chest that finds what stands in the way.
        private const float BlockHeight = 0.6f;
        private const float BlockDistance = 0.45f;
        private const float BlockRadius = 0.35f;

        // How prey looks for a way out: points around it, and the one furthest from the threat wins.
        private const int FleeDirections = 8;
        private const float FleeDistance = 11f;

        // Shared, because it is only used within one call.
        private static readonly Collider[] Nearby = new Collider[16];

        [SerializeField] private ZombieConfig config;
        [SerializeField] private Transform eyes;
        [SerializeField] private bool logTransitions;

        private NavMeshAgent agent;
        private GameSession session;
        private Vector3 lastKnownTarget;
        private Vector3 searchCenter;
        private float wanderPause;
        private Structure blocker;
        private StructureManager structures;
        private Carcass carcass;
        private Vector3 push;
        private WindowPane pane;
        // Harm that it takes while it dives through a window, and the speed with which a killed one falls out of it.
        private const float GiantForce = 2.4f, SurpriseForce = 1.8f, CrawlerForce = 0.3f, RamForce = 4f;
        private const float HelplessFactor = 2f, OutOfWindow = 1.4f;
        private Vector3 climbFrom;
        private Vector3 climbTo;
        private float climbed;

        [Tooltip("What a dead one carries. One for each outfit, in the same order.")]
        [SerializeField] private LootTable[] pockets = new LootTable[0];
        private Vector3 threat;
        private float fleeLeft;
        private bool isProvoked;

        // A charge: seconds left of the start, seconds left of the run, and where to.
        private float untilCharge;
        private float chargeLeft;
        private float chargeRest;
        private Vector3 chargeWay;
        private bool isWatched;
        private readonly Ambush ambush = new Ambush();

        // Seconds of fire and of poisonous air that are left, and what a guest was told.
        private float burnLeft;
        private float chokeLeft;
        private bool isShownBurning;

        /// <summary>The speed that a car gave it just now, or zero. A dead one flies with it.</summary>
        public Vector3 Ram { get; private set; }
        public bool IsReplica => isReplica;

        /// <summary>Raised when it screams, with the place and how far it carries.</summary>
        public event Action<Vector3, float> Screamed;

        public ZombieBrain Brain { get; private set; }
        public Health Health { get; private set; }
        public ZombieLimbs Limbs { get; } = new ZombieLimbs();

        /// <summary>Raised with what it just lost, before the health changes.</summary>
        public event Action<LostParts> LostPart;
        public bool IsUnaware =>
            !IsFleeing && (Brain.State == ZombieState.Idle || Brain.State == ZombieState.Search);

        public bool IsBurning => isReplica ? isShownBurning : burnLeft > 0f;

        public CreatureKind Kind => config.Kind;

        /// <summary>The name of its settings, such as "RunnerZombie".</summary>
        public string Species => config.name;
        public SoundSet Voice => config.Voice;
        public bool HasMeat => carcass != null && !carcass.IsEmpty;

        private bool IsFleeing => fleeLeft > 0f;

        private bool HasArrived => !agent.pathPending && agent.remainingDistance <= ArriveDistance;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.autoTraverseOffMeshLink = false;
            // The better ones cost too much in a crowd.
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            carcass = GetComponentInChildren<Carcass>();
            Brain = new ZombieBrain(config.ToTuning());
            Brain.StateChanged += OnStateChanged;
            Health = new Health(config.MaxHealth);
            Health.Died += OnDied;
        }

        /// <summary>Also of an infected one.</summary>
        public bool IsAnimal => Type >= SpawnConfig.FirstAnimalType;

        public bool IsAmbusher => config.IsAmbusher;
        public bool IsScreamer => config.ScreamRange > 0f;
        public bool IsSilent => config.IsSilent;

        /// <summary>How far it bursts when it dies. 0 when it does not.</summary>
        public float BurstRange => config.BurstRange;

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
            if (config.Kind != CreatureKind.Zombie) return;
            float health = config.MaxHealth * session.Rules.ZombieHealth;
            Health.Mirror(health, health);
        }

        /// <summary>From now on it does not think or walk. It only shows what the host reports.</summary>
        public void BecomeReplica()
        {
            isReplica = true;
            enabled = false;
            agent.enabled = false;
        }

        /// <summary>Copies the host's state. Health is a part of the maximum, from 0 to 1.</summary>
        public void Mirror(ZombieState state, float health, LostParts lost, bool isBurning)
        {
            isShownBurning = isBurning;
            LostParts before = Limbs.Lost;
            Limbs.Mirror(lost);
            NoticeLoss(before);
            if (state == ZombieState.Dead)
            {
                // Of a dead one it tells whether there is meat.
                if (carcass != null) carcass.Mirror(health > 0f);
                health = 0f;
                // The host only says that it is dead. What else it was can be seen.
                if (Brain.State != ZombieState.Dead) Ram = Brain.State == ZombieState.Climbing ? transform.forward * OutOfWindow : Vehicle.ThrowAt(transform.position);
            }

            Health.Mirror(health * Health.Max, Health.Max);
            Brain.Mirror(state);
        }

        private void Update()
        {
            // A dead one goes on burning for a while.
            burnLeft -= Time.deltaTime * (1f + session.Weather.Rain);
            chokeLeft -= Time.deltaTime;
            if (Health.IsDead) return;
            Suffer();
            if (Health.IsDead) return;
            if (Brain.State == ZombieState.Climbing)
            {
                ClimbOn();
                return;
            }

            PlayerCharacter target = session.FindNearestLivingPlayer(transform.position, out float distance);
            bool visible = target != null && CanSee(target);
            if (visible) lastKnownTarget = target.transform.position;

            blocker = FindBlocker();
            FindWindow();
            // Any animal runs from a car, until somebody hurts it.
            if (config.Kind != CreatureKind.Zombie && !isProvoked && Vehicle.FindRunning(transform.position, CarFear) is Vehicle car)
            {
                Brain.Calm();
                FleeFrom(car.transform.position);
            }

            if (config.Kind == CreatureKind.Prey || IsFleeing)
            {
                if (config.Kind == CreatureKind.Prey && visible && distance <= config.DetectRange) FleeFrom(target.transform.position);
                MovePrey();
                return;
            }

            if (config.ChargeRange > 0f && Charge(target, visible, distance)) return;
            // It creeps up only behind a back, or when somebody has other things to do.
            if (config.IsAmbusher)
            {
                if (Brain.State == ZombieState.Idle) ambush.Reset();
                isWatched = ambush.Tick(Time.deltaTime, visible && target.Watches(transform.position), distance);
            }


            // Only the infected have the stubbornness to break things.
            bool isBlocked = (blocker != null || pane != null && !pane.IsBroken) && config.Kind == CreatureKind.Zombie;
            // Nobody is hit through whole glass.
            WindowPane glass = visible && distance <= config.AttackReach && config.Kind == CreatureKind.Zombie
                ? WindowPane.Between(eyes.position, target.ShotOrigin)
                : null;
            if (glass != null)
            {
                pane = glass;
                isBlocked = true;
                distance = config.AttackReach + 0.01f;
                TurnTo(glass.transform.position);
            }

            bool isAhead = visible && IsAhead(target);
            // It has to face somebody before it can strike.
            if (visible && !isAhead && Brain.State == ZombieState.Chase && distance <= config.AttackRange)
            {
                TurnTo(target.transform.position);
                distance = config.AttackRange + 0.01f;
            }

            // It does not turn any more once it has raised its arms.
            bool isOpen = visible && (isAhead || Brain.State != ZombieState.Windup);
            ZombieHit hit = Brain.Tick(Time.deltaTime, distance, isOpen, HasArrived, isBlocked);
            if (hit == ZombieHit.Target)
            {
                bool isSurprise = config.IsAmbusher && !target.Watches(transform.position);
                // Whoever crawls only reaches the legs, and a giant throws everybody over.
                float force = config.IsUnstoppable ? GiantForce : Limbs.IsCrawling ? CrawlerForce : isSurprise ? SurpriseForce : 1f;
                bool hurt = target.TakeBlow(this, config.AttackDamage * Limbs.Strength * session.Rules.ZombieDamage * (isSurprise ? config.SurpriseFactor : 1f), force);
                if (hurt && config.IsVenomous) target.Poison();
                if (hurt && IsBurning) target.Ignite();
            }
            else if (hit == ZombieHit.Obstacle && blocker != null) structures.Damage(blocker, config.AttackDamage * session.Rules.ZombieDamage);
            else if (hit == ZombieHit.Obstacle) pane.Beat();
            if (glass == null && pane != null && blocker == null && TryClimb()) return;
            Move();
            if (Brain.State != ZombieState.Staggered) return;
            agent.Move(push * Time.deltaTime);
            push = Vector3.MoveTowards(push, Vector3.zero, push.magnitude * 6f * Time.deltaTime);
        }

        /// <summary>Lowers its head, runs in a straight line, and needs a moment afterwards. Stepping aside helps.</summary>
        private bool Charge(PlayerCharacter target, bool isVisible, float distance)
        {
            const float start = 0.7f, seconds = 1.5f, rest = 1.3f, pause = 5f, reach = 1.35f, minDistance = 3f, ramFactor = 1.7f;
            chargeRest -= Time.deltaTime;
            if (untilCharge <= 0f && chargeLeft <= 0f)
            {
                if (!isVisible || Brain.State != ZombieState.Chase || chargeRest > 0f || distance > config.ChargeRange || distance < minDistance) return false;
                untilCharge = start;
                Brain.Stagger(start + seconds);
            }

            agent.isStopped = true;
            if (untilCharge > 0f)
            {
                if (target != null) TurnTo(target.transform.position);
                untilCharge -= Time.deltaTime;
                chargeWay = transform.forward;
                if (untilCharge <= 0f) chargeLeft = seconds;
                return true;
            }

            chargeLeft -= Time.deltaTime;
            Vector3 before = transform.position;
            float step = config.ChargeSpeed * session.Weather.WalkFactor * Time.deltaTime;
            agent.Move(chargeWay * step);
            bool hasRammed = target != null && distance < reach;
            if (hasRammed)
            {
                target.TakeBlow(this, config.AttackDamage * ramFactor * session.Rules.ZombieDamage, RamForce);
                target.Nudge(chargeWay);
            }

            // Something stood in the way.
            bool isStuck = (transform.position - before).magnitude < step * 0.3f;
            if (!hasRammed && !isStuck && chargeLeft > 0f) return true;
            chargeLeft = 0f;
            chargeRest = pause;
            Brain.Stagger(isStuck ? rest * 1.6f : rest);
            return true;
        }

        /// <summary>Notes the window it stands at, and turns to it. Null when it does not want to go through one.</summary>
        private void FindWindow()
        {
            pane = null;
            if (!agent.isOnOffMeshLink) return;
            OffMeshLinkData link = agent.currentOffMeshLinkData;
            if (Brain.State != ZombieState.Idle && CanClimb) pane = WindowPane.Near((link.startPos + link.endPos) / 2f);
            if (pane == null)
            {
                // It has lost interest or a leg. Without this it would wait here forever.
                agent.Warp(transform.position);
                return;
            }

            TurnTo(link.endPos);
            // Somebody has built something behind the window.
            if (blocker == null) blocker = StructureAt(link.endPos + Vector3.up * BlockHeight);
        }

        /// <summary>A giant does not fit, and without a leg nobody gets up there.</summary>
        private bool CanClimb => config.Kind == CreatureKind.Zombie && !IsAnimal && !config.IsUnstoppable && !Limbs.IsCrawling;

        private bool TryClimb()
        {
            if (!pane.IsBroken || Brain.State != ZombieState.Chase && Brain.State != ZombieState.Search) return false;
            if (!pane.TryEnter(WindowDive.WindowFreeAt)) return false;
            OffMeshLinkData link = agent.currentOffMeshLinkData;
            climbFrom = transform.position;
            climbTo = link.endPos + Vector3.up * agent.baseOffset;
            climbed = 0f;
            return Brain.Climb(WindowDive.Seconds);
        }

        /// <summary>It dives through head first. The body tips over in ZombieView, and this only goes along below it.</summary>
        private void ClimbOn()
        {
            climbed = Mathf.Min(1f, climbed + Time.deltaTime / WindowDive.Seconds);
            transform.position = Vector3.Lerp(climbFrom, climbTo, WindowDive.At(climbed).Forward);
            TurnTo(climbTo);
            Brain.Tick(Time.deltaTime, float.PositiveInfinity, false, false, false);
            if (Brain.State == ZombieState.Climbing) return;
            transform.position = climbTo;
            agent.CompleteOffMeshLink();
        }

        /// <summary>Sets it on fire. It walks on, and burns until it falls. Only on the host.</summary>
        public void Ignite()
        {
            const float seconds = 11f;
            if (Health.IsDead) return;
            bool wasBurning = burnLeft > 0f;
            burnLeft = seconds;
            // It runs from the place where it began.
            if (!wasBurning && config.Kind == CreatureKind.Prey) FleeFrom(transform.position - transform.forward);
        }

        /// <summary>Stands in a poisonous cloud. Only on the host.</summary>
        public void Choke() => chokeLeft = 0.5f;

        private void Suffer()
        {
            // Little by little, so that it does not bleed and nobody hears a blow.
            const float burning = 17f, choking = 13f;
            float damage = (burnLeft > 0f ? burning : 0f) + (chokeLeft > 0f ? choking : 0f);
            if (damage > 0f) Health.TakeDamage(damage * Time.deltaTime);
        }

        /// <summary>A strong attack throws it back.</summary>
        /// <param name="away">Direction and speed at the start, in metres per second.</param>
        /// <param name="seconds">Until it can do something again.</param>
        public void Stagger(Vector3 away, float seconds)
        {
            if (Health.IsDead || config.IsUnstoppable) return;
            push = away;
            Brain.Stagger(seconds);
        }

        /// <summary>A car hits it. Whoever survives is thrown back.</summary>
        /// <param name="amount">Of damage.</param>
        /// <param name="speed">That it gets, in metres per second.</param>
        public void TakeRam(float amount, Vector3 speed)
        {
            const float mostPush = 7f, seconds = 1.3f;
            Ram = speed;
            TakeHit(amount, Random.value < 0.4f ? HitZone.Leg : HitZone.Body);
            if (Health.IsDead) return;
            Ram = Vector3.zero;
            speed.y = 0f;
            Stagger(Vector3.ClampMagnitude(speed, mostPush), seconds);
        }

        public void TakeDamage(float amount) => TakeHit(amount, HitZone.Body);

        /// <summary>A strike or shot that lands somewhere on it.</summary>
        public void TakeHit(float amount, HitZone zone)
        {
            if (Health.IsDead) return;
            if (Brain.State == ZombieState.Climbing)
            {
                // On its face it cannot protect itself.
                amount *= HelplessFactor;
                Ram = transform.forward * OutOfWindow;
            }

            // Animals stay whole, one that bursts does so anyway, and a giant only has a weak head.
            // An animal without a leg would never fall over, because its bones only know how to walk.
            bool isWhole = IsAnimal || config.BurstRange > 0f;
            if (!isWhole && (!config.IsUnstoppable || zone == HitZone.Head))
            {
                LostParts before = Limbs.Lost;
                amount = Limbs.Hit(zone, amount, Health.Current, Health.Max, Random.value);
                NoticeLoss(before);
            }

            if (!Health.TakeDamage(amount) || Health.IsDead) return;
            Ram = Vector3.zero;

            // Being hit gives the attacker's position away.
            PlayerCharacter target = session.FindNearestLivingPlayer(transform.position, out _);
            if (target == null) return;
            if (config.Kind == CreatureKind.Prey)
            {
                FleeFrom(target.transform.position);
                return;
            }

            isProvoked = true;
            ambush.Stop();
            fleeLeft = 0f;
            lastKnownTarget = target.transform.position;
            Brain.Alert();
        }

        private void NoticeLoss(LostParts before)
        {
            LostParts now = Limbs.Lost & ~before;
            if (now == LostParts.None) return;
            // It looks around from down there.
            if (Limbs.IsCrawling)
            {
                eyes.localPosition = new Vector3(0f, CrawlingEyes, 0.6f);
                // Lies down as well, or shots would hit the air above it and miss the body.
                var shape = GetComponent<CapsuleCollider>();
                shape.direction = 2;
                shape.height = 2f;
                shape.radius = 0.35f;
                shape.center = new Vector3(0f, 0.35f, 0f);
            }

            LostPart?.Invoke(now);
        }

        /// <summary>
        /// Tells it about a noise. A zombie goes to look unless it already has a target, prey runs away,
        /// and a predator does not care.
        /// </summary>
        /// <summary>Somebody opened the door it stood behind. It strikes without looking around first.</summary>
        public void Startle(Vector3 position)
        {
            lastKnownTarget = position;
            TurnTo(position);
            Brain.Alert();
        }

        public void Hear(Vector3 position)
        {
            if (config.Kind == CreatureKind.Prey) FleeFrom(position);
            if (config.Kind != CreatureKind.Zombie) return;
            if (!Brain.Hear()) return;
            searchCenter = position;
            // Where it goes on to after breaking through something on the way.
            lastKnownTarget = position;
            GoTo(position);
        }

        /// <summary>
        /// The structure right in front, or null. The walkable area knows nothing of structures, so a
        /// zombie always takes the shortest way and has to break what stands there.
        /// </summary>
        private Structure FindBlocker()
        {
            Vector3 ahead = agent.steeringTarget - transform.position;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) return null;

            float scale = transform.localScale.x;
            Vector3 center = transform.position + ahead.normalized * (BlockDistance * scale) + Vector3.up * BlockHeight;
            return StructureAt(center, scale);
        }

        private Structure StructureAt(Vector3 center, float scale = 1f)
        {
            int count = Physics.OverlapSphereNonAlloc(center, BlockRadius * scale, Nearby,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!Nearby[i].TryGetComponent(out Structure structure)) continue;
                structures = structure.GetComponentInParent<StructureManager>();
                return structure;
            }

            return null;
        }

        private void Move()
        {
            bool isSwinging = Brain.State == ZombieState.Windup || Brain.State == ZombieState.Recover
                || Brain.State == ZombieState.Staggered;
            agent.isStopped = isSwinging || blocker != null || isWatched;
            // Only one that is after somebody goes through windows.
            int ways = CanClimb && Brain.State != ZombieState.Idle ? NavMesh.AllAreas : NavMesh.AllAreas & ~(1 << ArenaNavMesh.WindowArea);
            if (agent.areaMask != ways) agent.areaMask = ways;
            agent.speed = config.MoveSpeed * (Brain.State == ZombieState.Idle ? config.WanderSpeedFactor : 1f)
                * (Limbs.IsCrawling ? CrawlingSpeed : 1f) * (chokeLeft > 0f ? 0.5f : 1f) * session.Rules.ZombieSpeed * session.Weather.WalkFactor;

            switch (Brain.State)
            {
                case ZombieState.Chase:
                    GoTo(lastKnownTarget);
                    break;

                case ZombieState.Search:
                    if (HasArrived) GoToRandomPointNear(searchCenter);
                    break;

                case ZombieState.Idle:
                    Wander();
                    break;
            }
        }

        private void Wander()
        {
            // Without a reason it does not break things. It turns around.
            if (blocker != null) GoToRandomPointNear(transform.position);
            if (!HasArrived) return;
            wanderPause -= Time.deltaTime;
            if (wanderPause > 0f) return;
            wanderPause = Random.Range(0f, config.MaxWanderPause);
            GoToRandomPointNear(transform.position);
        }

        private void MovePrey()
        {
            fleeLeft -= Time.deltaTime;
            agent.areaMask = NavMesh.AllAreas & ~(1 << ArenaNavMesh.WindowArea);
            agent.speed = config.MoveSpeed * (IsFleeing ? 1f : config.WanderSpeedFactor) * session.Weather.WalkFactor;
            agent.isStopped = blocker != null;
            if (!IsFleeing) Wander();
            else if (HasArrived || blocker != null) RunAway();
        }

        private void FleeFrom(Vector3 position)
        {
            bool wasFleeing = IsFleeing;
            threat = position;
            fleeLeft = config.SearchSeconds;
            if (!wasFleeing) RunAway();
        }

        private void RunAway()
        {
            Vector3 best = transform.position;
            float bestDistance = 0f;
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < FleeDirections; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, turn + i * 360f / FleeDirections, 0f) * Vector3.forward;
                Vector3 wanted = transform.position + direction * FleeDistance;
                if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
                float distance = (hit.position - threat).sqrMagnitude;
                if (distance <= bestDistance) continue;
                best = hit.position;
                bestDistance = distance;
            }

            GoTo(best);
        }

        private void GoTo(Vector3 position)
        {
            float tolerance = Mathf.Max(RepathDistance, Vector3.Distance(transform.position, position) * RepathShare);
            if ((agent.destination - position).sqrMagnitude > tolerance * tolerance)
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

        private void TurnTo(Vector3 place)
        {
            Vector3 offset = place - transform.position;
            offset.y = 0f;
            if (offset == Vector3.zero) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(offset),
                config.TurnDegreesPerSecond * Time.deltaTime);
        }

        private bool IsAhead(PlayerCharacter target)
        {
            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0f;
            return Vector3.Angle(transform.forward, offset) <= config.AttackDegrees * 0.5f;
        }

        private bool CanSee(PlayerCharacter target)
        {
            // Once it has noticed someone, neither its back nor crouching hides them. Only walls do.
            if (IsUnaware)
            {
                Vector3 offset = target.transform.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude > config.DetectRange * target.DetectFactor * session.Rules.ZombieSenses) return false;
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
            bool wasInWindow = Brain.State == ZombieState.Climbing;
            Brain.Kill();
            // Its pockets are on the nearer side. The body itself is already loose.
            if (!isReplica && wasInWindow) transform.position = climbed < 0.35f ? climbFrom : climbTo;
            agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            if (isReplica) return;
            if (carcass != null && config.Meat != null) carcass.Fill(config.Hide == null ? new[] { new ItemStack<ItemConfig>(config.Meat, config.MeatCount) }
                : new[] { new ItemStack<ItemConfig>(config.Meat, config.MeatCount), new ItemStack<ItemConfig>(config.Hide, config.MeatCount) });
            if (carcass != null && pockets.Length > 0) carcass.Fill(pockets[Id % pockets.Length].Roll());
            session.AddKill(config.Experience, config.Kind == CreatureKind.Zombie);
            if (config.BurstRange > 0f) Burst();
            // shortcut: Destroy instead of a pool, add pooling when profiling shows spawn spikes.
            Destroy(gameObject, HasMeat ? Mathf.Max(config.CorpseSeconds, SecondsWithPockets) : config.CorpseSeconds);
        }

        private void Burst()
        {
            float damage = config.BurstDamage * session.Rules.ZombieDamage;
            // A new array, because another bloater in range bursts while this loop runs.
            Collider[] reached = Physics.OverlapSphere(transform.position, config.BurstRange, Physics.AllLayers,
                QueryTriggerInteraction.Ignore);
            foreach (Collider other in reached)
            {
                // An earlier one in this loop may have destroyed or killed it.
                if (other == null || !other.enabled) continue;
                if (other.TryGetComponent(out Structure structure))
                {
                    structure.GetComponentInParent<StructureManager>().Damage(structure, damage);
                    continue;
                }

                var target = other.GetComponentInParent<IDamageable>();
                if (target == null || Physics.Linecast(eyes.position, other.bounds.center,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                target.TakeDamage(damage);
            }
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

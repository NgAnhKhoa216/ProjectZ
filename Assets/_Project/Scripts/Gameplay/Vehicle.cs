using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectZ.Gameplay
{
    /// <summary>What a car drove against. The number is used in messages.</summary>
    public enum CrashKind : byte
    {
        Metal,
        Wood,
        Stone
    }

    /// <summary>
    /// A car, truck or motorbike for the driver and others. In co-op only the host drives it, with the keys of whoever
    /// sits in front. Its solid body is on the layer of the characters, so that zombies look over it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Vehicle : MonoBehaviour, IInteractable
    {
        public const int SeatCount = 4;

        private const float FollowRate = 15f;
        private const float SecondsBetweenNoises = 0.6f;
        private const float SecondsBetweenHits = 0.4f;

        /// <summary>Slower than this somebody can get out.</summary>
        private const float ExitSpeed = 2f;

        private static readonly List<Vehicle> Cars = new List<Vehicle>();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Collider[] Found = new Collider[48];

        [SerializeField] private VehicleKind kind;
        [SerializeField] private Light headlight;

        [Tooltip("Its place in saved games and network messages.")]
        [SerializeField] private int number;
        [SerializeField, Range(0f, 1f)] private float startFuel = 0.5f;
        [SerializeField, Range(0f, 1f)] private float startHealth = 1f;

        [Tooltip("Damage to whoever is run over, times the speed squared.")]
        [SerializeField, Min(0f)] private float ramDamage = 1.5f;
        [SerializeField, Min(0f)] private float minRamSpeed = 3f;

        [Tooltip("Damage to a built structure for each metre per second.")]
        [SerializeField, Min(0f)] private float smashDamage = 22f;

        [Tooltip("Metres at which zombies hear the engine, standing and at full speed.")]
        [SerializeField, Min(0f)] private float idleNoise = 11f;
        [SerializeField, Min(0f)] private float fullNoise = 26f;

        private readonly PlayerCharacter[] seats = new PlayerCharacter[SeatCount];
        private readonly Dictionary<ZombieController, float> lastHits = new Dictionary<ZombieController, float>();
        private VehicleSpec spec;
        private CarMotion motion;
        private Transform body;
        private float untilStarted;
        private float leaning;
        private float lastYaw;
        private RoadState road;
        private float throttle;
        private float steer;
        private bool isBraking;
        private float untilNoise;
        private bool isReplica;
        private bool wasGlassBroken;
        private Light[] headlights;
        private Vector3 shownPosition;
        private Quaternion onHill = Quaternion.identity;
        private Quaternion shownRotation;

        /// <summary>In the order of their numbers.</summary>
        public static IReadOnlyList<Vehicle> All => Cars;

        /// <summary>Raised with the place after driving against something hard, and what that was.</summary>
        public event Action<Vector3, CrashKind> Crashed;

        /// <summary>Raised with the place when a zombie hits it, and when the windows break.</summary>
        public event Action<Vector3> Beaten;
        public event Action<Vector3> GlassBroke;

        /// <summary>Raised when somebody got in or out.</summary>
        public event Action DoorUsed;

        public PlayerCharacter Driver => seats[0];

        /// <summary>Null when the seat is free.</summary>
        public PlayerCharacter RiderIn(int seat) => seats[seat];

        public float Speed => motion.Speed;
        public float SpeedShare => Mathf.Abs(motion.Speed) / spec.Tuning.maxSpeed;
        public float Fuel => motion.Fuel;
        public float Health => motion.Health;
        public bool IsLightOn { get; private set; }
        public bool IsGlassBroken => motion.IsGlassBroken;
        public bool IsRunning => Driver != null && motion.CanRun && untilStarted <= 0f;

        /// <summary>The key is turned, but the engine does not run yet. In the cold that takes longer.</summary>
        public bool IsStarting => Driver != null && motion.CanRun && untilStarted > 0f;
        public bool IsOpen => spec.IsOpen;
        public VehicleKind Kind => kind;
        public float EnginePitch => spec.EnginePitch;

        /// <summary>The weather around the driver, or a mild day without one.</summary>
        public RoadState Road => road;
        /// <summary>The wheels are deep in the snow. Guests only see that it hardly moves.</summary>
        public bool IsStuck => isReplica ? road.IsDeep && Mathf.Abs(motion.Speed) < 0.3f : motion.IsStuck;
        public bool CanGetOut => Mathf.Abs(motion.Speed) < ExitSpeed;

        public string Verb => Driver == null ? $"Drive the {spec.Name}" : $"Get {(IsOpen ? "on" : "in")} the {spec.Name}";
        public bool IsEmpty => FreeSeat < 0;

        // A destroyed player has left the game and counts as null.
        private int FreeSeat => Array.FindIndex(seats, 0, spec.Seats, one => one == null);
        public float Seconds => 0f;

        /// <summary>For one that the game makes itself. Call before it is active.</summary>
        public void Setup(int ownNumber, VehicleKind ownKind, float fuelShare, float healthShare, Light lamp)
        {
            number = ownNumber;
            kind = ownKind;
            startFuel = fuelShare;
            startHealth = healthShare;
            headlight = lamp;
        }

        private void Awake()
        {
            spec = VehicleSpec.Of(kind);
            // Every game leaves something else in the tanks. A saved game or the host says it again. The first one always starts.
            const float emptyShare = 0.3f, firstFuel = 0.15f;
            float fuel = UnityEngine.Random.value < emptyShare ? 0f : startFuel * UnityEngine.Random.Range(0.4f, 1.4f);
            motion = new CarMotion(spec.Tuning, number == 0 ? Mathf.Max(firstFuel, fuel) : fuel, startHealth);
            body = transform.Find("Body");
            shownPosition = transform.position;
            shownRotation = transform.rotation;
            headlights = CreateHeadlights();
        }

        /// <summary>The one light of the scene becomes a pair, each at its own lamp and turned a little outward.</summary>
        private Light[] CreateHeadlights()
        {
            if (spec.IsOpen) return new[] { headlight };
            const float outward = 4f;
            float aside = spec.Width * 0.37f;
            headlight.enabled = false;
            headlight.spotAngle = 52f;
            headlight.innerSpotAngle = 24f;
            headlight.intensity *= 0.75f;
            Vector3 place = headlight.transform.localPosition;
            float pitch = headlight.transform.localEulerAngles.x;
            Light right = Instantiate(headlight, transform);
            Put(headlight, -1f);
            Put(right, 1f);
            return new[] { headlight, right };

            void Put(Light lamp, float side)
            {
                lamp.transform.localPosition = new Vector3(side * aside, place.y, place.z);
                lamp.transform.localRotation = Quaternion.Euler(pitch, side * outward, 0f);
            }
        }

        private void OnEnable()
        {
            Cars.Add(this);
            Cars.Sort((a, b) => a.number.CompareTo(b.number));
        }

        private void OnDisable() => Cars.Remove(this);

        public bool Interact(PlayerCharacter player)
        {
            int seat = FreeSeat;
            if (seat < 0) return true;
            Sit(player, seat);
            player.EnterCar(this);
            return true;
        }

        private void Sit(PlayerCharacter player, int seat)
        {
            seats[seat] = player;
            if (seat == 0 && player != null) untilStarted = WeatherAt(player).IsCold ? spec.Tuning.coldStart : spec.Tuning.normalStart;
            DoorUsed?.Invoke();
        }

        private static RoadState WeatherAt(PlayerCharacter driver) =>
            new RoadState(driver.Session.Weather.Rain, driver.Session.Weather.Temperature(driver.Session.Clock.Hour), driver.Session.Weather.SnowCover);

        /// <summary>Frees the seat of a player. Only the player calls it.</summary>
        public void Leave(PlayerCharacter player)
        {
            int seat = Array.IndexOf(seats, player);
            if (seat < 0) return;
            seats[seat] = null;
            DoorUsed?.Invoke();
        }

        /// <summary>The keys of the driver. They count until the next call.</summary>
        public void Drive(float wantedThrottle, float wantedSteer, bool wantsBrake, bool isLightOn)
        {
            throttle = wantedThrottle;
            steer = wantedSteer;
            isBraking = wantsBrake;
            IsLightOn = isLightOn;
        }

        /// <summary>From now on it only shows what the host reports.</summary>
        public void BecomeReplica() => isReplica = true;

        public void Mirror(Vector3 position, float yaw, float speed, float fuel, float health, bool isLightOn, bool isGlassBroken)
        {
            // A crash is reported by itself.
            const float crash = 0.03f, beating = 0.007f;
            float lost = motion.Health - health;
            if (lost > beating && lost < crash) Beaten?.Invoke(position);
            motion.MirrorGlass(isGlassBroken ? 1f : 0f);
            ShowGlass(true);
            shownPosition = OnGround(position);
            shownRotation = Quaternion.Euler(0f, yaw, 0f);
            motion.Mirror(speed, fuel, health);
            IsLightOn = isLightOn;
        }

        /// <summary>Copies who sits where. Null is a free seat.</summary>
        public void MirrorSeat(int seat, PlayerCharacter player)
        {
            if (seats[seat] == player) return;
            Sit(player, seat);
        }

        public CarSave Describe() => new CarSave
        {
            place = GameSaver.ToSave(transform.position), yaw = transform.eulerAngles.y, fuel = Fuel, health = Health,
            glassDamage = motion.GlassDamage
        };

        public void Restore(in CarSave save)
        {
            transform.SetPositionAndRotation(OnGround(GameSaver.ToVector(save.place)), Quaternion.Euler(0f, save.yaw, 0f));
            motion.Mirror(0f, save.fuel, save.health);
            motion.MirrorGlass(save.glassDamage);
            ShowGlass(false);
        }

        private void Update()
        {
            road = Driver != null ? WeatherAt(Driver) : default;
            untilStarted -= Time.deltaTime;
            if (isReplica) Follow();
            else Simulate(Time.deltaTime);
            Lean();
            foreach (Light lamp in headlights) lamp.enabled = IsLightOn && IsRunning;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == null) continue;
                // On a motorbike they are seen, one behind the other, and lean with it.
                const float seatBack = 0.16f, seatDistance = 0.42f;
                Quaternion rotation = IsOpen ? transform.rotation * body.localRotation : transform.rotation;
                Vector3 offset = IsOpen ? rotation * Vector3.back * (seatBack + i * seatDistance) : Vector3.zero;
                seats[i].transform.SetPositionAndRotation(transform.position + offset, rotation);
            }
        }

        /// <summary>A motorbike leans into every bend, and on its stand when nobody rides it.</summary>
        private void Lean()
        {
            float yaw = transform.eulerAngles.y;
            float turned = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            // The root only turns, so that everything else can go on counting on a flat plan.
            onHill = Quaternion.Slerp(onHill, TownView.LeanAt(transform.position, yaw, spec.Width, spec.Length), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (!IsOpen) body.localRotation = onHill;
            if (!IsOpen || Time.deltaTime <= 0f) return;
            const float maxLean = 38f, onStand = 9f, leanRate = 7f, gravity = 9.8f;
            float sideways = motion.Speed * turned / Time.deltaTime * Mathf.Deg2Rad;
            float wanted = Driver == null ? onStand : -Mathf.Clamp(Mathf.Atan(sideways / gravity) * Mathf.Rad2Deg, -maxLean, maxLean);
            leaning = Mathf.Lerp(leaning, wanted, 1f - Mathf.Exp(-leanRate * Time.deltaTime));
            body.localRotation = onHill * Quaternion.Euler(0f, 0f, leaning);
        }

        private static Vector3 OnGround(Vector3 place) => new Vector3(place.x, TownView.GroundAt(place.x, place.z), place.z);

        private void Follow()
        {
            const float jump = 6f;
            bool isFar = (shownPosition - transform.position).sqrMagnitude > jump * jump;
            float share = isFar ? 1f : 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            transform.SetPositionAndRotation(OnGround(Vector3.Lerp(transform.position, shownPosition, share)),
                Quaternion.Slerp(transform.rotation, shownRotation, share));
        }

        private void Simulate(float deltaTime)
        {
            if (Driver == null) Drive(0f, 0f, true, false);
            float turn = motion.Tick(deltaTime, Driver != null && untilStarted <= 0f, throttle, steer, isBraking, road);
            MakeNoise(deltaTime);
            if (motion.Speed == 0f) return;

            Quaternion rotation = transform.rotation * Quaternion.Euler(0f, turn, 0f);
            Vector3 position = OnGround(transform.position + rotation * Quaternion.Euler(0f, motion.Slide, 0f) * Vector3.forward * (motion.Speed * deltaTime));
            Collider obstacle = FindObstacle(position, rotation);
            if (obstacle == null)
            {
                transform.SetPositionAndRotation(position, rotation);
                return;
            }

            // Somebody of the team is never hurt, only in the way.
            if (obstacle.GetComponentInParent<PlayerCharacter>() != null)
            {
                motion.SlowDown(0f);
                return;
            }

            float impact = motion.Crash();
            if (impact <= 0f) return;
            Crashed?.Invoke(position, KindOf(obstacle));
            Structure structure = obstacle.GetComponentInParent<Structure>();
            if (structure != null) structure.GetComponentInParent<StructureManager>().Damage(structure, impact * smashDamage * spec.Ram);
            if (IsOpen) ThrowRiders(impact);
        }

        /// <summary>Nothing holds anybody on a motorbike.</summary>
        private void ThrowRiders(float impact)
        {
            const float holdSpeed = 6f, damagePerSpeed = 4.5f;
            if (impact < holdSpeed) return;
            foreach (PlayerCharacter rider in seats.ToArray())
            {
                if (rider != null) rider.ThrowOff((impact - holdSpeed) * damagePerSpeed + 5f);
            }
        }

        /// <summary>By the name that the town builder gave it.</summary>
        private static CrashKind KindOf(Collider obstacle)
        {
            if (obstacle.GetComponentInParent<Vehicle>() != null || obstacle.name == "Car") return CrashKind.Metal;
            bool isWood = obstacle.name == "Tree" || obstacle.name == "Fence" || obstacle.name == "Crate"
                || obstacle.GetComponentInParent<Structure>() != null;
            return isWood ? CrashKind.Wood : CrashKind.Stone;
        }

        /// <summary>Repeats a crash that the host reports.</summary>
        public void ShowCrash(Vector3 place, CrashKind kind) => Crashed?.Invoke(place, kind);

        /// <summary>A car in range with its engine on, or null.</summary>
        public static Vehicle FindRunning(Vector3 position, float range)
        {
            foreach (Vehicle car in Cars)
            {
                if (car.IsRunning && car.DistanceTo(position) <= range) return car;
            }

            return null;
        }

        /// <summary>Something solid at a place, or null. Zombies and animals there are run over.</summary>
        private Collider FindObstacle(Vector3 position, Quaternion rotation)
        {
            // Over the curb and whatever else is flat.
            const float lift = 0.35f;
            const float halfHeight = 0.55f;
            Quaternion tilted = rotation * TownView.LeanAt(position, rotation.eulerAngles.y, spec.Width, spec.Length);
            int count = Physics.OverlapBoxNonAlloc(position + Vector3.up * (lift + halfHeight),
                new Vector3(spec.Width / 2f, halfHeight, spec.Length / 2f), Found, tilted, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Collider obstacle = null;
            for (int i = 0; i < count; i++)
            {
                // A mesh is the land, which is only ever below.
                if (Found[i] is MeshCollider || Found[i].transform.IsChildOf(transform) || Found[i].gameObject.layer == LooseProp.DebrisLayer) continue;
                if (Mathf.Abs(motion.Speed) >= minRamSpeed && Found[i].TryGetComponent(out LooseProp prop))
                {
                    prop.Knock(transform.forward * motion.Speed);
                    motion.SlowDown(0.82f);
                    motion.Hurt(0.012f);
                    continue;
                }

                var victim = Found[i].GetComponentInParent<ZombieController>();
                if (victim == null) obstacle = Found[i];
                else RunOver(victim);
            }

            return obstacle;
        }

        private void RunOver(ZombieController victim)
        {
            float speed = Mathf.Abs(motion.Speed);
            if (speed < minRamSpeed || victim.Health.IsDead) return;
            if (lastHits.TryGetValue(victim, out float last) && Time.time - last < SecondsBetweenHits) return;
            // Those who are gone would stay in the list forever.
            if (lastHits.Count > 40) lastHits.Clear();
            lastHits[victim] = Time.time;
            victim.TakeRam(ramDamage * spec.Ram * speed * speed, ThrowOf(victim.transform.position));
            motion.SlowDown(1f - 0.1f / spec.Ram);
            motion.Hurt(spec.Tuning.victimDamage);
        }

        /// <summary>Ahead of it and to the nearer side, a little faster than it drives.</summary>
        private Vector3 ThrowOf(Vector3 place)
        {
            const float most = 17f;
            float speed = Mathf.Min(most, Mathf.Abs(motion.Speed)), side = Mathf.Clamp(transform.InverseTransformPoint(place).x / (spec.Width / 2f), -1f, 1f);
            // A tall front throws ahead, and a low one over the bonnet.
            float up = spec.Height > 2f ? 0.12f : 0.3f;
            return transform.forward * (Mathf.Sign(motion.Speed) * speed * 1.1f) + transform.right * (side * speed * 0.4f) + Vector3.up * (1f + speed * up);
        }

        /// <summary>What a car does to somebody who dies at a place, or zero when none is there. For guests.</summary>
        public static Vector3 ThrowAt(Vector3 place)
        {
            const float range = 2.5f;
            foreach (Vehicle car in Cars) if (Mathf.Abs(car.motion.Speed) >= car.minRamSpeed && car.DistanceTo(place) <= range) return car.ThrowOf(place);
            return Vector3.zero;
        }

        private void MakeNoise(float deltaTime)
        {
            untilNoise -= deltaTime;
            if (untilNoise > 0f || !IsRunning) return;
            untilNoise = SecondsBetweenNoises;
            Driver.MakeNoise(Mathf.Lerp(idleNoise, fullNoise, SpeedShare) * spec.Noise);
        }

        /// <summary>Zombies beat on it. Returns false once the windows are broken, when it protects nobody any more.</summary>
        public bool TryAbsorb(float damage)
        {
            if (IsOpen) return false;
            bool isSafe = motion.Beat(damage);
            if (isSafe) Beaten?.Invoke(transform.position);
            if (isSafe && motion.IsGlassBroken) ShowGlass(true);
            return isSafe;
        }

        /// <summary>A grenade next to it. Whoever sits inside is safe this time, but the windows are not.</summary>
        /// <param name="share">The part of the full force, from 0 to 1.</param>
        public void Blast(float share)
        {
            motion.Hurt(0.35f * share);
            motion.Beat(spec.Tuning.glassStrength * 1.2f * share);
            if (motion.IsGlassBroken) ShowGlass(true);
            Beaten?.Invoke(transform.position);
        }

        /// <summary>Dark holes instead of windows.</summary>
        private void ShowGlass(bool isLoud)
        {
            bool isBroken = motion.IsGlassBroken;
            if (isBroken == wasGlassBroken) return;
            wasGlassBroken = isBroken;
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                if (!part.name.EndsWith("Glass")) continue;
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColor, isBroken ? new Color(0.015f, 0.015f, 0.018f) : part.sharedMaterial.color);
                part.SetPropertyBlock(block);
            }

            if (isBroken && isLoud) GlassBroke?.Invoke(transform.position + Vector3.up);
        }

        /// <summary>Fills the tank or repairs the engine. Returns false when that was of no use.</summary>
        /// <param name="item">Fuel or scrap.</param>
        /// <param name="repairShare">How much more or less a repair restores.</param>
        public bool Service(ItemConfig item, float repairShare)
        {
            bool isUseful = motion.Service(item.FuelRestored, item.CarRepair * repairShare);
            ShowGlass(false);
            return isUseful;
        }

        public bool Needs(ItemConfig item) => motion.Needs(item.FuelRestored, item.CarRepair);

        /// <summary>The nearest point of its side, at the height of a tank.</summary>
        public Vector3 TankFor(Vector3 position)
        {
            const float height = 0.75f;
            Vector3 local = transform.InverseTransformPoint(position);
            return transform.TransformPoint(new Vector3(Mathf.Clamp(local.x, -spec.Width / 2f, spec.Width / 2f), height, Mathf.Clamp(local.z, -spec.Length / 2f, spec.Length / 2f)));
        }

        /// <summary>The nearest car that somebody can work on, or null.</summary>
        public static Vehicle FindNear(Vector3 position, float range)
        {
            Vehicle nearest = null;
            foreach (Vehicle car in Cars)
            {
                float distance = car.DistanceTo(position);
                if (distance > range) continue;
                range = distance;
                nearest = car;
            }

            return nearest;
        }

        /// <summary>From its outside, along the ground.</summary>
        public float DistanceTo(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            float x = Mathf.Max(0f, Mathf.Abs(local.x) - spec.Width / 2f);
            float z = Mathf.Max(0f, Mathf.Abs(local.z) - spec.Length / 2f);
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>A free place next to it, on the side of the seat if possible.</summary>
        public Vector3 FindExit(PlayerCharacter player)
        {
            float aside = spec.Width / 2f + 0.75f;
            float side = Array.IndexOf(seats, player) % 2 == 0 ? -1f : 1f;
            foreach (Vector3 offset in new[]
            {
                new Vector3(side * aside, 0f, 0.3f), new Vector3(side * aside, 0f, -1.4f), new Vector3(-side * aside, 0f, 0.3f),
                new Vector3(-side * aside, 0f, -1.4f), new Vector3(0f, 0f, -spec.Length / 2f - 0.8f), new Vector3(0f, 0f, spec.Length / 2f + 0.8f)
            })
            {
                const float radius = 0.4f;
                Vector3 place = OnGround(transform.TransformPoint(offset)) + Vector3.up * 0.1f;
                Vector3 middle = transform.position + Vector3.up;
                bool isFree = !Physics.CheckCapsule(place + Vector3.up * (radius + 0.1f), place + Vector3.up * 1.5f, radius,
                        Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    && !Physics.Linecast(middle, place + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (isFree) return place;
            }

            return NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 8f, NavMesh.AllAreas)
                ? hit.position : transform.TransformPoint(new Vector3(side * aside, 0f, 0f));
        }
    }
}

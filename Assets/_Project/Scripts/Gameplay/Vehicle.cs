using System;
using System.Collections.Generic;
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
    /// A car for the driver and three others. In co-op only the host drives it, with the keys of whoever
    /// sits in front. Its solid body is on the layer of the characters, so that zombies look over it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Vehicle : MonoBehaviour, IInteractable
    {
        public const int SeatCount = 4;

        private const float HalfWidth = 0.95f;
        private const float HalfLength = 2.2f;
        private const float FollowRate = 15f;
        private const float SecondsBetweenNoises = 0.6f;
        private const float SecondsBetweenHits = 0.4f;

        /// <summary>Slower than this somebody can get out.</summary>
        private const float ExitSpeed = 2f;

        private static readonly List<Vehicle> Cars = new List<Vehicle>();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Collider[] Found = new Collider[48];

        [SerializeField] private CarTuning tuning = new CarTuning();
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
        private CarMotion motion;
        private float throttle;
        private float steer;
        private bool isBraking;
        private float untilNoise;
        private bool isReplica;
        private bool wasGlassBroken;
        private Light[] headlights;
        private Vector3 shownPosition;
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
        public float SpeedShare => Mathf.Abs(motion.Speed) / tuning.maxSpeed;
        public float Fuel => motion.Fuel;
        public float Health => motion.Health;
        public bool IsLightOn { get; private set; }
        public bool IsGlassBroken => motion.IsGlassBroken;
        public bool IsRunning => Driver != null && motion.CanRun;
        public bool CanGetOut => Mathf.Abs(motion.Speed) < ExitSpeed;

        public string Verb => Driver == null ? "Drive" : "Get in";
        public bool IsEmpty => Array.TrueForAll(seats, player => player != null);
        public float Seconds => 0f;

        private void Awake()
        {
            motion = new CarMotion(tuning, startFuel, startHealth);
            shownPosition = transform.position;
            shownRotation = transform.rotation;
            headlights = CreateHeadlights();
        }

        /// <summary>The one light of the scene becomes a pair, each at its own lamp and turned a little outward.</summary>
        private Light[] CreateHeadlights()
        {
            const float aside = 0.7f, outward = 4f;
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
            // A destroyed player has left the game and counts as null.
            int seat = Array.FindIndex(seats, one => one == null);
            if (seat < 0) return true;
            Sit(player, seat);
            player.EnterCar(this);
            return true;
        }

        private void Sit(PlayerCharacter player, int seat)
        {
            seats[seat] = player;
            DoorUsed?.Invoke();
        }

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
            shownPosition = position;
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
            transform.SetPositionAndRotation(GameSaver.ToVector(save.place), Quaternion.Euler(0f, save.yaw, 0f));
            motion.Mirror(0f, save.fuel, save.health);
            motion.MirrorGlass(save.glassDamage);
            ShowGlass(false);
        }

        private void Update()
        {
            if (isReplica) Follow();
            else Simulate(Time.deltaTime);
            foreach (Light lamp in headlights) lamp.enabled = IsLightOn && IsRunning;
            foreach (PlayerCharacter player in seats)
            {
                if (player != null) player.transform.SetPositionAndRotation(transform.position, transform.rotation);
            }
        }

        private void Follow()
        {
            const float jump = 6f;
            bool isFar = (shownPosition - transform.position).sqrMagnitude > jump * jump;
            float share = isFar ? 1f : 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, shownPosition, share),
                Quaternion.Slerp(transform.rotation, shownRotation, share));
        }

        private void Simulate(float deltaTime)
        {
            if (Driver == null) Drive(0f, 0f, true, false);
            float turn = motion.Tick(deltaTime, Driver != null, throttle, steer, isBraking);
            MakeNoise(deltaTime);
            if (motion.Speed == 0f) return;

            Quaternion rotation = transform.rotation * Quaternion.Euler(0f, turn, 0f);
            Vector3 position = transform.position + rotation * Vector3.forward * (motion.Speed * deltaTime);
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
            if (structure != null) structure.GetComponentInParent<StructureManager>().Damage(structure, impact * smashDamage);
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
            int count = Physics.OverlapBoxNonAlloc(position + Vector3.up * (lift + halfHeight),
                new Vector3(HalfWidth, halfHeight, HalfLength), Found, rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Collider obstacle = null;
            for (int i = 0; i < count; i++)
            {
                if (Found[i].transform.IsChildOf(transform) || Found[i].gameObject.layer == LooseProp.DebrisLayer) continue;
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
            victim.TakeHit(ramDamage * speed * speed, UnityEngine.Random.value < 0.4f ? HitZone.Leg : HitZone.Body);
            motion.SlowDown(0.9f);
            motion.Hurt(0.004f);
        }

        private void MakeNoise(float deltaTime)
        {
            untilNoise -= deltaTime;
            if (untilNoise > 0f || !IsRunning) return;
            untilNoise = SecondsBetweenNoises;
            Driver.MakeNoise(Mathf.Lerp(idleNoise, fullNoise, SpeedShare));
        }

        /// <summary>Zombies beat on it. Returns false once the windows are broken, when it protects nobody any more.</summary>
        public bool TryAbsorb(float damage)
        {
            bool isSafe = motion.Beat(damage);
            if (isSafe) Beaten?.Invoke(transform.position);
            if (isSafe && motion.IsGlassBroken) ShowGlass(true);
            return isSafe;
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
        public bool Service(ItemConfig item)
        {
            bool isUseful = motion.Service(item.FuelRestored, item.CarRepair);
            ShowGlass(false);
            return isUseful;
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
            float x = Mathf.Max(0f, Mathf.Abs(local.x) - HalfWidth);
            float z = Mathf.Max(0f, Mathf.Abs(local.z) - HalfLength);
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>A free place next to it, on the side of the seat if possible.</summary>
        public Vector3 FindExit(PlayerCharacter player)
        {
            const float aside = HalfWidth + 0.75f;
            float side = Array.IndexOf(seats, player) % 2 == 0 ? -1f : 1f;
            foreach (Vector3 offset in new[]
            {
                new Vector3(side * aside, 0f, 0.3f), new Vector3(side * aside, 0f, -1.4f), new Vector3(-side * aside, 0f, 0.3f),
                new Vector3(-side * aside, 0f, -1.4f), new Vector3(0f, 0f, -HalfLength - 0.8f), new Vector3(0f, 0f, HalfLength + 0.8f)
            })
            {
                const float radius = 0.4f;
                Vector3 place = transform.TransformPoint(offset);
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

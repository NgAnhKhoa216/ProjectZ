using System;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Everything that is thrown, burns or poisons the air. Every computer shows the same flights and
    /// fires, because they only depend on where something was thrown. Only the host lets them hurt.
    /// shortcut: fires of thrown bottles are not saved, save them when somebody misses that.
    /// </summary>
    public sealed class Hazards : MonoBehaviour
    {
        private const float BlastRadius = 6f, BlastDamage = 170f, BlastNoise = 65f;

        /// <summary>From the throw to the explosion.</summary>
        private const float FuseSeconds = 2.5f;

        private const float FireSeconds = 15f, FireSize = 2.5f, BottleNoise = 18f;
        private const float GasSeconds = 18f, GasSize = 4.2f, GasNoise = 9f;
        private const float SecondsBetweenBites = 0.25f;

        /// <summary>Metres at which a burning zombie can set the next one on fire, and how likely that is each time.</summary>
        private const float SpreadRange = 1.15f, SpreadChance = 0.12f;

        /// <summary>Nobody sees or hears it further away.</summary>
        private const float VisibleRange = 42f, AudibleRange = 15f, WarmRange = 4f;

        // With a flashlight, two headlights and a blast that makes eight, and nothing is lit by more lamps at a time.
        private const int LightCount = 4, ArcPoints = 22;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly List<Patch> Patches = new List<Patch>();

        // Shared, because they are only used within one call.
        private static readonly Collider[] Reached = new Collider[256];
        private readonly HashSet<Component> struck = new HashSet<Component>();

        [SerializeField] private GameSession session;
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private StructureManager structures;

        [Tooltip("Adds light, for flames and sparks.")]
        [SerializeField] private Material glow;

        [Tooltip("Covers what is behind it, for smoke and gas.")]
        [SerializeField] private Material smoke;

        [Tooltip("The colours of everything that can be held in a hand.")]
        [SerializeField] private Material held;

        private readonly List<Flight> flights = new List<Flight>();
        private readonly Light[] lights = new Light[LightCount];
        private readonly Patch[] lit = new Patch[LightCount];
        private readonly (Patch Fire, float Share)[] lamps = new (Patch, float)[LightCount];
        // Materials and pictures that belong to no file.
        private readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        private ParticleSystem flames;
        private ParticleSystem tongues;
        private ParticleSystem clouds;
        private ParticleSystem sparks;
        private Light flash;
        private LineRenderer arc;
        private LineRenderer ring;
        private float untilBite;
        private int aimFrame = -1;

        /// <summary>The one of the open scene, or null in a scene without one.</summary>
        public static Hazards Current { get; private set; }

        /// <summary>Shows only the colour of every corner. Null in a scene from before fire.</summary>
        public Material Plain => smoke;

        /// <summary>Raised with the place when a grenade goes off, and when a bottle breaks.</summary>
        public event Action<Vector3> Exploded;
        public event Action<Vector3, ThrowKind> Broke;

        private sealed class Flight
        {
            public ThrowKind Kind;
            public Vector3 From;
            public Vector3 To;
            public float Seconds;
            public float Age;
            public PlayerCharacter Thrower;
            public Transform Body;
            public Vector3 Spin;
        }

        private sealed class Patch
        {
            public Vector3 Place;
            public float Size;
            public float Age;
            public float Seconds;
            public bool IsGas;

            // Particles that are due.
            public float Flames;
            public float Smoke;

            /// <summary>Grows quickly, and dies down at the end.</summary>
            public float Strength => Mathf.Clamp01(0.25f + Age * 2f) * Mathf.Clamp01((Seconds - Age) / 3f);
        }

        private void Awake()
        {
            Current = this;
            Patches.Clear();
            Texture2D soft = CreateSoftDot();
            flames = CreateParticles("Flames", glow, soft, 2400, ParticleSystemRenderMode.Billboard);
            // From nearly white over orange to a dark red, while it gets smaller.
            Fade(flames, new[] { (new Color(1f, 0.78f, 0.35f), 0f), (new Color(1f, 0.42f, 0.08f), 0.35f), (new Color(0.55f, 0.08f, 0.02f), 1f) }, 0.75f, 0.12f, 1f, 0.3f);
            // These cover what is behind them, or they would be only a shine by day.
            tongues = CreateParticles("Tongues", smoke, CreateTongues(), 1500, ParticleSystemRenderMode.Billboard);
            Fade(tongues, new[] { (new Color(1f, 0.9f, 0.5f), 0f), (new Color(1f, 0.68f, 0.24f), 0.45f), (new Color(0.95f, 0.33f, 0.08f), 1f) }, 0.95f, 0.14f, 0.7f, 1.1f);
            ParticleSystem.MainModule tongue = tongues.main;
            tongue.startSize3D = true;
            ParticleSystem.TextureSheetAnimationModule frames = tongues.textureSheetAnimation;
            frames.enabled = true;
            frames.numTilesX = frames.numTilesY = TongueTiles;
            var front = tongues.GetComponent<ParticleSystemRenderer>();
            front.flip = new Vector3(0.5f, 0f, 0f);
            // In front of its smoke.
            front.sortingFudge = -20f;
            clouds = CreateParticles("Smoke", smoke, soft, 900, ParticleSystemRenderMode.Billboard);
            Fade(clouds, new[] { (Color.white, 0f), (Color.white, 1f) }, 1f, 0.2f, 0.45f, 1.5f);
            sparks = CreateParticles("Sparks", glow, soft, 400, ParticleSystemRenderMode.Stretch);
            Fade(sparks, new[] { (new Color(1f, 0.8f, 0.4f), 0f), (new Color(1f, 0.3f, 0.05f), 1f) }, 1f, 0f, 1f, 0.4f);
            ParticleSystem.MainModule falling = sparks.main;
            falling.gravityModifier = 0.8f;

            for (int i = 0; i < lights.Length; i++) lights[i] = CreateLight($"Fire Light {i}", new Color(1f, 0.55f, 0.22f), 9f);
            flash = CreateLight("Blast Light", new Color(1f, 0.75f, 0.45f), 26f);
            arc = CreateLine("Throw Arc", ArcPoints, false);
            ring = CreateLine("Throw Ring", 28, true);
        }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players)
            {
                PlayerCharacter thrower = player;
                player.Thrown += (item, from, to) => Launch(thrower, item, from, to);
            }

            if (ArenaNavMesh.World.GetComponent<TownView>() == null) return;
            foreach (BurningPlace fire in TownView.Layout.Fires)
            {
                Patches.Add(new Patch { Place = new Vector3(fire.X, fire.Y + TownView.GroundAt(fire.X, fire.Z), fire.Z), Size = fire.Size, Seconds = float.PositiveInfinity, Age = 1f });
            }
        }

        private void OnDestroy()
        {
            Patches.Clear();
            foreach (UnityEngine.Object one in made) Destroy(one);
        }

        // ---- Where it lands ----

        /// <summary>Where something thrown at a point ends: there, or in front of the first thing in the way.</summary>
        /// <param name="thrower">Who throws.</param>
        /// <param name="aim">Where they want it to land.</param>
        /// <param name="isReal">Whether it is thrown, and breaks the windows on its way. Otherwise it only looks.</param>
        /// <param name="from">The hand.</param>
        /// <param name="to">The place on the ground.</param>
        public static void Aim(PlayerCharacter thrower, Vector3 aim, bool isReal, out Vector3 from, out Vector3 to)
        {
            const int steps = 14;
            const float highest = 1.8f, side = 0.12f;
            from = thrower.ShotOrigin + Vector3.up * 0.35f;
            Vector3 way = aim - from;
            way.y = 0f;
            way *= Throwing.Shorten(way.magnitude);
            to = Ground(new Vector3(from.x + way.x, thrower.transform.position.y + highest, from.z + way.z));
            float seconds = Throwing.Seconds(way.magnitude);
            Vector3 before = from;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 next = At(from, to, seconds, i / (float)steps);
                Vector3 step = next - before;
                // The last step ends on the ground, which is not in the way.
                float length = i == steps ? step.magnitude - side * 2f : step.magnitude;
                if (length > 0f && Physics.Raycast(before, step, out RaycastHit wall, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    to = Ground(wall.point + wall.normal * side);
                    next = wall.point;
                    i = steps;
                }

                WindowPane glass = isReal ? WindowPane.Between(before, next) : null;
                if (glass != null) glass.Smash();
                before = next;
            }
        }

        private static Vector3 Ground(Vector3 above) =>
            Physics.Raycast(above, Vector3.down, out RaycastHit hit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point : above;

        private static Vector3 At(Vector3 from, Vector3 to, float seconds, float share)
        {
            Vector3 place = Vector3.Lerp(from, to, share);
            place.y = Throwing.Height(share, from.y, to.y, seconds);
            return place;
        }

        private static float SecondsBetween(Vector3 from, Vector3 to) => Throwing.Seconds(new Vector2(to.x - from.x, to.z - from.z).magnitude);

        /// <summary>Draws the flight and the place in this frame.</summary>
        public void ShowAim(PlayerCharacter thrower, ItemConfig item, Vector3 aim)
        {
            Aim(thrower, aim, false, out Vector3 from, out Vector3 to);
            aimFrame = Time.frameCount;
            float seconds = SecondsBetween(from, to), radius = item.Throws == ThrowKind.Grenade ? BlastRadius : item.Throws == ThrowKind.Gas ? GasSize : FireSize;
            for (int i = 0; i < arc.positionCount; i++) arc.SetPosition(i, At(from, to, seconds, i / (arc.positionCount - 1f)));
            for (int i = 0; i < ring.positionCount; i++)
            {
                ring.SetPosition(i, to + Quaternion.Euler(0f, i * 360f / ring.positionCount, 0f) * Vector3.forward * radius + Vector3.up * 0.12f);
            }
        }

        // ---- Flying and landing ----

        private void Launch(PlayerCharacter thrower, ItemConfig item, Vector3 from, Vector3 to)
        {
            var body = new GameObject(item.name).transform;
            body.SetParent(transform, false);
            body.gameObject.AddComponent<MeshFilter>().sharedMesh = item.Model;
            body.gameObject.AddComponent<MeshRenderer>().sharedMaterial = held;
            body.position = from;
            body.gameObject.SetActive(false);
            flights.Add(new Flight
            {
                Kind = item.Throws, From = from, To = to, Seconds = SecondsBetween(from, to), Age = -Throwing.ReleaseSeconds, Thrower = thrower, Body = body,
                Spin = new Vector3(Random.Range(420f, 640f), Random.Range(-120f, 120f), 0f)
            });
        }

        private void Fly()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                bool wasFlying = flight.Age < flight.Seconds;
                flight.Age += Time.deltaTime;
                if (flight.Age < 0f) continue;
                flight.Body.gameObject.SetActive(!BuildingRoof.Hides(flight.Body.position));
                if (flight.Age < flight.Seconds)
                {
                    Vector3 place = At(flight.From, flight.To, flight.Seconds, flight.Age / flight.Seconds);
                    flight.Body.position = place;
                    flight.Body.Rotate(flight.Spin * Time.deltaTime, Space.Self);
                    // The rag burns.
                    if (flight.Kind == ThrowKind.Molotov) Flame(place, 0.3f, 0.35f, Vector3.up);
                    continue;
                }

                if (flight.Kind == ThrowKind.Grenade)
                {
                    if (wasFlying)
                    {
                        flight.Body.SetPositionAndRotation(flight.To + Vector3.up * 0.06f, Quaternion.Euler(0f, Random.Range(0f, 360f), 90f));
                        Broke?.Invoke(flight.To, flight.Kind);
                    }

                    if (flight.Age < FuseSeconds - Throwing.ReleaseSeconds) continue;
                    Explode(flight.To, flight.Thrower);
                }
                else
                {
                    Shatter(flight);
                }

                Destroy(flight.Body.gameObject);
                flights.RemoveAt(i);
            }
        }

        private void Shatter(Flight flight)
        {
            bool isGas = flight.Kind == ThrowKind.Gas;
            Patches.Add(new Patch { Place = flight.To, Size = isGas ? GasSize : FireSize, Seconds = isGas ? GasSeconds : FireSeconds, IsGas = isGas });
            Broke?.Invoke(flight.To, flight.Kind);
            if (!BuildingRoof.Hides(flight.To))
            {
                for (int i = 0; i < (isGas ? 0 : 40); i++)
                {
                    Vector3 way = Random.insideUnitSphere * 3.4f;
                    way.y = Mathf.Abs(way.y) * 0.9f;
                    Flame(flight.To + Vector3.up * 0.2f + way * 0.12f, Random.Range(0.6f, 1.2f), Random.Range(0.3f, 0.6f), way);
                }

                for (int i = 0; i < (isGas ? 26 : 0); i++)
                {
                    Vector3 way = Random.insideUnitSphere * 2.6f;
                    way.y = Mathf.Abs(way.y) * 0.4f;
                    Cloud(flight.To + Vector3.up * 0.4f, Random.Range(1.6f, 2.6f), Random.Range(1.6f, 2.6f), way, GasColor(0.34f));
                }
            }

            if (!session.IsReplica && flight.Thrower != null) flight.Thrower.MakeNoise(flight.To, isGas ? GasNoise : BottleNoise);
        }

        private void Explode(Vector3 ground, PlayerCharacter thrower)
        {
            Vector3 place = ground + Vector3.up * 0.4f;
            Exploded?.Invoke(place);
            TopDownCamera.Shake(place, 0.95f);
            flash.transform.position = place + Vector3.up * 1.6f;
            flash.intensity = 260f;
            if (!BuildingRoof.Hides(place)) ShowBlast(place);
            if (session.IsReplica) return;
            if (thrower != null) thrower.MakeNoise(place, BlastNoise);
            Strike(place);
        }

        /// <summary>An explosion that hurts nobody, and leaves a fire above everybody's heads for a while.</summary>
        public void StageBlast(Vector3 ground)
        {
            const float roof = 3.2f, seconds = 90f;
            Vector3 place = ground + Vector3.up * roof;
            Exploded?.Invoke(place);
            TopDownCamera.Shake(place, 1f);
            flash.transform.position = place + Vector3.up * 1.6f;
            flash.intensity = 400f;
            for (int i = 0; i < 3; i++) ShowBlast(place + new Vector3((i - 1) * 2.2f, 0f, i % 2));
            for (int i = 0; i < 3; i++) Patches.Add(new Patch { Place = place + new Vector3((i - 1) * 3.4f, 0f, -1.5f + i % 2 * 2f), Size = 1.5f, Seconds = seconds - i * 15f });
        }

        private void ShowBlast(Vector3 place)
        {
            for (int i = 0; i < 75; i++)
            {
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y);
                Flame(place + way * 0.4f, Random.Range(1.2f, 2.6f), Random.Range(0.18f, 0.5f), way * Random.Range(2f, 9f));
            }

            for (int i = 0; i < 90; i++)
            {
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) + 0.1f;
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = place, velocity = way * Random.Range(5f, 17f), startSize = Random.Range(0.05f, 0.12f), startLifetime = Random.Range(0.25f, 0.75f)
                }, 1);
            }

            for (int i = 0; i < 34; i++)
            {
                Vector3 way = Random.insideUnitSphere * 3f;
                way.y = Mathf.Abs(way.y) + 0.8f;
                float gray = Random.Range(0.1f, 0.2f);
                Cloud(place + way * 0.3f, Random.Range(1.6f, 3.2f), Random.Range(1.4f, 3.2f), way * 0.6f, new Color(gray, gray * 0.95f, gray * 0.9f, 0.6f));
            }
        }

        /// <summary>Hurts everything around that is not behind a wall. Only on the host.</summary>
        private void Strike(Vector3 place)
        {
            struck.Clear();
            int count = Physics.OverlapSphereNonAlloc(place, BlastRadius, Reached, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = Reached[i];
                // An earlier one in this loop may have destroyed or killed it.
                if (other == null || !other.enabled) continue;
                Vector3 middle = other.bounds.center;
                float share = Throwing.Falloff(Vector3.Distance(place, other.bounds.ClosestPoint(place)), BlastRadius);
                Vector3 away = middle - place;
                away.y = 0f;
                away.Normalize();
                if (other.TryGetComponent(out Structure structure))
                {
                    if (struck.Add(structure)) structures.Damage(structure, BlastDamage * share);
                    continue;
                }

                var car = other.GetComponentInParent<Vehicle>();
                if (car != null)
                {
                    if (struck.Add(car)) car.Blast(share);
                    continue;
                }

                var prop = other.GetComponentInParent<LooseProp>();
                if (prop != null)
                {
                    if (struck.Add(prop) && !prop.IsDown) LooseProp.Knock(prop.Number, away * (7f * share) + Vector3.up * 2f);
                    continue;
                }

                if (Physics.Linecast(place, middle, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var zombie = other.GetComponentInParent<ZombieController>();
                if (zombie != null)
                {
                    if (!struck.Add(zombie)) continue;
                    zombie.TakeHit(BlastDamage * share, Random.value < 0.5f ? HitZone.Leg : HitZone.Arm);
                    zombie.Stagger(away * (9f * share), 1.4f);
                    continue;
                }

                var target = other.GetComponentInParent<IDamageable>();
                if (target is Component victim && struck.Add(victim)) target.TakeDamage(BlastDamage * 0.6f * share);
            }
        }

        // ---- Burning ----

        private void Update()
        {
            flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, 900f * Time.deltaTime);
            flash.enabled = flash.intensity > 0f;
            Fly();
            for (int i = Patches.Count - 1; i >= 0; i--)
            {
                Patches[i].Age += Time.deltaTime * (Patches[i].IsGas || float.IsInfinity(Patches[i].Seconds) ? 1f : 1f + session.Weather.Rain);
                if (Patches[i].Age >= Patches[i].Seconds) Patches.RemoveAt(i);
            }

            if (!session.IsReplica) Bite();
            Vector3 viewer = session.Players[0].transform.position;
            foreach (Patch patch in Patches) Show(patch, viewer);
            foreach (ZombieController zombie in spawner.Spawned) if (zombie.IsBurning) ShowBurning(zombie.transform, viewer, zombie.Health.IsDead || zombie.Limbs.IsCrawling);
            foreach (PlayerCharacter player in session.Players) if (player.IsBurning) ShowBurning(player.transform, viewer, player.IsDown);
            PlaceLights(viewer);
        }

        private void LateUpdate() => arc.enabled = ring.enabled = aimFrame == Time.frameCount;

        /// <summary>Whoever stands in it burns or chokes, and whoever burns sets others on fire.</summary>
        private void Bite()
        {
            untilBite -= Time.deltaTime;
            if (untilBite > 0f) return;
            untilBite = SecondsBetweenBites;
            foreach (Patch patch in Patches)
            {
                foreach (ZombieController zombie in spawner.Spawned)
                {
                    if (zombie.Health.IsDead || !Touches(patch, zombie.transform.position)) continue;
                    if (patch.IsGas) zombie.Choke();
                    else zombie.Ignite();
                }

                foreach (PlayerCharacter player in session.Players)
                {
                    if (player.Health.IsDead || !Touches(patch, player.transform.position)) continue;
                    if (patch.IsGas) player.Choke();
                    else player.Ignite();
                }
            }

            foreach (ZombieController burning in spawner.Spawned)
            {
                if (!burning.IsBurning || burning.Health.IsDead) continue;
                foreach (ZombieController other in spawner.Spawned)
                {
                    if (other.IsBurning || other.Health.IsDead || Random.value > SpreadChance) continue;
                    if ((other.transform.position - burning.transform.position).sqrMagnitude < SpreadRange * SpreadRange) other.Ignite();
                }
            }
        }

        private static bool Touches(Patch patch, Vector3 feet)
        {
            // A cloud reaches further up than flames, and neither goes through a floor.
            float height = feet.y - patch.Place.y;
            if (height > (patch.IsGas ? 2f : 1.2f) || height < -1.6f) return false;
            float x = feet.x - patch.Place.x, z = feet.z - patch.Place.z, reach = patch.Size * (patch.IsGas ? 1f : 0.9f);
            if (x * x + z * z > reach * reach) return false;
            return !patch.IsGas || !Physics.Linecast(patch.Place + Vector3.up, feet + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>How much fire warms somebody there, from 0 to 1.</summary>
        public static float WarmthAt(Vector3 position) => Nearness(position, WarmRange);

        /// <summary>How loud fire is there, from 0 to 1.</summary>
        public static float LoudnessAt(Vector3 position)
        {
            float near = Nearness(position, AudibleRange);
            return near * near;
        }

        private static float Nearness(Vector3 position, float range)
        {
            float most = 0f;
            foreach (Patch patch in Patches)
            {
                if (patch.IsGas) continue;
                float distance = Mathf.Max(0f, Vector3.Distance(patch.Place, position) - patch.Size);
                most = Mathf.Max(most, (1f - distance / range) * patch.Strength);
            }

            return Mathf.Clamp01(most);
        }

        // ---- What it looks like ----

        private void Show(Patch patch, Vector3 viewer)
        {
            if ((patch.Place - viewer).sqrMagnitude > VisibleRange * VisibleRange || BuildingRoof.Hides(patch.Place)) return;
            float area = patch.Size * patch.Size, strength = patch.Strength;
            if (patch.IsGas)
            {
                patch.Smoke = Mathf.Min(patch.Smoke + 13f * strength * Time.deltaTime, 8f);
                for (; patch.Smoke >= 1f; patch.Smoke--)
                {
                    Vector2 aside = Random.insideUnitCircle * patch.Size * 0.85f;
                    Cloud(patch.Place + new Vector3(aside.x, Random.Range(0.3f, 1.3f), aside.y), Random.Range(1.8f, 3.2f), Random.Range(2f, 3.4f),
                        new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.18f), Random.Range(-0.3f, 0.3f)), GasColor(0.26f));
                }

                return;
            }

            // A slow frame must not make even more work for the next one.
            patch.Flames = Mathf.Min(patch.Flames + (18f + 19f * area) * strength * Time.deltaTime, 14f);
            patch.Smoke = Mathf.Min(patch.Smoke + (2f + area) * strength * Time.deltaTime, 3f);
            for (; patch.Flames >= 1f; patch.Flames--)
            {
                Vector2 aside = Random.insideUnitCircle * patch.Size * (0.45f + 0.55f * strength);
                // Higher in the middle.
                float tall = 1f - 0.55f * aside.magnitude / patch.Size;
                Tongue(patch.Place + new Vector3(aside.x, 0f, aside.y), Random.Range(0.95f, 1.6f) * Mathf.Lerp(0.6f, 1.2f, tall), Random.Range(0.6f, 1f) * (0.6f + 0.6f * tall), Wind * 0.5f);
                // A soft shine around them.
                if (Random.value < 0.3f) Flame(patch.Place + new Vector3(aside.x, 0.5f, aside.y), 1.7f, 0.9f, Vector3.up * 0.8f + Wind * 0.5f, 0.3f);
                if (Random.value > 0.95f)
                {
                    sparks.Emit(new ParticleSystem.EmitParams
                    {
                        position = patch.Place + new Vector3(aside.x, 0.5f, aside.y), velocity = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(3f, 5.5f), Random.Range(-0.8f, 0.8f)),
                        startSize = 0.05f, startLifetime = Random.Range(0.5f, 1.1f)
                    }, 1);
                }
            }

            for (; patch.Smoke >= 1f; patch.Smoke--)
            {
                Vector2 aside = Random.insideUnitCircle * patch.Size * 0.5f;
                Cloud(patch.Place + new Vector3(aside.x, 1.3f, aside.y), Random.Range(1.2f, 2f), Random.Range(1.8f, 3f), new Vector3(0f, Random.Range(1.2f, 2f), 0f) + Wind * 1.5f,
                    new Color(0.07f, 0.065f, 0.06f, 0.32f));
            }
        }

        private Vector3 Wind => new Vector3(0.9f, 0f, 0.35f) * (0.25f + 1.6f * session.Weather.Wind);

        /// <summary>Flames that run along a body, which leaves them behind.</summary>
        private void ShowBurning(Transform body, Vector3 viewer, bool isLow)
        {
            if ((body.position - viewer).sqrMagnitude > VisibleRange * VisibleRange || BuildingRoof.Hides(body.position + Vector3.up)) return;
            float due = 34f * Time.deltaTime;
            // The part that is left over is a chance.
            for (; due > 0f && Random.value < due; due--)
            {
                Vector3 place = isLow ? new Vector3(Random.Range(-0.3f, 0.3f), 0.25f, Random.Range(-0.7f, 0.7f)) : new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0.25f, 1.7f), Random.Range(-0.2f, 0.2f));
                Tongue(body.TransformPoint(place), Random.Range(0.5f, 0.85f), Random.Range(0.35f, 0.6f), Wind * 0.5f);
            }

            if (Random.value < 2.5f * Time.deltaTime) Cloud(body.position + Vector3.up * (isLow ? 0.8f : 2f), 0.9f, 1.8f, Vector3.up * 1.4f + Wind, new Color(0.07f, 0.065f, 0.06f, 0.3f));
        }

        private static Color GasColor(float alpha) => new Color(Random.Range(0.3f, 0.42f), Random.Range(0.5f, 0.62f), 0.16f, alpha);

        private void Flame(Vector3 place, float size, float seconds, Vector3 velocity, float alpha = 1f) => flames.Emit(new ParticleSystem.EmitParams
        {
            position = place, velocity = velocity, startSize = size, startLifetime = seconds, rotation = Random.Range(0f, 360f), startColor = new Color(1f, 1f, 1f, alpha)
        }, 1);

        /// <summary>One flame with a point, which burns from its foot upward and hardly leaves its place.</summary>
        private void Tongue(Vector3 foot, float height, float seconds, Vector3 velocity) => tongues.Emit(new ParticleSystem.EmitParams
        {
            position = foot + Vector3.up * (height * 0.42f), velocity = velocity + Vector3.up * Random.Range(0.35f, 0.8f),
            startSize3D = new Vector3(height * Random.Range(0.6f, 0.8f), height, 1f), startLifetime = seconds, rotation = Random.Range(-9f, 9f)
        }, 1);

        private void Cloud(Vector3 place, float size, float seconds, Vector3 velocity, Color color)
        {
            // It has no light of its own, and must not glow at night.
            Color ambient = RenderSettings.ambientLight * 1.6f;
            float bright = Mathf.Clamp(0.25f + (ambient.r + ambient.g + ambient.b) / 3f, 0.25f, 1f);
            clouds.Emit(new ParticleSystem.EmitParams
            {
                position = place, velocity = velocity, startSize = size, startLifetime = seconds, rotation = Random.Range(0f, 360f),
                startColor = new Color(color.r * bright, color.g * bright, color.b * bright, color.a)
            }, 1);
        }

        /// <summary>Only the nearest fires throw light, because every lamp costs time.</summary>
        private void PlaceLights(Vector3 viewer)
        {
            Array.Clear(lit, 0, lit.Length);
            foreach (Patch patch in Patches)
            {
                if (patch.IsGas || BuildingRoof.Hides(patch.Place)) continue;
                Patch moving = patch;
                float distance = (moving.Place - viewer).sqrMagnitude;
                if (distance > VisibleRange * VisibleRange) continue;
                for (int i = 0; i < lit.Length && moving != null; i++)
                {
                    if (lit[i] != null && (lit[i].Place - viewer).sqrMagnitude <= distance) continue;
                    (lit[i], moving) = (moving, lit[i]);
                    if (moving != null) distance = (moving.Place - viewer).sqrMagnitude;
                }
            }

            const float fadeSeconds = 0.5f;
            for (int i = 0; i < lights.Length; i++)
            {
                // A lamp stays at its fire. It goes out slowly before it moves to another one.
                bool isWanted = lamps[i].Fire != null && Array.IndexOf(lit, lamps[i].Fire) >= 0;
                lamps[i].Share = Mathf.MoveTowards(lamps[i].Share, isWanted ? 1f : 0f, Time.deltaTime / fadeSeconds);
                if (!isWanted && lamps[i].Share <= 0f) lamps[i].Fire = Array.Find(lit, one => one != null && !Array.Exists(lamps, lamp => lamp.Fire == one));
                Patch patch = lamps[i].Fire;
                lights[i].enabled = patch != null && lamps[i].Share > 0f;
                if (!lights[i].enabled) continue;
                lights[i].transform.position = patch.Place + Vector3.up * 1.3f;
                lights[i].range = 6f + patch.Size * 2.6f;
                // It breathes, and does not blink.
                lights[i].intensity = (9f + patch.Size * 7f) * patch.Strength * lamps[i].Share * (0.88f + 0.24f * Mathf.PerlinNoise(Time.time * 3f, patch.Place.x));
            }
        }

        // ---- Parts ----

        private Light CreateLight(string title, Color color, float range)
        {
            var lamp = new GameObject(title).AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = 0f;
            lamp.enabled = false;
            return lamp;
        }

        private LineRenderer CreateLine(string title, int points, bool isLoop)
        {
            var line = new GameObject(title).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = glow;
            line.positionCount = points;
            line.loop = isLoop;
            line.widthMultiplier = isLoop ? 0.09f : 0.07f;
            line.startColor = line.endColor = new Color(1f, 0.6f, 0.25f, 0.55f);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.enabled = false;
            return line;
        }

        private ParticleSystem CreateParticles(string title, Material material, Texture texture, int most, ParticleSystemRenderMode mode)
        {
            var system = new GameObject(title).AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            // Only what the methods above emit.
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            var look = system.GetComponent<ParticleSystemRenderer>();
            // The picture is in a material and not in a property block, because Unity frees what only a block
            // uses after a scene was loaded. Every cloud of smoke was a dark square then.
            var own = new Material(material);
            own.SetTexture(BaseMap, texture);
            made.Add(own);
            if (!made.Contains(texture)) made.Add(texture);
            look.sharedMaterial = own;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.renderMode = mode;
            look.velocityScale = 0.03f;
            look.lengthScale = 1f;
            // Near the camera it would fill the whole screen.
            look.maxParticleSize = 2f;
            return system;
        }

        /// <summary>What happens to one particle in its life.</summary>
        /// <param name="system">Whose particles.</param>
        /// <param name="colors">With the time of each, from 0 to 1.</param>
        /// <param name="alpha">When it is seen best.</param>
        /// <param name="appears">The part of its life in which it appears.</param>
        /// <param name="first">Size at the start.</param>
        /// <param name="last">Size at the end.</param>
        private static void Fade(ParticleSystem system, (Color Color, float Time)[] colors, float alpha, float appears, float first, float last)
        {
            var gradient = new Gradient();
            gradient.SetKeys(Array.ConvertAll(colors, key => new GradientColorKey(key.Color, key.Time)),
                new[] { new GradientAlphaKey(appears > 0f ? 0f : alpha, 0f), new GradientAlphaKey(alpha, Mathf.Max(0.01f, appears)), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, first, 1f, last));
        }

        private const int TongueTiles = 4;

        /// <summary>A flame in 16 pictures: it licks up, gets thinner and breaks apart.</summary>
        private static Texture2D CreateTongues()
        {
            const int size = 64, count = TongueTiles * TongueTiles, whole = size * TongueTiles;
            var pixels = new Color32[whole * whole];
            Color edge = new Color(1f, 0.52f, 0.2f), core = new Color(1f, 1f, 0.86f);
            for (int frame = 0; frame < count; frame++)
            {
                float age = frame / (count - 1f);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size;
                        float foot = Mathf.Clamp01(v / 0.16f), width = 0.6f * Mathf.Sqrt(foot) * Mathf.Pow(1f - v, 0.75f) * (1f - 0.35f * age);
                        // Waves that run up, and holes that come from above while it gets old.
                        float sway = 0.3f * v * Mathf.Sin(v * 5.5f - frame * 0.75f), noise = Mathf.PerlinNoise(u * 2.4f + 9f, v * 3.2f - frame * 0.3f + 20f);
                        float inside = width * (0.45f + 1.05f * noise) - Mathf.Abs(u - sway) - Mathf.Max(0f, age - 0.35f) * (0.25f + v) * (1f - noise) * 0.9f;
                        Color color = Color.Lerp(edge, core, Mathf.Clamp01(inside * 3.2f) * (1f - 0.5f * v));
                        color.a = Mathf.Clamp01(inside * 9f);
                        // The first picture is at the top left.
                        pixels[((TongueTiles - 1 - frame / TongueTiles) * size + y) * whole + frame % TongueTiles * size + x] = color;
                    }
                }
            }

            var texture = new Texture2D(whole, whole, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>White, and more transparent towards the edge.</summary>
        private static Texture2D CreateSoftDot()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float away = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f);
                    float soft = Mathf.Clamp01(1f - away);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * soft * soft * (3f - 2f * soft)));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}

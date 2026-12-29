using System;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Drops and stains when somebody is hurt. Like the sounds it only watches what can be seen on this
    /// computer, so the stains of host and guests differ a little.
    /// </summary>
    public sealed class Blood : MonoBehaviour
    {
        private const int StainCount = 360;
        private const int Corners = 11;
        private const float WoundHeight = 1.1f;
        private const int DropsPerHit = 26;
        private const int SpotsPerHit = 4;
        private const float SecondsBetweenDrips = 1.3f;
        private const float FlashIntensity = 60f;
        private const float FlashSeconds = 0.22f;

        /// <summary>Who stands further away did not bite.</summary>
        private const float BiteRange = 4f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>Smaller losses, such as hunger, do not bleed.</summary>
        private const float VisibleDamage = 1f;

        /// <summary>Above the pavement, which is a little higher than the solid ground.</summary>
        private const float Lift = 0.06f;

        [SerializeField] private GameSession session;
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private Material material;

        [Tooltip("Of the drops in the air. Brighter than the stains, to be seen at night.")]
        [SerializeField] private Color fresh = new Color(0.62f, 0.03f, 0.03f);

        private readonly Renderer[] stains = new Renderer[StainCount];

        /// <summary>What each stain is on, if that can be hidden.</summary>
        private readonly Renderer[] surfaces = new Renderer[StainCount];
        private ParticleSystem drops;
        private int nextStain;
        private Light flash;
        private float untilDrip;

        private void Awake()
        {
            drops = CreateDrops();
            for (int i = 0; i < stains.Length; i++) stains[i] = CreateStain();
            // Before the spawner's Start, which creates the first zombies.
            spawner.ZombieCreated += zombie =>
            {
                Watch(zombie.Health, zombie.transform, FindPlayer);
                zombie.LostPart += lost => Tear(zombie.transform, lost);
                if (zombie.BurstRange > 0f) zombie.Health.Died += () => Explode(zombie.transform.position, zombie.BurstRange);
            };
            flash = CreateFlash();
        }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players) Watch(player.Health, player.transform, FindBiter);
        }

        private void Update()
        {
            flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, FlashIntensity * Time.deltaTime / FlashSeconds);
            flash.enabled = flash.intensity > 0f;
            untilDrip -= Time.deltaTime;
            if (untilDrip > 0f) return;
            untilDrip = SecondsBetweenDrips;
            foreach (PlayerCharacter player in session.Players)
            {
                if (player.Health.IsDead || !player.IsBleeding) continue;
                Vector3 aside = Random.insideUnitSphere * 0.25f;
                AddStain(player.transform.position + Vector3.up * WoundHeight + aside, Vector3.down, Random.Range(0.05f, 0.12f));
            }
        }

        // Stains have no collider, so a hidden floor does not find them.
        private void LateUpdate()
        {
            for (int i = 0; i < stains.Length; i++)
            {
                if (!stains[i].enabled) continue;
                // A wall in front of the player is only a shadow.
                bool isWallHidden = surfaces[i] != null && surfaces[i].shadowCastingMode == ShadowCastingMode.ShadowsOnly;
                stains[i].forceRenderingOff = isWallHidden || BuildingRoof.Hides(stains[i].transform.position);
            }
        }

        // shortcut: the nearest player counts as the attacker, pass the attacker with the damage if that looks wrong in co-op.
        private Vector3? FindPlayer(Vector3 victim)
        {
            PlayerCharacter player = session.FindNearestLivingPlayer(victim, out _);
            return player == null ? (Vector3?)null : player.transform.position;
        }

        private Vector3? FindBiter(Vector3 victim)
        {
            Vector3? nearest = null;
            float distance = BiteRange;
            foreach (ZombieController zombie in spawner.Spawned)
            {
                float away = Vector3.Distance(zombie.transform.position, victim);
                if (zombie.Health.IsDead || away >= distance) continue;
                distance = away;
                nearest = zombie.transform.position;
            }

            return nearest;
        }

        private void Watch(Health health, Transform body, Func<Vector3, Vector3?> findAttacker)
        {
            int lastFrame = -1;
            health.Damaged += amount =>
            {
                // Many pellets can hit in one frame.
                if (amount < VisibleDamage || lastFrame == Time.frameCount) return;
                lastFrame = Time.frameCount;
                Vector3 wound = body.position + Vector3.up * WoundHeight;
                // Away from the attacker, or anywhere after a fall.
                Vector3 way = body.position - (findAttacker(body.position) ?? body.position + Random.onUnitSphere);
                way.y = 0f;
                way.Normalize();
                if (!BuildingRoof.Hides(wound)) Spray(wound, way);
                for (int i = 0; i < SpotsPerHit; i++)
                {
                    // Onto the ground behind the victim, or onto a wall there.
                    Vector3 flight = way * Random.Range(0.3f, 2f) + Random.insideUnitSphere * 0.4f + Vector3.down;
                    AddStain(wound, flight, Random.Range(0.06f, 0.2f));
                }
            };
            health.Died += () => AddStain(body.position + Vector3.up * WoundHeight, Vector3.down, Random.Range(0.6f, 0.85f));
        }

        private void Spray(Vector3 wound, Vector3 way)
        {
            for (int i = 0; i < DropsPerHit; i++)
            {
                drops.Emit(new ParticleSystem.EmitParams
                {
                    position = wound,
                    velocity = way * Random.Range(0.5f, 5f) + Random.insideUnitSphere * 1.6f + Vector3.up * 1.4f,
                    startSize = Random.Range(0.05f, 0.14f),
                    startLifetime = Random.Range(0.35f, 0.65f)
                }, 1);
            }
        }

        /// <summary>A swollen zombie bursts: a fountain, pieces of flesh, and everything around it is red.</summary>
        private void Explode(Vector3 place, float range)
        {
            Vector3 middle = place + Vector3.up * WoundHeight;
            TopDownCamera.Shake(middle, 0.55f);
            if (BuildingRoof.Hides(middle)) return;
            flash.transform.position = middle + Vector3.up;
            flash.intensity = FlashIntensity;
            for (int i = 0; i < 300; i++)
            {
                Vector3 way = Random.onUnitSphere;
                // Most of it flies up and comes down again.
                way.y = Mathf.Abs(way.y) * 1.3f;
                bool isPiece = i % 10 == 0;
                drops.Emit(new ParticleSystem.EmitParams
                {
                    position = middle + way * 0.3f,
                    velocity = way * (isPiece ? Random.Range(3f, 7f) : Random.Range(1.5f, 9f)),
                    startSize = isPiece ? Random.Range(0.2f, 0.36f) : Random.Range(0.05f, 0.17f),
                    startLifetime = isPiece ? Random.Range(0.8f, 1.15f) : Random.Range(0.4f, 0.95f)
                }, 1);
            }

            AddStain(middle, Vector3.down, 1.7f);
            for (int i = 0; i < 46; i++)
            {
                Vector3 flight = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * Random.Range(0.4f, range + 1f);
                // Every third one goes flat and finds a wall, if there is one.
                flight.y = i % 3 == 0 ? Random.Range(-0.3f, 0.2f) : -WoundHeight;
                AddStain(middle, flight, Random.Range(0.12f, 0.6f));
            }
        }

        /// <summary>A head bursts, and an arm or leg comes off.</summary>
        private void Tear(Transform body, LostParts lost)
        {
            bool isHead = (lost & LostParts.Head) != 0;
            Vector3 place = body.position + Vector3.up * (isHead ? 1.65f : (lost & (LostParts.LeftArm | LostParts.RightArm)) != 0 ? 1.35f : 0.8f) * body.localScale.y;
            if (BuildingRoof.Hides(place)) return;
            int count = isHead ? 120 : 45;
            for (int i = 0; i < count; i++)
            {
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) + 0.2f;
                // Pieces of the skull.
                bool isPiece = isHead && i % 12 == 0;
                drops.Emit(new ParticleSystem.EmitParams
                {
                    position = place + way * 0.08f, velocity = way * Random.Range(1f, isHead ? 5.5f : 3.5f),
                    startSize = isPiece ? Random.Range(0.1f, 0.18f) : Random.Range(0.04f, 0.12f), startLifetime = Random.Range(0.35f, 0.85f)
                }, 1);
            }

            for (int i = 0; i < (isHead ? 12 : 5); i++)
            {
                AddStain(place, Random.insideUnitSphere * 1.5f + Vector3.down * 1.4f, Random.Range(0.08f, 0.35f));
            }
        }

        private Light CreateFlash()
        {
            var light = new GameObject("Burst Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.3f);
            light.range = 11f;
            light.intensity = 0f;
            return light;
        }

        private void AddStain(Vector3 from, Vector3 flight, float radius)
        {
            if (!Physics.Raycast(from, flight, out RaycastHit ground, 4f, Physics.DefaultRaycastLayers & ~(1 << LooseProp.DebrisLayer),
                    QueryTriggerInteraction.Ignore)) return;
            // Doors and cabinets move and what players built can go. The stain would stay in the air.
            if (ground.collider.GetComponentInParent<Structure>() != null
                || ground.collider.GetComponentInParent<LootContainer>() != null) return;

            Renderer stain = stains[nextStain];
            surfaces[nextStain] = ground.collider.GetComponentInChildren<Renderer>();
            nextStain = (nextStain + 1) % stains.Length;
            stain.enabled = true;
            stain.transform.SetPositionAndRotation(ground.point + ground.normal * Lift,
                Quaternion.FromToRotation(Vector3.up, ground.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            stain.transform.localScale = new Vector3(radius, 1f, radius);
        }

        private ParticleSystem CreateDrops()
        {
            var system = new GameObject("Drops").AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
            main.maxParticles = 1600;
            // Only what Spray emits.
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            var look = system.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            // Streaks along the flight.
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.05f;
            look.lengthScale = 1f;
            var color = new MaterialPropertyBlock();
            color.SetColor(BaseColor, fresh);
            look.SetPropertyBlock(color);
            return system;
        }

        /// <summary>A flat blot, 1 metre from the middle to its furthest corner.</summary>
        private Renderer CreateStain()
        {
            var corners = new Vector3[Corners + 1];
            var normals = new Vector3[Corners + 1];
            var triangles = new int[Corners * 3];
            normals[0] = Vector3.up;
            for (int i = 0; i < Corners; i++)
            {
                corners[i + 1] = Quaternion.Euler(0f, i * 360f / Corners, 0f) * Vector3.forward * Random.Range(0.5f, 1f);
                normals[i + 1] = Vector3.up;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % Corners + 1;
            }

            var stain = new GameObject("Stain");
            stain.transform.SetParent(transform, false);
            stain.AddComponent<MeshFilter>().mesh = new Mesh { vertices = corners, normals = normals, triangles = triangles };
            var look = stain.AddComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.enabled = false;
            return look;
        }
    }
}

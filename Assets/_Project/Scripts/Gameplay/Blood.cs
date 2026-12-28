using ProjectZ.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Drops and stains when somebody is hurt. Like the sounds it only watches what can be seen on this
    /// computer, so the stains of host and guests differ a little.
    /// </summary>
    public sealed class Blood : MonoBehaviour
    {
        private const int StainCount = 60;
        private const int Corners = 11;
        private const float WoundHeight = 1.1f;
        private const float DropSpeed = 2.2f;

        /// <summary>Smaller losses, such as hunger, do not bleed.</summary>
        private const float VisibleDamage = 1f;

        /// <summary>Above the pavement, which is a little higher than the solid ground.</summary>
        private const float Lift = 0.06f;

        [SerializeField] private GameSession session;
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private Material material;

        private readonly Renderer[] stains = new Renderer[StainCount];
        private ParticleSystem drops;
        private int nextStain;

        private void Awake()
        {
            drops = CreateDrops();
            for (int i = 0; i < stains.Length; i++) stains[i] = CreateStain();
            // Before the spawner's Start, which creates the first zombies.
            spawner.ZombieCreated += zombie => Watch(zombie.Health, zombie.transform);
        }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players) Watch(player.Health, player.transform);
        }

        // Stains have no collider, so a hidden floor does not find them.
        private void LateUpdate()
        {
            foreach (Renderer stain in stains)
            {
                if (stain.enabled) stain.forceRenderingOff = BuildingRoof.Hides(stain.transform.position);
            }
        }

        private void Watch(Health health, Transform body)
        {
            int lastFrame = -1;
            health.Damaged += amount =>
            {
                // Many pellets can hit in one frame.
                if (amount < VisibleDamage || lastFrame == Time.frameCount) return;
                lastFrame = Time.frameCount;
                Vector3 wound = body.position + Vector3.up * WoundHeight;
                if (!BuildingRoof.Hides(wound)) Spray(wound);
                AddStain(wound + Random.insideUnitSphere * 0.5f, Random.Range(0.12f, 0.3f));
            };
            health.Died += () => AddStain(body.position + Vector3.up * WoundHeight, Random.Range(0.6f, 0.85f));
        }

        private void Spray(Vector3 wound)
        {
            for (int i = 0; i < 9; i++)
            {
                drops.Emit(new ParticleSystem.EmitParams
                {
                    position = wound,
                    velocity = Random.insideUnitSphere * DropSpeed + Vector3.up,
                    startSize = Random.Range(0.04f, 0.09f),
                    startLifetime = Random.Range(0.3f, 0.55f)
                }, 1);
            }
        }

        private void AddStain(Vector3 above, float radius)
        {
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit ground, 4f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return;
            // What players built can be taken away, and the stain would stay in the air.
            if (ground.collider.GetComponentInParent<Structure>() != null) return;

            Renderer stain = stains[nextStain];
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
            main.maxParticles = 300;
            // Only what Spray emits.
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            var look = system.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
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

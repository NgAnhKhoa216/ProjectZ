using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Rain and fog around the player at this computer. The fog is two flat layers that turn against each
    /// other, with a hole where the player is, because the view is always from above.
    /// </summary>
    public sealed class WeatherView : MonoBehaviour
    {
        private const float DropsPerSquareMetre = 2f;
        private const int MaxDropsPerSecond = 3600;
        private const float RainHeight = 13f;
        private const float FogSize = 90f;
        private const float FountainSeconds = 45f;
        private const int FogPixels = 128;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly Vector3 Fall = new Vector3(1.6f, -17f, 0.8f);

        [SerializeField] private GameSession session;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Material rainMaterial;
        [SerializeField] private Material fogMaterial;

        [SerializeField, Range(0f, 1f)] private float fogDensity = 0.62f;

        private readonly Renderer[] layers = new Renderer[2];
        private MaterialPropertyBlock block;
        private ParticleSystem rain;
        private ParticleSystemRenderer rainLook;
        private ParticleSystem snow;
        private ParticleSystemRenderer snowLook;
        private float flakesDue;
        private TownView town;
        private GrassField grass;
        private ParticleSystem water;
        private ParticleSystemRenderer waterLook;
        private readonly List<(Vector3 Place, float Until)> fountains = new List<(Vector3, float)>();
        private Texture2D fogTexture;
        private float dropsDue;
        private float indoors;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            rain = CreateDrops("Rain", 0f, out rainLook);
            water = CreateDrops("Water", 1f, out waterLook);
            snow = CreateDrops("Snow", 0f, out snowLook);
            snowLook.renderMode = ParticleSystemRenderMode.Billboard;
            fogTexture = PaintFog();
            for (int i = 0; i < layers.Length; i++) layers[i] = CreateLayer();
        }

        // The small arena has neither.
        private void Start()
        {
            town = ArenaNavMesh.World.GetComponent<TownView>();
            GameObject field = GameObject.Find("Grass");
            if (field != null) grass = field.GetComponent<GrassField>();
        }

        private void OnEnable() => LooseProp.Knocked += OnKnocked;

        private void OnDisable() => LooseProp.Knocked -= OnKnocked;

        private void OnDestroy() => Destroy(fogTexture);

        private void OnKnocked(LooseProp prop, Vector3 velocity)
        {
            if (prop.name == "Hydrant") fountains.Add((prop.transform.position, Time.time + FountainSeconds));
        }

        /// <summary>Water shoots out of the ground where a hydrant was.</summary>
        private void Spray()
        {
            fountains.RemoveAll(fountain => Time.time > fountain.Until);
            foreach ((Vector3 place, float until) in fountains)
            {
                float power = Mathf.Clamp01((until - Time.time) / 4f);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 aside = Random.insideUnitCircle * 1.6f;
                    water.Emit(new ParticleSystem.EmitParams
                    {
                        position = new Vector3(place.x, TownView.GroundAt(place.x, place.z) + 0.1f, place.z), velocity = new Vector3(aside.x, Random.Range(8f, 11f) * power, aside.y),
                        startSize = Random.Range(0.05f, 0.11f), startLifetime = 2.1f * power
                    }, 1);
                }
            }
        }

        // After the camera and the roofs.
        private void LateUpdate()
        {
            Vector3 player = session.Players[0].transform.position;
            Color ambient = RenderSettings.ambientLight;
            bool isInside = BuildingRoof.AreaAround(player) > 0f;
            indoors = Mathf.MoveTowards(indoors, isInside ? 1f : 0f, Time.deltaTime * 1.5f);
            DropRain(player, ambient);
            DropSnow(player, ambient);
            if (town != null) town.ShowSnow(session.Weather.SnowCover);
            if (grass != null) grass.SnowCover = session.Weather.SnowCover;
            Spray();
            ShowFog(player, ambient);
        }

        private void DropRain(Vector3 player, Color ambient)
        {
            float radius = viewCamera.orthographicSize * 2.1f;
            float perSecond = Mathf.Min(MaxDropsPerSecond, DropsPerSquareMetre * Mathf.PI * radius * radius);
            // A slow frame must not make even more work for the next one.
            dropsDue = Mathf.Min(dropsDue + perSecond * session.Weather.Rain * Time.deltaTime, 120f);
            if (session.Weather.Rain <= 0f) dropsDue = 0f;

            for (; dropsDue >= 1f; dropsDue--)
            {
                Vector2 aside = Random.insideUnitCircle * radius;
                var ground = new Vector3(player.x + aside.x, 0f, player.z + aside.y);
                // A roof that is hidden still keeps the rain off.
                if (!BuildingRoof.IsOpenToSky(ground, out ground.y)) continue;
                ground.y = Mathf.Max(ground.y, TownView.GroundAt(ground.x, ground.z));
                float seconds = (player.y + RainHeight - ground.y) / -Fall.y;
                if (seconds <= 0f) continue;
                rain.Emit(new ParticleSystem.EmitParams
                {
                    position = ground - Fall * seconds, velocity = Fall, startSize = 0.022f, startLifetime = seconds
                }, 1);
                // Not of the same drop, which nobody can tell.
                rain.Emit(new ParticleSystem.EmitParams
                {
                    position = ground + Vector3.up * 0.05f, velocity = Vector3.up * 1.5f, startSize = 0.045f, startLifetime = 0.09f
                }, 1);
            }

            Color color = ambient * 1.5f + new Color(0.08f, 0.1f, 0.13f);
            color.a = 0.5f;
            block.Clear();
            block.SetColor(BaseColor, color);
            rainLook.SetPropertyBlock(block);
            waterLook.SetPropertyBlock(block);
        }

        /// <summary>Flakes that sink slowly, or fly past in a blizzard.</summary>
        private void DropSnow(Vector3 player, Color ambient)
        {
            const float height = 8f, mostPerSecond = 1500f;
            float falling = session.Weather.Snowfall, wind = session.Weather.Wind;
            Vector3 way = Vector3.Lerp(new Vector3(0.5f, -1.7f, 0.2f), new Vector3(9f, -4.2f, 3.5f), wind);
            float seconds = height / -way.y, radius = viewCamera.orthographicSize * 2.1f;
            // As many as there is room for while they are in the air.
            float perSecond = Mathf.Min(mostPerSecond, 4600f / seconds) * falling;
            flakesDue = falling <= 0f ? 0f : Mathf.Min(flakesDue + perSecond * Time.deltaTime, 90f);
            for (; flakesDue >= 1f; flakesDue--)
            {
                Vector2 aside = Random.insideUnitCircle * radius;
                var ground = new Vector3(player.x + aside.x, 0f, player.z + aside.y);
                if (!BuildingRoof.IsOpenToSky(ground, out ground.y)) continue;
                ground.y = Mathf.Max(ground.y, TownView.GroundAt(ground.x, ground.z));
                float life = (player.y + height - ground.y) / -way.y;
                if (life <= 0f) continue;
                Vector3 own = way + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.3f, 0.3f), Random.Range(-0.4f, 0.4f));
                snow.Emit(new ParticleSystem.EmitParams { position = ground - own * life, velocity = own, startSize = Random.Range(0.035f, 0.085f), startLifetime = life }, 1);
            }

            Color color = ambient * 1.7f + new Color(0.2f, 0.21f, 0.23f);
            color.a = 0.9f;
            block.Clear();
            block.SetColor(BaseColor, color);
            snowLook.SetPropertyBlock(block);
        }

        private void ShowFog(Vector3 player, Color ambient)
        {
            // In a blizzard nobody sees far either.
            float density = Mathf.Max(session.Weather.Fog, session.Weather.Wind) * fogDensity * Mathf.Lerp(1f, 0.35f, indoors);
            Color color = ambient * 1.35f + new Color(0.03f, 0.032f, 0.036f) * (1f + 3f * session.Weather.Wind);
            color.a = density;
            Vector3 toCamera = -viewCamera.transform.forward;
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].enabled = density > 0.01f;
                if (!layers[i].enabled) continue;
                float height = 1.4f + i * 2f;
                // On the line to the camera, so that the hole is seen around the player.
                layers[i].transform.SetPositionAndRotation(player + toCamera * (height / toCamera.y),
                    Quaternion.Euler(0f, (i == 0 ? 1.1f : -0.8f) * Time.time, 0f));
                block.Clear();
                block.SetColor(BaseColor, color);
                block.SetTexture(BaseMap, fogTexture);
                layers[i].SetPropertyBlock(block);
            }
        }

        private ParticleSystem CreateDrops(string title, float gravity, out ParticleSystemRenderer look)
        {
            var system = new GameObject(title).AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = 5000;
            // Only what the methods above emit.
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            look = system.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = rainMaterial;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.035f;
            look.lengthScale = 1f;
            return system;
        }

        private Renderer CreateLayer()
        {
            const float half = FogSize / 2f;
            var layer = new GameObject("Fog");
            layer.transform.SetParent(transform, false);
            layer.AddComponent<MeshFilter>().mesh = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half)
                },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            var look = layer.AddComponent<MeshRenderer>();
            look.sharedMaterial = fogMaterial;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.enabled = false;
            return look;
        }

        /// <summary>White clouds, and nearly nothing in the middle.</summary>
        private static Texture2D PaintFog()
        {
            const float clearRadius = 4f;
            const float thickRadius = 13f;
            var pixels = new Color32[FogPixels * FogPixels];
            for (int y = 0; y < FogPixels; y++)
            {
                for (int x = 0; x < FogPixels; x++)
                {
                    float metres = new Vector2(x - FogPixels / 2f, y - FogPixels / 2f).magnitude * FogSize / FogPixels;
                    float cloud = 0.65f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f) + 0.35f * Mathf.PerlinNoise(x * 0.23f + 40f, y * 0.23f);
                    float share = Mathf.SmoothStep(0.12f, 1f, (metres - clearRadius) / (thickRadius - clearRadius));
                    byte alpha = (byte)(255f * Mathf.Clamp01(share * (0.55f + 0.7f * cloud)));
                    pixels[y * FogPixels + x] = new Color32(255, 255, 255, alpha);
                }
            }

            var texture = new Texture2D(FogPixels, FogPixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}

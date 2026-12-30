using ProjectZ.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>Blends the scene's light, ambient and fog between night and day.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class DayNightLighting : MonoBehaviour
    {
        private const float DayReflection = 0.5f;

        [SerializeField] private GameSession session;
        [SerializeField] private Camera viewCamera;

        private const float SecondsToGetUsed = 0.7f;
        private static readonly Color Flash = new Color(0.75f, 0.85f, 1f);

        private Light sun;
        private float indoors;

        private void Awake() => sun = GetComponent<Light>();

        /// <summary>
        /// The same light from everywhere hides every edge in the shade, so it is stronger from above and a
        /// little stronger from the west than from the south, which are the sides that the camera sees.
        /// </summary>
        private static void LightFromAbove(Color ambient)
        {
            const float everywhere = 0.7f, above = 0.57f;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(ambient.linear * everywhere);
            probe.AddDirectionalLight(new Vector3(-0.5f, 0.9f, 0.12f).normalized, ambient.linear, above);
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientProbe = probe;
        }

        private void LateUpdate()
        {
            DayConfig.Look look = DayConfig.Look.Lerp(
                session.DayConfig.Night, session.DayConfig.Day, session.Clock.Daylight);
            Weather weather = session.Weather;
            float clouds = weather.Clouds;
            float flash = weather.Flash;
            sun.color = Color.Lerp(look.light, Color.Lerp(look.light, Flash, 0.6f) * 0.9f, clouds);
            sun.intensity = look.intensity * Mathf.Lerp(1f, 0.4f, clouds);
            // Thick clouds make soft light from everywhere, but a roof still keeps it out.
            sun.shadowStrength = Mathf.Lerp(1f, 0.35f, clouds * (1f - indoors));
            look.ambient = look.ambient * Mathf.Lerp(1f, 0.85f, clouds) + Flash * (flash * 0.55f);
            look.fog = Color.Lerp(look.fog, look.ambient, weather.Fog);
            // The first player is always the one at this computer.
            bool isInside = BuildingRoof.AreaAround(session.Players[0].transform.position) > 0f;
            indoors = Mathf.MoveTowards(indoors, isInside ? 1f : 0f, Time.deltaTime / SecondsToGetUsed);
            Color inside = look.ambient * session.DayConfig.IndoorFactor + session.DayConfig.IndoorLight;
            Color ambient = Color.Lerp(look.ambient, inside, indoors);
            // Others read the colour from here.
            RenderSettings.ambientLight = ambient;
            LightFromAbove(ambient);
            // Windows reflect a sky that is always bright, so at night they would seem to be lit.
            RenderSettings.reflectionIntensity = DayReflection * session.Clock.Daylight * Mathf.Lerp(1f, 0.6f, clouds);
            RenderSettings.fogColor = look.fog;
            viewCamera.backgroundColor = look.fog;
        }
    }
}

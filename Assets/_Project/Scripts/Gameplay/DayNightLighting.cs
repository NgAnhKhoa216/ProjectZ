using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Blends the scene's light, ambient and fog between night and day.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class DayNightLighting : MonoBehaviour
    {
        private const float DayReflection = 0.5f;

        [SerializeField] private GameSession session;
        [SerializeField] private Camera viewCamera;

        private Light sun;

        private void Awake() => sun = GetComponent<Light>();

        private void LateUpdate()
        {
            DayConfig.Look look = DayConfig.Look.Lerp(
                session.DayConfig.Night, session.DayConfig.Day, session.Clock.Daylight);
            sun.color = look.light;
            sun.intensity = look.intensity;
            RenderSettings.ambientLight = look.ambient;
            // Windows reflect a sky that is always bright, so at night they would seem to be lit.
            RenderSettings.reflectionIntensity = DayReflection * session.Clock.Daylight;
            RenderSettings.fogColor = look.fog;
            viewCamera.backgroundColor = look.fog;
        }
    }
}

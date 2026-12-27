using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Blends the scene's light, ambient and fog between night and day.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class DayNightLighting : MonoBehaviour
    {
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
            RenderSettings.fogColor = look.fog;
            viewCamera.backgroundColor = look.fog;
        }
    }
}

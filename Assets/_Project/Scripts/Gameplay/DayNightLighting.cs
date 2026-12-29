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

        private const float SecondsToGetUsed = 0.7f;

        private Light sun;
        private float indoors;

        private void Awake() => sun = GetComponent<Light>();

        private void LateUpdate()
        {
            DayConfig.Look look = DayConfig.Look.Lerp(
                session.DayConfig.Night, session.DayConfig.Day, session.Clock.Daylight);
            sun.color = look.light;
            sun.intensity = look.intensity;
            // The first player is always the one at this computer.
            bool isInside = BuildingRoof.AreaAround(session.Players[0].transform.position) > 0f;
            indoors = Mathf.MoveTowards(indoors, isInside ? 1f : 0f, Time.deltaTime / SecondsToGetUsed);
            Color inside = look.ambient * session.DayConfig.IndoorFactor + session.DayConfig.IndoorLight;
            RenderSettings.ambientLight = Color.Lerp(look.ambient, inside, indoors);
            // Windows reflect a sky that is always bright, so at night they would seem to be lit.
            RenderSettings.reflectionIntensity = DayReflection * session.Clock.Daylight;
            RenderSettings.fogColor = look.fog;
            viewCamera.backgroundColor = look.fog;
        }
    }
}

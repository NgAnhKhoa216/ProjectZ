using System;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Length and look of a day.</summary>
    [CreateAssetMenu(menuName = "Project Z/Day Config")]
    public sealed class DayConfig : ScriptableObject
    {
        [Serializable]
        public struct Look
        {
            public Color light;
            [Min(0f)] public float intensity;
            public Color ambient;
            public Color fog;

            public static Look Lerp(in Look a, in Look b, float t) => new Look
            {
                light = Color.Lerp(a.light, b.light, t),
                intensity = Mathf.Lerp(a.intensity, b.intensity, t),
                ambient = Color.Lerp(a.ambient, b.ambient, t),
                fog = Color.Lerp(a.fog, b.fog, t)
            };
        }

        [SerializeField, Min(1f)] private float secondsPerDay = 2400f;
        [SerializeField, Range(0f, 23.9f)] private float startHour = 9f;
        [SerializeField, Range(0f, 12f)] private float sunrise = 6f;
        [SerializeField, Range(12.1f, 24f)] private float sunset = 20f;
        [SerializeField, Range(0.1f, 6f)] private float twilightHours = 2f;

        [field: SerializeField] public Look Day { get; private set; } = new Look
        {
            light = new Color(1f, 0.93f, 0.8f),
            intensity = 1.2f,
            ambient = new Color(0.4f, 0.42f, 0.45f),
            fog = new Color(0.45f, 0.46f, 0.47f)
        };

        [field: SerializeField] public Look Night { get; private set; } = new Look
        {
            light = new Color(0.6f, 0.7f, 1f),
            intensity = 0.25f,
            ambient = new Color(0.07f, 0.08f, 0.12f),
            fog = new Color(0.02f, 0.025f, 0.04f)
        };

        /// <summary>
        /// Light from all sides in a building: a factor, and something on top, like eyes that get used to
        /// the dark.
        /// </summary>
        [field: SerializeField, Min(0f)] public float IndoorFactor { get; private set; } = 1.4f;
        [field: SerializeField] public Color IndoorLight { get; private set; } = new Color(0.14f, 0.145f, 0.16f);

        [field: SerializeField] public WeatherTuning Weather { get; private set; } = new WeatherTuning();

        public float StartHour => startHour;

        public DayClock CreateClock() => new DayClock(secondsPerDay, startHour, sunrise, sunset, twilightHours);
    }
}

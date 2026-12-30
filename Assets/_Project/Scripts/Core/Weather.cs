using System;

namespace ProjectZ.Core
{
    /// <summary>Only add at the end: the number is used in messages and saved games.</summary>
    public enum WeatherKind : byte
    {
        Clear,
        Cloudy,
        Rain,
        Storm,
        Fog,
        Heat,
        Snow,
        Blizzard
    }

    /// <summary>Tunable numbers of the weather. Temperatures are in degrees Celsius.</summary>
    [Serializable]
    public sealed class WeatherTuning
    {
        /// <summary>Real seconds that one kind of weather lasts. A day has 2400.</summary>
        public float minSeconds = 200f;
        public float maxSeconds = 420f;

        /// <summary>From one kind of weather to the next.</summary>
        public float changeSeconds = 25f;

        /// <summary>In clear weather, at 3 and at 15 o'clock.</summary>
        public float coldestHour = 5f;
        public float warmestHour = 21f;
        public float rainOffset = -5f;
        public float stormOffset = -7f;
        public float fogOffset = -4f;
        public float heatOffset = 16f;
        public float snowOffset = -10f;
        public float blizzardOffset = -15f;

        /// <summary>Until the ground is white, and until all of it has melted.</summary>
        public float secondsToCover = 150f;
        public float secondsToMelt = 320f;

        /// <summary>The snow is this deep after a normal snowfall. Only a blizzard makes more.</summary>
        public float snowfallCover = 0.6f;

        /// <summary>A part of the normal speed on foot in the deepest snow, and against the wind of a blizzard.</summary>
        public float walkInSnow = 0.6f;
        public float walkInBlizzard = 0.75f;

        public float minSecondsBetweenStrikes = 7f;
        public float maxSecondsBetweenStrikes = 20f;

        /// <summary>How far noise carries in heavy rain and during thunder, compared with normal.</summary>
        public float hearingInRain = 0.55f;
        public float hearingInThunder = 0.25f;

        /// <summary>How far zombies see in fog and in heavy rain, compared with normal.</summary>
        public float sightInFog = 0.5f;
        public float sightInRain = 0.8f;
        public float sightInBlizzard = 0.45f;
        public float hearingInBlizzard = 0.4f;
    }

    /// <summary>
    /// The weather of the whole town. The host decides what comes next. The changes in between are the same
    /// everywhere, because they only depend on the kind.
    /// </summary>
    public sealed class Weather
    {
        /// <summary>Between a lightning and its thunder, and how long the thunder covers other noise.</summary>
        public const float ThunderDelay = 1.2f;
        private const float ThunderSeconds = 3.5f;
        private const float FlashSeconds = 0.5f;

        // Something more than once is more likely.
        private static readonly WeatherKind[][] Next =
        {
            new[] { WeatherKind.Cloudy, WeatherKind.Cloudy, WeatherKind.Fog, WeatherKind.Heat, WeatherKind.Heat },
            new[] { WeatherKind.Clear, WeatherKind.Rain, WeatherKind.Rain, WeatherKind.Storm, WeatherKind.Fog, WeatherKind.Heat, WeatherKind.Snow, WeatherKind.Snow },
            new[] { WeatherKind.Cloudy, WeatherKind.Storm, WeatherKind.Clear },
            new[] { WeatherKind.Rain, WeatherKind.Cloudy },
            new[] { WeatherKind.Clear, WeatherKind.Cloudy },
            new[] { WeatherKind.Clear, WeatherKind.Storm },
            new[] { WeatherKind.Snow, WeatherKind.Blizzard, WeatherKind.Blizzard, WeatherKind.Cloudy, WeatherKind.Clear },
            new[] { WeatherKind.Snow, WeatherKind.Snow, WeatherKind.Cloudy }
        };

        private readonly WeatherTuning tuning;
        private float offset;
        private float untilStrike;
        private float sinceStrike = float.PositiveInfinity;

        public Weather(WeatherTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            SecondsLeft = tuning.minSeconds;
        }

        public WeatherKind Kind { get; private set; }
        public float SecondsLeft { get; private set; }

        /// <summary>All of these go from 0 to 1.</summary>
        public float Rain { get; private set; }
        public float Clouds { get; private set; }
        public float Fog { get; private set; }

        /// <summary>What falls now. 1 is a blizzard.</summary>
        public float Snowfall { get; private set; }

        /// <summary>What lies on the ground.</summary>
        public float SnowCover { get; private set; }

        /// <summary>How fast anybody gets on, compared with a dry day.</summary>
        public float WalkFactor => Mix(1f, tuning.walkInSnow, SnowCover) * Mix(1f, tuning.walkInBlizzard, Wind);

        /// <summary>From 0 to 1, only in a blizzard.</summary>
        public float Wind => Math.Max(0f, Snowfall - 0.5f) * 2f;

        /// <summary>Goes up with every lightning.</summary>
        public byte Strikes { get; private set; }

        /// <summary>From 1 to 0 after a lightning. It flickers once.</summary>
        public float Flash => sinceStrike >= FlashSeconds || (sinceStrike > 0.1f && sinceStrike < 0.17f)
            ? 0f : 1f - sinceStrike / FlashSeconds;

        private bool IsThundering => sinceStrike >= ThunderDelay && sinceStrike < ThunderDelay + ThunderSeconds;

        /// <summary>How far zombies hear, compared with normal.</summary>
        public float HearingFactor => Math.Min(Math.Min(Mix(1f, tuning.hearingInRain, Rain), Mix(1f, tuning.hearingInBlizzard, Wind)), IsThundering ? tuning.hearingInThunder : 1f);

        /// <summary>How far zombies see, compared with normal.</summary>
        public float SightFactor => Mix(1f, tuning.sightInFog, Fog) * Mix(1f, tuning.sightInRain, Rain) * Mix(1f, tuning.sightInBlizzard, Wind);

        /// <summary>Outdoors, in degrees Celsius.</summary>
        public float Temperature(float hour)
        {
            double share = 0.5 + 0.5 * Math.Cos((hour - 15f) / 24f * 2.0 * Math.PI);
            float degrees = Mix(tuning.coldestHour, tuning.warmestHour, (float)share) + offset;
            // It would be rain otherwise.
            return Snowfall > 0.2f ? Math.Min(degrees, 0f) : degrees;
        }

        /// <summary>Lets time pass.</summary>
        /// <param name="deltaTime">Seconds. Lightning takes no notice of the time factor.</param>
        /// <param name="timeFactor">How much faster the weather changes while everybody sleeps.</param>
        /// <param name="hour">From 0 to 24.</param>
        /// <param name="roll">Returns a random number from 0 to 1. Null for a guest, who decides nothing.</param>
        public void Tick(float deltaTime, float timeFactor, float hour, Func<float> roll)
        {
            float passed = deltaTime * timeFactor;
            if (roll != null)
            {
                SecondsLeft -= passed;
                bool isHeatOver = Kind == WeatherKind.Heat && (hour < 8f || hour >= 19f);
                if (SecondsLeft <= 0f || isHeatOver) Change(hour, roll);
            }

            float step = passed / tuning.changeSeconds;
            Rain = Approach(Rain, Kind == WeatherKind.Storm ? 1f : Kind == WeatherKind.Rain ? 0.55f : 0f, step);
            Fog = Approach(Fog, Kind == WeatherKind.Fog ? 1f : 0f, step);
            Snowfall = Approach(Snowfall, Kind == WeatherKind.Blizzard ? 1f : Kind == WeatherKind.Snow ? 0.5f : 0f, step);
            if (Snowfall > 0.2f) SnowCover = Math.Max(SnowCover, Approach(SnowCover, Wind > 0.3f ? 1f : tuning.snowfallCover, passed / tuning.secondsToCover * (1f + Wind)));
            else SnowCover = Approach(SnowCover, 0f, passed / tuning.secondsToMelt * (1f + 2f * Rain));
            Clouds = Approach(Clouds, Kind == WeatherKind.Clear || Kind == WeatherKind.Heat ? 0f : Kind == WeatherKind.Storm || Kind == WeatherKind.Blizzard ? 1f : 0.75f, step);
            // 10 degrees in the time that everything else needs.
            offset = Approach(offset, OffsetOf(Kind), step * 10f);

            sinceStrike += deltaTime;
            if (roll == null || Kind != WeatherKind.Storm || Rain < 0.7f) return;
            untilStrike -= deltaTime;
            if (untilStrike > 0f) return;
            untilStrike = Mix(tuning.minSecondsBetweenStrikes, tuning.maxSecondsBetweenStrikes, roll());
            Strike();
        }

        /// <summary>Copies the host's weather. Rain and clouds follow by themselves.</summary>
        public void Mirror(WeatherKind kind, byte strikes, float snowCover)
        {
            Kind = kind;
            SnowCover = Math.Max(0f, Math.Min(1f, snowCover));
            if (strikes == Strikes) return;
            Strike();
            Strikes = strikes;
        }

        /// <summary>Goes on as in a saved game, without a change that takes time.</summary>
        public void Restore(WeatherKind kind, float secondsLeft, float snowCover)
        {
            Kind = kind;
            SecondsLeft = secondsLeft;
            Tick(tuning.changeSeconds * 3f, 1f, 12f, null);
            SnowCover = Math.Max(0f, Math.Min(1f, snowCover));
        }

        private void Strike()
        {
            Strikes++;
            sinceStrike = 0f;
        }

        private void Change(float hour, Func<float> roll)
        {
            WeatherKind[] choices = Next[(int)Kind];
            WeatherKind next = choices[Math.Min(choices.Length - 1, (int)(roll() * choices.Length))];
            // Fog belongs to the cool hours, and heat to the day.
            if (next == WeatherKind.Fog && hour >= 10f && hour < 20f) next = WeatherKind.Cloudy;
            if (next == WeatherKind.Heat && (hour < 9f || hour >= 16f)) next = WeatherKind.Cloudy;
            // Cloudy after cloudy only lasts longer.
            Kind = next;
            SecondsLeft = Mix(tuning.minSeconds, tuning.maxSeconds, roll());
        }

        private float OffsetOf(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Rain: return tuning.rainOffset;
                case WeatherKind.Storm: return tuning.stormOffset;
                case WeatherKind.Fog: return tuning.fogOffset;
                case WeatherKind.Heat: return tuning.heatOffset;
                case WeatherKind.Snow: return tuning.snowOffset;
                case WeatherKind.Blizzard: return tuning.blizzardOffset;
                default: return 0f;
            }
        }

        private static float Mix(float a, float b, float share) => a + (b - a) * share;

        private static float Approach(float from, float to, float step) =>
            from < to ? Math.Min(to, from + step) : Math.Max(to, from - step);
    }
}

using System;

namespace ProjectZ.Core
{
    /// <summary>In-game time. Day 1 starts at the start hour, and later days at midnight.</summary>
    public sealed class DayClock
    {
        private const float HoursPerDay = 24f;

        private readonly float hoursPerSecond;
        private readonly float sunrise;
        private readonly float sunset;
        private readonly float twilightHours;

        /// <param name="secondsPerDay">Real seconds in one in-game day.</param>
        /// <param name="startHour">Hour at which a new game begins.</param>
        /// <param name="sunrise">Hour at the middle of dawn.</param>
        /// <param name="sunset">Hour at the middle of dusk.</param>
        /// <param name="twilightHours">Length of dawn and of dusk.</param>
        public DayClock(float secondsPerDay, float startHour, float sunrise, float sunset, float twilightHours)
        {
            if (!(secondsPerDay > 0f)) throw new ArgumentOutOfRangeException(nameof(secondsPerDay));
            if (!(startHour >= 0f && startHour < HoursPerDay)) throw new ArgumentOutOfRangeException(nameof(startHour));
            if (!(sunrise < sunset)) throw new ArgumentOutOfRangeException(nameof(sunrise));
            if (!(twilightHours > 0f)) throw new ArgumentOutOfRangeException(nameof(twilightHours));
            hoursPerSecond = HoursPerDay / secondsPerDay;
            Hour = startHour;
            this.sunrise = sunrise;
            this.sunset = sunset;
            this.twilightHours = twilightHours;
        }

        /// <summary>Counted from 1.</summary>
        public int Day { get; private set; } = 1;

        /// <summary>From 0 up to, not including, 24.</summary>
        public float Hour { get; private set; }

        /// <summary>0 at night, 1 by day, and in between at dawn and dusk.</summary>
        public float Daylight
        {
            get
            {
                float sinceSunrise = (Hour - sunrise) / twilightHours + 0.5f;
                float untilSunset = (sunset - Hour) / twilightHours + 0.5f;
                return Math.Max(0f, Math.Min(1f, Math.Min(sinceSunrise, untilSunset)));
            }
        }

        public bool IsNight => Daylight < 0.5f;

        /// <summary>Copies the host's time.</summary>
        public void Mirror(int day, float hour)
        {
            Day = day;
            Hour = hour;
        }

        public void Tick(float deltaTime)
        {
            Hour += hoursPerSecond * deltaTime;
            while (Hour >= HoursPerDay)
            {
                Hour -= HoursPerDay;
                Day++;
            }
        }
    }
}

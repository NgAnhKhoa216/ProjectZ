using System;

namespace ProjectZ.Core
{
    /// <summary>Tunable numbers of a car. Speeds are in metres per second.</summary>
    [Serializable]
    public sealed class CarTuning
    {
        public float maxSpeed = 14f;
        public float reverseSpeed = 4.5f;
        public float acceleration = 5f;
        public float braking = 13f;

        /// <summary>Slowing down by itself.</summary>
        public float rolling = 2f;

        /// <summary>Of the front wheels while standing. At this speed it is only half of it.</summary>
        public float steerDegrees = 34f;
        public float halfSteerSpeed = 11f;
        public float wheelBase = 2.7f;

        /// <summary>A full tank lasts this long at full power, and with the engine only running.</summary>
        public float fullPowerSeconds = 330f;
        public float idleSeconds = 1500f;

        /// <summary>Driving against something slower than this does no harm.</summary>
        public float harmlessSpeed = 4f;

        /// <summary>Part of the health that each further metre per second costs.</summary>
        public float crashDamage = 0.022f;
        public float bounce = 0.2f;

        /// <summary>Damage by zombies until the windows break.</summary>
        public float glassStrength = 170f;

        /// <summary>Part of the health of the engine for each point of it.</summary>
        public float beatingDamage = 0.0012f;
    }

    /// <summary>Speed, tank and engine of a car. Where it goes and what it hits is up to the owner.</summary>
    public sealed class CarMotion
    {
        private readonly CarTuning tuning;

        public CarMotion(CarTuning tuning, float fuel, float health)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Mirror(0f, fuel, health);
        }

        /// <summary>Forward, or below 0 backward.</summary>
        public float Speed { get; private set; }

        /// <summary>From 0 to 1.</summary>
        public float Fuel { get; private set; }
        public float Health { get; private set; }
        /// <summary>What the windows have taken, from 0 to 1. Then they are broken.</summary>
        public float GlassDamage { get; private set; }
        public bool IsGlassBroken => GlassDamage >= 1f;
        public bool CanRun => Fuel > 0f && Health > 0f;

        /// <summary>Lets time pass. Returns the degrees that the car turns to the right.</summary>
        /// <param name="deltaTime">Seconds.</param>
        /// <param name="hasDriver">Whether the engine runs.</param>
        /// <param name="throttle">1 is forward and -1 backward. It brakes first.</param>
        /// <param name="steer">1 is right and -1 left.</param>
        /// <param name="handbrake">Whether it stops as fast as it can.</param>
        public float Tick(float deltaTime, bool hasDriver, float throttle, float steer, bool handbrake)
        {
            throttle = Limit(throttle, -1f, 1f);
            steer = Limit(steer, -1f, 1f);
            bool isRunning = hasDriver && CanRun;
            if (isRunning)
            {
                float use = Math.Abs(throttle) / tuning.fullPowerSeconds + (1f - Math.Abs(throttle)) / tuning.idleSeconds;
                Fuel = Math.Max(0f, Fuel - use * deltaTime);
            }

            bool isBraking = handbrake || !hasDriver || throttle * Speed < -0.01f;
            if (isBraking) Speed = Approach(Speed, 0f, tuning.braking * deltaTime);
            else if (isRunning && throttle > 0f) Speed = Approach(Speed, tuning.maxSpeed * throttle, tuning.acceleration * deltaTime);
            else if (isRunning && throttle < 0f) Speed = Approach(Speed, tuning.reverseSpeed * throttle, tuning.acceleration * deltaTime);
            else Speed = Approach(Speed, 0f, tuning.rolling * deltaTime);

            // At high speed the wheels turn less, or it would spin around.
            double angle = steer * tuning.steerDegrees / (1f + Math.Abs(Speed) / tuning.halfSteerSpeed) * Math.PI / 180.0;
            return (float)(Speed / tuning.wheelBase * Math.Tan(angle) * deltaTime * 180.0 / Math.PI);
        }

        /// <summary>Against something solid. Returns the speed of the impact if it did harm, or else 0.</summary>
        public float Crash()
        {
            float impact = Math.Abs(Speed);
            Speed *= -tuning.bounce;
            if (impact <= tuning.harmlessSpeed) return 0f;
            Hurt((impact - tuning.harmlessSpeed) * tuning.crashDamage);
            return impact;
        }

        /// <summary>Running somebody over.</summary>
        public void SlowDown(float factor) => Speed *= factor;

        public void Hurt(float share) => Health = Limit(Health - share, 0f, 1f);

        /// <summary>Zombies beat on it. Returns whether the windows still keep them out.</summary>
        public bool Beat(float damage)
        {
            if (IsGlassBroken) return false;
            Hurt(damage * tuning.beatingDamage);
            GlassDamage = Limit(GlassDamage + damage / tuning.glassStrength, 0f, 1f);
            // This one still hit the glass.
            return true;
        }

        public void MirrorGlass(float damage) => GlassDamage = Limit(damage, 0f, 1f);

        /// <summary>A repair also closes the windows. Returns false when neither was of any use.</summary>
        public bool Service(float fuel, float repair)
        {
            bool isUseful = (fuel > 0f && Fuel < 0.98f) || (repair > 0f && (Health < 0.98f || GlassDamage > 0.3f));
            if (repair > 0f) GlassDamage = 0f;
            Fuel = Limit(Fuel + fuel, 0f, 1f);
            Health = Limit(Health + repair, 0f, 1f);
            return isUseful;
        }

        /// <summary>Copies the state from the host or from a saved game.</summary>
        public void Mirror(float speed, float fuel, float health)
        {
            Speed = speed;
            Fuel = Limit(fuel, 0f, 1f);
            Health = Limit(health, 0f, 1f);
        }

        private static float Limit(float value, float min, float max) => Math.Max(min, Math.Min(max, value));

        private static float Approach(float from, float to, float step) =>
            from < to ? Math.Min(to, from + step) : Math.Max(to, from - step);
    }
}

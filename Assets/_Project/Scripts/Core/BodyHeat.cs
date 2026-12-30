using System;

namespace ProjectZ.Core
{
    /// <summary>Tunable numbers of cold, heat and illness. Temperatures are in degrees Celsius.</summary>
    [Serializable]
    public sealed class BodyHeatTuning
    {
        /// <summary>Between these the body keeps its temperature.</summary>
        public float comfortFrom = 11f;
        public float comfortTo = 28f;

        /// <summary>Degrees that the body goes off for each degree outside of the comfort.</summary>
        public float bodyPerDegree = 0.25f;

        /// <summary>How long the body takes for most of the way.</summary>
        public float bodySeconds = 110f;

        /// <summary>What a house does: this much of the difference to a pleasant temperature.</summary>
        public float houseTemperature = 18f;
        public float houseShare = 0.65f;

        public float wetChill = 10f;
        public float fireWarmth = 24f;
        public float runningWarmth = 5f;
        public float blanketWarmth = 6f;

        public float secondsToSoak = 45f;
        public float secondsToDry = 130f;

        /// <summary>How much faster a fire or a hot day dries.</summary>
        public float fireDrying = 5f;

        /// <summary>Body temperatures.</summary>
        public float cold = 36f;
        public float freezing = 34.8f;
        public float hot = 38f;
        public float heatStroke = 39f;

        /// <summary>From healthy to a high fever while cold. Freezing is twice as fast.</summary>
        public float secondsToFever = 300f;
        public float secondsToRecover = 420f;

        public float freezingDamage = 0.35f;
        public float heatStrokeDamage = 0.4f;
        public float feverDamage = 0.1f;

        public float hotThirst = 1.8f;
        public float feverThirst = 1.4f;
        public float coldHunger = 1.35f;
        public float shiverDegrees = 2f;

        public float minSecondsBetweenCoughs = 9f;
        public float maxSecondsBetweenCoughs = 22f;
    }

    /// <summary>What is around a body.</summary>
    public struct Surroundings
    {
        /// <summary>Outdoors.</summary>
        public float Temperature;

        /// <summary>From 0 to 1, also when a roof keeps it off. Snow counts a little.</summary>
        public float Rain;

        /// <summary>From 0 to 1, closest to a fire.</summary>
        public float Fire;
        public bool IsIndoors;
        public bool IsRunning;
        public bool IsAsleep;
    }

    /// <summary>
    /// How wet, warm and ill a player is. Rain and cold make ill, which starts with a cough and becomes a
    /// fever. Warmth cures it.
    /// </summary>
    public sealed class BodyHeat
    {
        public const float Normal = 37f;

        /// <summary>From here on somebody coughs.</summary>
        private const float ColdSickness = 0.4f;
        private const float FeverSickness = 0.85f;

        private readonly BodyHeatTuning tuning;
        private float untilCough;

        public BodyHeat(BodyHeatTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>From 0 to 1.</summary>
        public float Wetness { get; private set; }

        /// <summary>Of the body, without a fever.</summary>
        public float Temperature { get; private set; } = Normal;

        /// <summary>From 0 to 1.</summary>
        public float Sickness { get; private set; }

        public bool IsWet => Wetness > 0.35f;
        public bool IsCold => Temperature < tuning.cold;
        public bool IsFreezing => Temperature < tuning.freezing;
        public bool IsHot => Temperature > tuning.hot;
        public bool HasHeatStroke => Temperature > tuning.heatStroke;
        public bool IsSick => Sickness >= ColdSickness;
        public bool HasFever => Sickness >= FeverSickness;

        /// <summary>What a thermometer shows.</summary>
        public float Measured => Temperature + (HasFever ? 1.9f : 0f);

        public float ThirstFactor => (IsHot ? tuning.hotThirst : 1f) * (HasFever ? tuning.feverThirst : 1f);
        public float HungerFactor => IsCold ? tuning.coldHunger : 1f;

        /// <summary>A part of the normal recovery of stamina.</summary>
        public float StaminaFactor => (IsFreezing || HasHeatStroke ? 0.5f : IsCold || IsHot ? 0.75f : 1f) * (HasFever ? 0.6f : 1f);

        /// <summary>A part of the normal walking speed.</summary>
        public float SpeedFactor => IsFreezing || HasHeatStroke ? 0.85f : 1f;

        /// <summary>Degrees that shots go further to the side, because the hands shake.</summary>
        public float SpreadDegrees => IsFreezing ? tuning.shiverDegrees * 2f : IsCold ? tuning.shiverDegrees : 0f;

        /// <summary>What the weather feels like to this body.</summary>
        public float Felt(in Surroundings around)
        {
            float air = around.Temperature;
            if (around.IsIndoors) air += (tuning.houseTemperature - air) * tuning.houseShare;
            return air - tuning.wetChill * Wetness + tuning.fireWarmth * around.Fire
                + (around.IsRunning ? tuning.runningWarmth : 0f) + (around.IsAsleep ? tuning.blanketWarmth : 0f);
        }

        /// <summary>Lets time pass. Returns the health it costs.</summary>
        /// <param name="deltaTime">Seconds.</param>
        /// <param name="around">Where the body is.</param>
        /// <param name="hasMedicine">Whether a painkiller works, which also lowers a fever.</param>
        public float Tick(float deltaTime, in Surroundings around, bool hasMedicine)
        {
            float rain = around.IsIndoors ? 0f : around.Rain;
            float drying = 1f + tuning.fireDrying * around.Fire + (around.Temperature > tuning.comfortTo ? tuning.fireDrying : 0f);
            float wetter = rain > 0.05f ? rain / tuning.secondsToSoak : -drying / tuning.secondsToDry;
            Wetness = Limit(Wetness + wetter * deltaTime);

            float felt = Felt(around);
            // Nobody freezes sitting at a fire, and it is not hot next to it either.
            if (around.Fire > 0f) felt = Math.Min(felt, Math.Max(tuning.comfortTo, around.Temperature));
            float goal = Normal + tuning.bodyPerDegree * (Math.Min(0f, felt - tuning.comfortFrom) + Math.Max(0f, felt - tuning.comfortTo));
            goal = Math.Max(33f, Math.Min(40.5f, goal));
            Temperature += (goal - Temperature) * (1f - (float)Math.Exp(-deltaTime / tuning.bodySeconds));

            float sicker = IsFreezing ? 2f / tuning.secondsToFever : IsCold ? 1f / tuning.secondsToFever
                : IsWet ? 0f : -1f / tuning.secondsToRecover;
            Sickness = Limit(Sickness + sicker * deltaTime);

            float damage = (IsFreezing ? tuning.freezingDamage : 0f) + (HasHeatStroke ? tuning.heatStrokeDamage : 0f)
                + (HasFever && !hasMedicine ? tuning.feverDamage : 0f);
            return damage * deltaTime;
        }

        /// <summary>Returns true when somebody ill has to cough now.</summary>
        /// <param name="deltaTime">Seconds.</param>
        /// <param name="hasMedicine">Whether a painkiller works, which also calms a cough.</param>
        /// <param name="roll">Returns a random number from 0 to 1.</param>
        public bool TickCough(float deltaTime, bool hasMedicine, Func<float> roll)
        {
            if (!IsSick || hasMedicine) return false;
            untilCough -= deltaTime;
            if (untilCough > 0f) return false;
            untilCough = tuning.minSecondsBetweenCoughs + (tuning.maxSecondsBetweenCoughs - tuning.minSecondsBetweenCoughs) * roll();
            return true;
        }

        /// <summary>Copies the state from the host or from a saved game. An older one has no temperature.</summary>
        public void Mirror(float wetness, float temperature, float sickness)
        {
            Wetness = Limit(wetness);
            Temperature = temperature > 30f && temperature < 45f ? temperature : Normal;
            Sickness = Limit(sickness);
        }

        private static float Limit(float share) => Math.Max(0f, Math.Min(1f, share));
    }
}

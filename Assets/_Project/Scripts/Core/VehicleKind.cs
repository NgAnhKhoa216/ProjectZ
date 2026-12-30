namespace ProjectZ.Core
{
    /// <summary>Only add at the end: the number is stored in the scene.</summary>
    public enum VehicleKind : byte
    {
        Sedan,
        Pickup,
        Van,
        Truck,
        Motorbike
    }

    /// <summary>What one kind of vehicle is like.</summary>
    public sealed class VehicleSpec
    {
        private static readonly VehicleSpec[] All =
        {
            new VehicleSpec("car", 1.9f, 1.5f, 4.4f, 4, new CarTuning()),
            new VehicleSpec("pickup", 2f, 1.75f, 5.1f, 4, new CarTuning
            {
                maxSpeed = 13f, acceleration = 5.2f, wheelBase = 3.1f, crashDamage = 0.017f, glassStrength = 190f, fullPowerSeconds = 280f,
                wetGrip = 0.62f, victimDamage = 0.003f, digging = 0.6f, snowSpeed = 0.7f
            }) { Ram = 1.3f, EnginePitch = 0.88f },
            new VehicleSpec("van", 2.05f, 2.15f, 5.1f, 4, new CarTuning
            {
                maxSpeed = 11.5f, acceleration = 3.8f, braking = 11f, wheelBase = 3.2f, crashDamage = 0.018f, glassStrength = 200f,
                fullPowerSeconds = 300f, wetGrip = 0.5f, victimDamage = 0.003f
            }) { Ram = 1.35f, EnginePitch = 0.9f },
            new VehicleSpec("truck", 2.4f, 2.9f, 7.2f, 2, new CarTuning
            {
                maxSpeed = 10f, reverseSpeed = 3.5f, acceleration = 2.6f, braking = 8f, steerDegrees = 32f, wheelBase = 4.4f, crashDamage = 0.008f,
                slideRecovery = 90f, glassStrength = 320f, fullPowerSeconds = 220f, idleSeconds = 1100f, wetGrip = 0.6f, victimDamage = 0.0012f, digging = 0.35f, snowSpeed = 0.75f
            }) { Ram = 2.4f, EnginePitch = 0.62f, Noise = 1.35f },
            new VehicleSpec("motorbike", 0.7f, 1.15f, 2.1f, 2, new CarTuning
            {
                maxSpeed = 18f, reverseSpeed = 1.5f, acceleration = 8f, braking = 14f, steerDegrees = 30f, halfSteerSpeed = 14f, wheelBase = 1.6f,
                harmlessSpeed = 3f, crashDamage = 0.05f, fullPowerSeconds = 620f, idleSeconds = 2600f, wetGrip = 0.34f, victimDamage = 0.03f, digging = 0.8f, snowSpeed = 0.45f, snowGrip = 0.3f
            }) { Ram = 0.6f, EnginePitch = 1.7f, Noise = 1.15f, IsOpen = true }
        };

        private VehicleSpec(string name, float width, float height, float length, int seats, CarTuning tuning)
        {
            Name = name;
            Width = width;
            Height = height;
            Length = length;
            Seats = seats;
            Tuning = tuning;
        }

        /// <summary>For the prompt, after "the".</summary>
        public string Name { get; }

        /// <summary>In metres.</summary>
        public float Width { get; }
        public float Height { get; }
        public float Length { get; }
        public int Seats { get; }
        public CarTuning Tuning { get; }

        /// <summary>How hard it hits whoever is run over, compared with a car. The same goes for noise and the engine sound.</summary>
        public float Ram { get; private set; } = 1f;
        public float Noise { get; private set; } = 1f;
        public float EnginePitch { get; private set; } = 1f;

        /// <summary>Nothing around the riders: they are seen and can be hit, get wet, and fall off in a crash.</summary>
        public bool IsOpen { get; private set; }

        public static VehicleSpec Of(VehicleKind kind) => All[(int)kind];
    }
}

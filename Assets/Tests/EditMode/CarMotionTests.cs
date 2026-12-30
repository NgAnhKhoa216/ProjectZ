using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class CarMotionTests
    {
        private const float Step = 0.02f;

        private readonly CarTuning tuning = new CarTuning();

        private static float Drive(CarMotion car, float seconds, float throttle, float steer = 0f, bool brake = false,
            bool hasDriver = true)
        {
            float turned = 0f;
            for (float t = 0f; t < seconds; t += Step) turned += car.Tick(Step, hasDriver, throttle, steer, brake);
            return turned;
        }

        [Test]
        public void DeepSnow_TheCarIsStuckUntilItGoesToAndFro()
        {
            var snow = new RoadState(0f, -5f, 1f);
            var car = new CarMotion(tuning, 1f, 1f);
            for (int i = 0; i < 400; i++) car.Tick(0.01f, true, 0f, 0f, false, snow);
            Assert.That(car.IsStuck, Is.False, "Standing still does not dig");
            car.Mirror(0f, 1f, 1f);
            // Wheels that spin against something.
            for (int i = 0; i < 300; i++)
            {
                car.Tick(0.01f, true, 1f, 0f, false, snow);
                if (!car.IsStuck) car.Mirror(0f, 1f, 1f);
            }

            Assert.That(car.IsStuck, Is.True);
            for (int i = 0; i < 300; i++) car.Tick(0.01f, true, 1f, 0f, false, snow);
            Assert.That(car.IsStuck && Math.Abs(car.Speed) < 0.1f, Is.True);

            bool isFree = false;
            for (int i = 0; i < 400 && !isFree; i++)
            {
                car.Tick(0.01f, true, i / 25 % 2 == 0 ? -1f : 1f, 0f, false, snow);
                isFree = !car.IsStuck && Math.Abs(car.Speed) > 0.3f;
            }

            Assert.That(isFree, Is.True);
        }

        [Test]
        public void DeepSnow_IsSlowerAndATruckManagesBetter()
        {
            var snow = new RoadState(0f, -5f, 1f);
            Assert.That(TopSpeed(VehicleKind.Sedan) / VehicleSpec.Of(VehicleKind.Sedan).Tuning.maxSpeed, Is.InRange(0.4f, 0.7f));
            Assert.That(VehicleSpec.Of(VehicleKind.Truck).Tuning.digging, Is.LessThan(VehicleSpec.Of(VehicleKind.Sedan).Tuning.digging));

            float TopSpeed(VehicleKind kind)
            {
                var car = new CarMotion(VehicleSpec.Of(kind).Tuning, 1f, 1f);
                for (int i = 0; i < 3000; i++) car.Tick(0.01f, true, 1f, 0f, false, snow);
                return car.Speed;
            }
        }

        [Test]
        public void Tick_FullPower_ReachesTheTopSpeedAndStopsWithTheBrake()
        {
            var car = new CarMotion(tuning, 1f, 1f);
            Drive(car, 5f, 1f);
            Assert.That(car.Speed, Is.EqualTo(tuning.maxSpeed));
            Drive(car, 1.5f, 1f, 0f, true);
            Assert.That(car.Speed, Is.EqualTo(0f));
            Drive(car, 5f, -1f);
            Assert.That(car.Speed, Is.EqualTo(-tuning.reverseSpeed));
        }

        [Test]
        public void Tick_InTheRain_NeedsLongerToStopAndSlides()
        {
            var wet = new RoadState(1f, 10f);
            foreach (VehicleKind kind in new[] { VehicleKind.Sedan, VehicleKind.Truck, VehicleKind.Motorbike })
            {
                CarTuning own = VehicleSpec.Of(kind).Tuning;
                (float dryStop, float drySlide) = Measure(own, default);
                (float wetStop, float wetSlide) = Measure(own, wet);
                Assert.That(wetStop, Is.GreaterThan(dryStop * 1.3f), $"{kind}");
                Assert.That(wetSlide, Is.GreaterThan(drySlide + 1f), $"{kind}");
            }

            (float Stop, float Slide) Measure(CarTuning own, RoadState road)
            {
                var car = new CarMotion(own, 1f, 1f);
                car.Mirror(own.maxSpeed, 1f, 1f);
                float slide = 0f, way = 0f;
                for (float t = 0f; t < 0.6f; t += Step)
                {
                    car.Tick(Step, true, 1f, 1f, false, road);
                    slide = Math.Max(slide, Math.Abs(car.Slide));
                }

                car.Mirror(own.maxSpeed, 1f, 1f);
                while (car.Speed > 0f)
                {
                    car.Tick(Step, true, 0f, 0f, true, road);
                    way += car.Speed * Step;
                }

                return (way, slide);
            }
        }

        [Test]
        public void Tick_InTheHeat_WearsTheEngineOnlyAtHighPower()
        {
            var hot = new RoadState(0f, RoadState.HotDegrees);
            var resting = new CarMotion(tuning, 1f, 1f);
            var racing = new CarMotion(tuning, 1f, 1f);
            for (float t = 0f; t < 30f; t += Step)
            {
                resting.Tick(Step, true, 0f, 0f, false, hot);
                racing.Tick(Step, true, 1f, 0f, false, hot);
            }

            Assert.That(resting.Health, Is.EqualTo(1f));
            Assert.That(racing.Health, Is.InRange(0.85f, 0.97f));
        }

        [Test]
        public void Tick_BadlyDamaged_IsSlower()
        {
            var car = new CarMotion(tuning, 1f, 0.1f);
            Drive(car, 10f, 1f);
            Assert.That(car.Speed, Is.InRange(tuning.maxSpeed * 0.4f, tuning.maxSpeed * 0.8f));
        }

        [Test]
        public void Tick_Steering_TurnsOnlyWhileMovingAndTheOtherWayBackward()
        {
            var car = new CarMotion(tuning, 1f, 1f);
            Assert.That(Drive(car, 1f, 0f, 1f), Is.EqualTo(0f));
            Assert.That(Drive(car, 2f, 1f, 1f), Is.GreaterThan(45f));
            Drive(car, 2f, 0f, 0f, true);
            Assert.That(Drive(car, 2f, -1f, 1f), Is.LessThan(-20f));
        }

        [Test]
        public void Tick_EmptyOrBroken_RollsToAStop()
        {
            foreach (CarMotion car in new[] { new CarMotion(tuning, 0f, 1f), new CarMotion(tuning, 1f, 0f) })
            {
                car.Mirror(8f, car.Fuel, car.Health);
                Drive(car, 5f, 1f);
                Assert.That(car.Speed, Is.EqualTo(0f));
            }
        }

        [Test]
        public void Tick_Fuel_LastsAsLongAsItShouldAndNotWithoutADriver()
        {
            var car = new CarMotion(tuning, 1f, 1f);
            Drive(car, 100f, 0f, 0f, false, false);
            Assert.That(car.Fuel, Is.EqualTo(1f));
            Drive(car, tuning.fullPowerSeconds / 2f, 1f);
            Assert.That(car.Fuel, Is.EqualTo(0.5f).Within(0.02f));
        }

        [Test]
        public void Crash_OnlyAFastOneDoesHarm()
        {
            var car = new CarMotion(tuning, 1f, 1f);
            car.Mirror(3f, 1f, 1f);
            Assert.That(car.Crash(), Is.EqualTo(0f));
            Assert.That(car.Health, Is.EqualTo(1f));
            car.Mirror(tuning.maxSpeed, 1f, 1f);
            Assert.That(car.Crash(), Is.EqualTo(tuning.maxSpeed));
            Assert.That(car.Health, Is.InRange(0.6f, 0.95f));
            Assert.That(car.Speed, Is.LessThan(0f));
        }

        [Test]
        public void Service_FullAndWhole_IsNotUsed()
        {
            var car = new CarMotion(tuning, 0.4f, 1f);
            Assert.That(car.Service(0f, 0.2f), Is.False);
            Assert.That(car.Service(0.5f, 0f), Is.True);
            Assert.That(car.Fuel, Is.EqualTo(0.9f).Within(0.001f));
        }

        [Test]
        public void Beat_KeepsZombiesOutUntilTheWindowsBreak()
        {
            var car = new CarMotion(tuning, 1f, 1f);
            const float strike = 34f;
            int strikes = 0;
            while (car.Beat(strike)) strikes++;
            Assert.That(strikes, Is.EqualTo((int)Math.Ceiling(tuning.glassStrength / strike)));
            Assert.That(car.IsGlassBroken, Is.True);
            Assert.That(car.CanRun, Is.True);
            Assert.That(car.Service(0f, 0.15f), Is.True);
            Assert.That(car.Beat(strike), Is.True);
        }

        [Test]
        public void Tick_WildInput_IsLimited()
        {
            var car = new CarMotion(tuning, 1f, 1f);
            Drive(car, 5f, 1000f, 1000f);
            Assert.That(car.Speed, Is.EqualTo(tuning.maxSpeed));
        }
    }
}

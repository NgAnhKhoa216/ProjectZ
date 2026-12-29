using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class WeatherTests
    {
        private const float Step = 0.1f;

        private readonly WeatherTuning tuning = new WeatherTuning();
        private readonly BodyHeatTuning bodyTuning = new BodyHeatTuning();

        private static void Pass(BodyHeat body, float seconds, Surroundings around, ref float damage)
        {
            for (float t = 0f; t < seconds; t += Step) damage += body.Tick(Step, around, false);
        }

        private static BodyHeat After(BodyHeat body, float seconds, Surroundings around)
        {
            float damage = 0f;
            Pass(body, seconds, around, ref damage);
            return body;
        }

        [Test]
        public void Tick_ManyDays_ShowsEveryKindAtItsHours()
        {
            var random = new Random(5);
            var weather = new Weather(tuning);
            var seen = new int[6];
            const float hoursPerSecond = 24f / 300f;
            float hour = 9f;
            for (int i = 0; i < 60000; i++)
            {
                weather.Tick(1f, 1f, hour, () => (float)random.NextDouble());
                hour = (hour + hoursPerSecond) % 24f;
                seen[(int)weather.Kind]++;
                if (weather.Kind == WeatherKind.Heat) Assert.That(hour, Is.InRange(8.9f, 19.1f));
                Assert.That(weather.Temperature(hour), Is.InRange(-3f, 38f));
            }

            Assert.That(seen, Has.All.GreaterThan(600));
            Assert.That(weather.Strikes, Is.GreaterThan(0));
        }

        [Test]
        public void HearingAndSight_StormAndFog_AreShorter()
        {
            var weather = new Weather(tuning);
            Assert.That(weather.HearingFactor, Is.EqualTo(1f));
            weather.Restore(WeatherKind.Storm, 50f);
            Assert.That(weather.HearingFactor, Is.EqualTo(tuning.hearingInRain).Within(0.001f));
            weather.Mirror(WeatherKind.Storm, 1);
            Assert.That(weather.Flash, Is.EqualTo(1f));
            weather.Tick(Weather.ThunderDelay + 0.1f, 1f, 12f, null);
            Assert.That(weather.HearingFactor, Is.EqualTo(tuning.hearingInThunder));
            weather.Restore(WeatherKind.Fog, 50f);
            Assert.That(weather.SightFactor, Is.EqualTo(tuning.sightInFog).Within(0.001f));
        }

        [Test]
        public void Mirror_SameStrikes_DoesNotFlashAgain()
        {
            var weather = new Weather(tuning);
            weather.Mirror(WeatherKind.Storm, 4);
            weather.Tick(2f, 1f, 12f, null);
            weather.Mirror(WeatherKind.Storm, 4);
            Assert.That(weather.Flash, Is.EqualTo(0f));
            Assert.That(weather.Strikes, Is.EqualTo(4));
        }

        [Test]
        public void Body_ClearDayAndNightInAHouse_StaysHealthy()
        {
            float damage = 0f;
            var body = new BodyHeat(bodyTuning);
            Pass(body, 300f, new Surroundings { Temperature = 21f, IsRunning = true }, ref damage);
            Pass(body, 300f, new Surroundings { Temperature = 5f, IsIndoors = true, Rain = 1f }, ref damage);
            Assert.That(damage, Is.EqualTo(0f));
            Assert.That(body.IsCold || body.IsHot || body.IsSick || body.IsWet, Is.False);
        }

        [Test]
        public void Body_RainyNight_FreezesAndGetsAFeverUntilItIsWarm()
        {
            float damage = 0f;
            var body = new BodyHeat(bodyTuning);
            var outside = new Surroundings { Temperature = 1f, Rain = 0.55f };
            Pass(body, 150f, outside, ref damage);
            Assert.That(body.IsWet && body.IsFreezing && body.HasFever, Is.True);
            Assert.That(damage, Is.InRange(5f, 80f));

            After(body, 90f, new Surroundings { Temperature = 1f, IsIndoors = true, Fire = 1f });
            Assert.That(body.IsWet || body.IsCold, Is.False);
            After(body, 200f, new Surroundings { Temperature = 15f });
            Assert.That(body.IsSick, Is.False);
        }

        [Test]
        public void Body_HeatWave_MakesThirstyAndTheHouseHelps()
        {
            var body = After(new BodyHeat(bodyTuning), 200f, new Surroundings { Temperature = 36f });
            Assert.That(body.IsHot, Is.True);
            Assert.That(body.HasHeatStroke, Is.False);
            Assert.That(body.ThirstFactor, Is.GreaterThan(1f));
            After(body, 100f, new Surroundings { Temperature = 36f, IsRunning = true });
            Assert.That(body.HasHeatStroke, Is.True);
            After(body, 100f, new Surroundings { Temperature = 36f, IsIndoors = true });
            Assert.That(body.IsHot, Is.False);
        }

        [Test]
        public void TickCough_OnlyTheSickWithoutMedicine()
        {
            var body = new BodyHeat(bodyTuning);
            Assert.That(body.TickCough(100f, false, () => 0f), Is.False);
            body.Mirror(0f, BodyHeat.Normal, 0.5f);
            Assert.That(body.TickCough(100f, true, () => 0f), Is.False);
            Assert.That(body.TickCough(100f, false, () => 0f), Is.True);
            Assert.That(body.TickCough(bodyTuning.minSecondsBetweenCoughs / 2f, false, () => 0f), Is.False);
        }

        [Test]
        public void Mirror_OldSavedGame_StartsWithANormalTemperature()
        {
            var body = new BodyHeat(bodyTuning);
            body.Mirror(0f, 0f, 0f);
            Assert.That(body.Temperature, Is.EqualTo(BodyHeat.Normal));
        }
    }
}

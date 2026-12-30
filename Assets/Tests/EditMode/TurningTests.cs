using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class TurningTests
    {
        private const float Step = 0.02f;
        private const float Speed = 270f;

        [Test]
        public void Next_PointerOnTopOfTheBody_DoesNotSpin()
        {
            float yaw = 40f;
            // A hand that shakes a little, with the pointer on the head.
            for (int i = 0; i < 200; i++) yaw = Turning.Next(yaw, (float)Math.Cos(i) * 0.5f, (float)Math.Sin(i) * 0.5f, 0f, 0f, Speed, Step);
            Assert.That(yaw, Is.EqualTo(40f));
        }

        [Test]
        public void Next_PointerOnTopWhileWalking_LooksWhereItWalks()
        {
            float yaw = 0f;
            for (int i = 0; i < 200; i++) yaw = Turning.Next(yaw, 0.1f, -0.2f, 1f, 0f, Speed, Step);
            Assert.That(yaw, Is.EqualTo(90f).Within(0.5f));
        }

        [TestCase(0f, 3f, 0f, 90f)]
        [TestCase(350f, 3f, 0f, 450f)]
        [TestCase(10f, -3f, 0f, -90f)]
        public void Next_FarPointer_TurnsTheShortWayAndEndsThere(float from, float x, float z, float wanted)
        {
            float yaw = from, before = from;
            for (int i = 0; i < 300; i++)
            {
                yaw = Turning.Next(yaw, x, z, 0f, 0f, Speed, Step);
                Assert.That(Math.Abs(yaw - before), Is.LessThanOrEqualTo(Speed * Step + 0.01f));
                before = yaw;
            }

            Assert.That(yaw, Is.EqualTo(wanted).Within(0.2f));
        }
    }

    public sealed class DifficultyTests
    {
        [Test]
        public void Of_Nightmare_IsHarderInEveryWay()
        {
            DifficultyRules baby = DifficultyRules.Of(Difficulty.Baby), nightmare = DifficultyRules.Of(Difficulty.Nightmare);
            foreach (var property in typeof(DifficultyRules).GetProperties())
            {
                Assert.That((float)property.GetValue(nightmare), Is.GreaterThan((float)property.GetValue(baby)), property.Name);
                Assert.That((float)property.GetValue(baby), Is.InRange(0.3f, 1f), property.Name);
            }
        }
    }
}

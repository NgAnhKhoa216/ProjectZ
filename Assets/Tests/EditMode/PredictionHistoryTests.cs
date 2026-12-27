using NUnit.Framework;
using ProjectZ.Core.Lan;

namespace ProjectZ.Tests
{
    public sealed class PredictionHistoryTests
    {
        [Test]
        public void TryGetError_HostAgreesAboutThePast_IsZeroEvenWhenWeMovedOn()
        {
            var history = new PredictionHistory();
            for (uint i = 1; i <= 10; i++) history.Record(i, i, 0f);

            Assert.That(history.TryGetError(4, 4f, 0f, out float x, out float z), Is.True);
            Assert.That(x, Is.Zero);
            Assert.That(z, Is.Zero);
        }

        [Test]
        public void Shift_AfterCorrection_DoesNotCorrectTheSameErrorTwice()
        {
            var history = new PredictionHistory();
            history.Record(1, 0f, 0f);
            history.Record(2, 1f, 0f);
            history.TryGetError(1, 0.5f, 0f, out float error, out _);

            history.Shift(error, 0f);

            history.TryGetError(2, 1.5f, 0f, out float next, out _);
            Assert.That(next, Is.Zero);
        }

        [Test]
        public void TryGetError_UnknownInput_ReturnsFalse()
        {
            var history = new PredictionHistory();
            history.Record(5, 0f, 0f);

            Assert.That(history.TryGetError(3, 0f, 0f, out _, out _), Is.False);
            Assert.That(history.TryGetError(9, 0f, 0f, out _, out _), Is.False);
        }
    }
}

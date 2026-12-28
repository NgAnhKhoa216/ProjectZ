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
            for (uint i = 1; i <= 10; i++) history.Record(i, i, 0f, 0f);

            Assert.That(history.TryGetError(4, 4f, 2f, 0f, out float x, out float y, out float z), Is.True);
            Assert.That(x, Is.Zero);
            Assert.That(y, Is.EqualTo(2f));
            Assert.That(z, Is.Zero);
        }

        [Test]
        public void Shift_AfterCorrection_DoesNotCorrectTheSameErrorTwice()
        {
            var history = new PredictionHistory();
            history.Record(1, 0f, 0f, 0f);
            history.Record(2, 1f, 0f, 0f);
            history.TryGetError(1, 0.5f, 1f, 0f, out float error, out float height, out _);

            history.Shift(error, height, 0f);

            history.TryGetError(2, 1.5f, 1f, 0f, out float next, out float nextHeight, out _);
            Assert.That(next, Is.Zero);
            Assert.That(nextHeight, Is.Zero);
        }

        [Test]
        public void TryGetError_UnknownInput_ReturnsFalse()
        {
            var history = new PredictionHistory();
            history.Record(5, 0f, 0f, 0f);

            Assert.That(history.TryGetError(3, 0f, 0f, 0f, out _, out _, out _), Is.False);
            Assert.That(history.TryGetError(9, 0f, 0f, 0f, out _, out _, out _), Is.False);
        }
    }
}

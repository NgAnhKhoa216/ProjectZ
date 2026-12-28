using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class VerticalMotionTests
    {
        [TestCase(20)]
        [TestCase(60)]
        [TestCase(240)]
        public void Jump_ReachesTheSameHeightAtAnyFrameRate(int framesPerSecond)
        {
            var motion = new VerticalMotion(18f, 1f);
            float height = 0f;
            float top = 0f;
            for (int i = 0; i < framesPerSecond * 0.6f; i++)
            {
                height += motion.Tick(1f / framesPerSecond, i == 0);
                motion.Moved(false, false);
                if (height > top) top = height;
            }

            Assert.That(top, Is.EqualTo(1f).Within(0.02f));
        }

        [Test]
        public void Tick_JumpInTheAir_IsIgnored()
        {
            var motion = new VerticalMotion(18f, 1f);
            motion.Tick(0.4f, true);
            motion.Moved(false, false);

            Assert.That(motion.Tick(0.1f, true), Is.LessThan(0f));
        }

        [Test]
        public void Moved_HitsTheCeiling_FallsAtOnce()
        {
            var motion = new VerticalMotion(18f, 1f);
            motion.Tick(0.01f, true);
            motion.Moved(false, true);

            Assert.That(motion.Tick(0.01f, false), Is.LessThan(0f));
            Assert.That(motion.IsGrounded, Is.False);
        }

        [Test]
        public void Tick_WalksOffAnEdge_StartsFallingSlowly()
        {
            var motion = new VerticalMotion(18f, 1f);
            motion.Tick(0.02f, false);
            motion.Moved(false, false);

            Assert.That(motion.Tick(0.02f, false), Is.EqualTo(0f).Within(0.01f));
        }
    }
}

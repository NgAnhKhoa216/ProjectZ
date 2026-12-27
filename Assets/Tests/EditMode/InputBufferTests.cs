using NUnit.Framework;
using ProjectZ.Core.Lan;

namespace ProjectZ.Tests
{
    public sealed class InputBufferTests
    {
        private static InputMessage Input(uint sequence) =>
            new InputMessage
            {
                Sequence = sequence, UseSlot = InputMessage.None, DiscardSlot = InputMessage.None,
                Craft = InputMessage.None
            };

        [Test]
        public void Take_TapReleasedBeforeReading_IsSeenExactlyOnce()
        {
            var buffer = new InputBuffer();
            InputMessage press = Input(1);
            press.Fire = true;
            press.Reload = true;
            press.UseSlot = 3;
            buffer.Add(press);
            buffer.Add(Input(2));

            InputMessage first = buffer.Take();
            Assert.That(first.Fire && first.Reload, Is.True);
            Assert.That(first.UseSlot, Is.EqualTo(3));
            Assert.That(first.Sequence, Is.EqualTo(2));

            InputMessage second = buffer.Take();
            Assert.That(second.Fire || second.Reload, Is.False);
            Assert.That(second.UseSlot, Is.EqualTo(InputMessage.None));
        }

        [Test]
        public void Take_FireAndMoveHeld_StayUntilTheyChange()
        {
            var buffer = new InputBuffer();
            InputMessage hold = Input(1);
            hold.Fire = true;
            hold.MoveX = 1f;
            buffer.Add(hold);
            buffer.Take();

            Assert.That(buffer.Take().Fire, Is.True);
            Assert.That(buffer.Take().MoveX, Is.EqualTo(1f));
        }

        [Test]
        public void Take_NothingReceivedYet_DoesNothing()
        {
            InputMessage input = new InputBuffer().Take();

            Assert.That(input, Is.EqualTo(InputMessage.Idle));
        }

        [Test]
        public void Release_LetsGoOfHeldKeys()
        {
            var buffer = new InputBuffer();
            InputMessage hold = Input(4);
            hold.Fire = true;
            hold.MoveX = 1f;
            buffer.Add(hold);

            buffer.Release();

            Assert.That(buffer.Take().Fire, Is.False);
            Assert.That(buffer.Take().MoveX, Is.Zero);
            Assert.That(buffer.LastSequence, Is.EqualTo(4));
        }
    }
}

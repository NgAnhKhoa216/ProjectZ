using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class StoryTests
    {
        private readonly StoryTuning tuning = new StoryTuning();

        private Story CreateCalled()
        {
            var story = new Story(tuning);
            story.Begin();
            for (int i = 0; i < Story.PartCount; i++) story.Take(i);
            story.Call();
            return story;
        }

        [Test]
        public void Endless_NothingEverHappens()
        {
            var story = new Story(tuning);
            Assert.That(story.Take(0), Is.False);
            Assert.That(story.Call(), Is.False);
            story.Tick(10000f, true);
            Assert.That(story.Stage, Is.EqualTo(StoryStage.None));
        }

        [Test]
        public void Take_EachPartOnce_ThenTheRadioWorks()
        {
            var story = new Story(tuning);
            story.Begin();
            Assert.That(story.Take(Story.PartCount), Is.False);
            for (int i = 0; i < Story.PartCount; i++)
            {
                Assert.That(story.Call(), Is.False);
                Assert.That(story.Take(i), Is.True);
                Assert.That(story.Take(i), Is.False);
                Assert.That(story.FoundCount, Is.EqualTo(i + 1));
            }

            Assert.That(story.Call(), Is.True);
            Assert.That(story.Call(), Is.False);
            Assert.That(story.Stage, Is.EqualTo(StoryStage.HoldOut));
        }

        [Test]
        public void Tick_AfterTheFlight_WaitsUntilEverybodyIsThere()
        {
            Story story = CreateCalled();
            story.Tick(tuning.flightSeconds - 1f, true);
            Assert.That(story.Stage, Is.EqualTo(StoryStage.HoldOut));
            story.Tick(1.1f, true);
            Assert.That(story.Stage, Is.EqualTo(StoryStage.Landed));
            story.Tick(1000f, false);
            story.Tick(tuning.boardSeconds * 0.7f, true);
            // Somebody ran away again.
            story.Tick(0.1f, false);
            story.Tick(tuning.boardSeconds * 0.7f, true);
            Assert.That(story.Stage, Is.EqualTo(StoryStage.Landed));
            story.Tick(tuning.boardSeconds, true);
            Assert.That(story.Stage, Is.EqualTo(StoryStage.Rescued));
        }

        [Test]
        public void Mirror_SavedGame_GoesOn()
        {
            var story = new Story(tuning);
            story.Mirror(StoryStage.FindParts, 0b1101, 0f);
            Assert.That(story.HasPart(1), Is.False);
            Assert.That(story.FoundCount, Is.EqualTo(3));
            Assert.That(story.Take(1), Is.True);
            Assert.That(story.Call(), Is.True);
        }
    }
}

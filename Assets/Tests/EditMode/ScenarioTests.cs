using System;
using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.TownPlan;

namespace ProjectZ.Tests
{
    public sealed class ScenarioTests
    {
        [Test]
        public void Advance_WhenDone_ReachesTheEndOfEveryArrival()
        {
            foreach (ArrivalKind kind in Enum.GetValues(typeof(ArrivalKind)))
            {
                var scenario = new Scenario(kind);
                Assert.That(scenario.Current.Deed, Is.EqualTo(Deed.OpensGuide));
                for (int i = 0; i < scenario.Steps.Count; i++) Assert.That(scenario.Advance(_ => true), Is.True);
                Assert.That(scenario.IsOver, Is.True);
                Assert.That(scenario.Advance(_ => true), Is.False);
            }
        }

        [Test]
        public void Advance_OtherDeed_StaysAtTheStep()
        {
            var scenario = new Scenario(ArrivalKind.Bunker);
            Assert.That(scenario.Advance(deed => deed == Deed.FindsBed), Is.False);
            Assert.That(scenario.Index, Is.EqualTo(0));
        }

        [Test]
        public void Skip_GoesOnUntilTheEnd()
        {
            var scenario = new Scenario(ArrivalKind.Shipwreck);
            scenario.Skip();
            Assert.That(scenario.Index, Is.EqualTo(1));
            scenario.SkipAll();
            scenario.Skip();
            Assert.That((scenario.IsOver, scenario.Index), Is.EqualTo((true, scenario.Steps.Count)));
        }

        [Test]
        public void Create_StepOutsideOfTheList_IsLimited()
        {
            Assert.That(new Scenario(ArrivalKind.PlaneCrash, 99).IsOver, Is.True);
            Assert.That(new Scenario(ArrivalKind.PlaneCrash, -3).Index, Is.EqualTo(0));
        }
    }
}

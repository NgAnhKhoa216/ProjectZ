using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class WoundsTests
    {
        [Test]
        public void Attack_OnAVest_LeavesOnlyAScratch()
        {
            // The first roll picks the chest, and the second one a bite.
            float[] rolls = { 0.15f, 0f };
            foreach (Gear worn in new[] { Gear.None, Gear.Vest })
            {
                int next = 0;
                var wounds = new Wounds(new WoundTuning());
                wounds.Attack(40f, () => rolls[next++], worn);
                Assert.That(wounds[BodyPart.Chest].kind, Is.EqualTo(worn == Gear.None ? WoundKind.Bite : WoundKind.Scratch));
            }

            Assert.That(Armor.DamageFactor(Gear.Vest | Gear.Helmet), Is.LessThan(Armor.DamageFactor(Gear.Vest)));
            Assert.That(Armor.DamageFactor(Gear.None), Is.EqualTo(1f));
            Assert.That(Armor.Covers(Gear.Vest | Gear.Helmet, BodyPart.LeftLeg), Is.False);
        }

        private readonly WoundTuning tuning = new WoundTuning();

        private Wounds Create() => new Wounds(tuning);

        private static float Wait(Wounds wounds, float seconds)
        {
            float damage = 0f;
            for (float left = seconds; left > 0f; left -= 0.5f) damage += wounds.Tick(0.5f);
            return damage;
        }

        [Test]
        public void Attack_EveryRoll_HitsAPartWithAnOpenWound()
        {
            for (float roll = 0f; roll < 1f; roll += 0.01f)
            {
                Wounds wounds = Create();
                float fixedRoll = roll;
                wounds.Attack(34f, () => fixedRoll);
                Assert.That(wounds.HasAny && wounds.IsBleeding, Is.True, $"{roll}");
            }
        }

        [Test]
        public void Cut_Untreated_BleedsAndGetsInfectedUntilFever()
        {
            Wounds wounds = Create();
            wounds.Add(BodyPart.Chest, WoundKind.Cut);

            Assert.That(Wait(wounds, 10f), Is.EqualTo(tuning.cutBleeding * 10f).Within(0.01f));
            Wait(wounds, tuning.cutInfectionSeconds);
            Assert.That(wounds.HasFever, Is.True);
            Assert.That(wounds[BodyPart.Chest].kind, Is.EqualTo(WoundKind.Cut), "it does not heal by itself");
        }

        [Test]
        public void Bite_BandagedAndDisinfected_StopsBleedingAndHeals()
        {
            Wounds wounds = Create();
            wounds.Add(BodyPart.LeftArm, WoundKind.Bite);
            wounds.Treat(BodyPart.LeftArm, Treatment.Bandage | Treatment.Disinfect);

            Assert.That(Wait(wounds, tuning.bandageLastsSeconds - 1f), Is.EqualTo(0f));
            Wait(wounds, 5f);
            Assert.That(wounds[BodyPart.LeftArm].isDirty, Is.True);
            Assert.That(wounds.CanTreat(BodyPart.LeftArm, Treatment.Bandage), Is.True, "a dirty one can be changed");
            wounds.Treat(BodyPart.LeftArm, Treatment.Bandage);
            Wait(wounds, tuning.biteHealSeconds);
            Assert.That(wounds.HasAny, Is.False);
        }

        [Test]
        public void Bandage_OnAnInfection_DoesNotStopIt()
        {
            Wounds wounds = Create();
            wounds.Add(BodyPart.Head, WoundKind.Bite);
            Wait(wounds, tuning.biteInfectionSeconds * 0.5f);
            Assert.That(wounds.IsInfected(BodyPart.Head), Is.True);

            wounds.Treat(BodyPart.Head, Treatment.Bandage);
            Wait(wounds, tuning.biteInfectionSeconds);
            Assert.That(wounds.HasFever, Is.True);
            wounds.Treat(BodyPart.Head, Treatment.Disinfect);
            Assert.That(wounds.HasFever, Is.False);
        }

        [Test]
        public void Fracture_SlowsAndStopsSprinting_UntilSplintOrPainkiller()
        {
            Wounds wounds = Create();
            wounds.Fall(tuning.fractureFallDamage, () => 0f);
            Assert.That(wounds[BodyPart.LeftLeg].kind, Is.EqualTo(WoundKind.Fracture));
            Assert.That(wounds.CanSprint, Is.False);
            float slow = wounds.SpeedFactor;

            wounds.Treat(BodyPart.LeftLeg, Treatment.Splint);
            Assert.That(wounds.CanSprint, Is.True);
            Assert.That(wounds.SpeedFactor, Is.GreaterThan(slow));
            float splinted = wounds.SpeedFactor;
            wounds.RelievePain(10f);
            Assert.That(wounds.SpeedFactor, Is.GreaterThan(splinted));
            Wait(wounds, 11f);
            Assert.That(wounds.SpeedFactor, Is.EqualTo(splinted).Within(0.001f));
        }

        [Test]
        public void FindWorst_PrefersWhatBleeds()
        {
            Wounds wounds = Create();
            wounds.Add(BodyPart.RightArm, WoundKind.Bite);
            wounds.Treat(BodyPart.RightArm, Treatment.Bandage);
            wounds.Add(BodyPart.Stomach, WoundKind.Scratch);

            Assert.That(wounds.FindWorst(Treatment.Bandage), Is.EqualTo(BodyPart.Stomach));
            Assert.That(wounds.FindWorst(Treatment.Disinfect), Is.EqualTo(BodyPart.RightArm));
            Assert.That(wounds.FindWorst(Treatment.Splint), Is.Null);
        }

        [Test]
        public void Scratch_Untreated_HealsWithoutInfection()
        {
            Wounds wounds = Create();
            wounds.Add(BodyPart.Chest, WoundKind.Scratch);
            Wait(wounds, tuning.scratchHealSeconds + 1f);
            Assert.That(wounds.HasAny, Is.False);
        }

        [Test]
        public void BodyShape_EveryPart_CanBeClicked()
        {
            Assert.That(BodyShape.PartAt(55f, 20f), Is.EqualTo(BodyPart.Head));
            Assert.That(BodyShape.PartAt(55f, 72f), Is.EqualTo(BodyPart.Chest));
            Assert.That(BodyShape.PartAt(55f, 108f), Is.EqualTo(BodyPart.Stomach));
            Assert.That(BodyShape.PartAt(22f, 105f), Is.EqualTo(BodyPart.RightArm));
            Assert.That(BodyShape.PartAt(88f, 105f), Is.EqualTo(BodyPart.LeftArm));
            Assert.That(BodyShape.PartAt(43f, 170f), Is.EqualTo(BodyPart.RightLeg));
            Assert.That(BodyShape.PartAt(67f, 170f), Is.EqualTo(BodyPart.LeftLeg));
            Assert.That(BodyShape.PartAt(2f, 2f), Is.Null);
        }

        [Test]
        public void Poison_InfectsALegUntilItIsDisinfected()
        {
            var wounds = new Wounds(new WoundTuning());
            wounds.Poison(() => 0f);

            Assert.That(wounds.IsInfected(BodyPart.LeftLeg), Is.True);
            wounds.Treat(BodyPart.LeftLeg, Treatment.Bandage);
            Assert.That(wounds.IsInfected(BodyPart.LeftLeg), Is.True);
            wounds.Treat(BodyPart.LeftLeg, Treatment.Disinfect);
            Assert.That(wounds.IsInfected(BodyPart.LeftLeg), Is.False);
        }
    }
}

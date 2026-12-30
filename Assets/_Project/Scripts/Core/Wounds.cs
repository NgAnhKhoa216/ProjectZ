using System;
using System.Collections.Generic;

namespace ProjectZ.Core
{
    /// <summary>Only add at the end: the number is used in messages and saved games.</summary>
    public enum BodyPart : byte
    {
        Head,
        Chest,
        Stomach,
        LeftArm,
        RightArm,
        LeftLeg,
        RightLeg
    }

    /// <summary>From harmless to bad. A worse one replaces another on the same part.</summary>
    public enum WoundKind : byte
    {
        None,
        Scratch,
        Cut,
        Bite,
        Fracture
    }

    [Flags]
    public enum Treatment
    {
        None = 0,
        Bandage = 1,
        Disinfect = 2,
        Splint = 4
    }

    /// <summary>What one part of the body has. Plain fields, because it is part of a saved game.</summary>
    [Serializable]
    public struct Wound
    {
        public WoundKind kind;
        public bool isBleeding;
        public bool isBandaged;
        public bool isDirty;
        public bool isDisinfected;
        public bool isSplinted;

        /// <summary>From 0 to 1. Fever begins at 1.</summary>
        public float infection;

        /// <summary>Seconds of healing that are left.</summary>
        public float healLeft;

        /// <summary>Age of the bandage in seconds.</summary>
        public float bandageAge;
    }

    /// <summary>Tunable numbers of all wounds.</summary>
    [Serializable]
    public sealed class WoundTuning
    {
        public float scratchHealSeconds = 70f;
        public float cutHealSeconds = 160f;
        public float biteHealSeconds = 220f;
        public float fractureHealSeconds = 280f;

        /// <summary>How fast a fracture heals without a splint.</summary>
        public float noSplintFactor = 0.35f;

        public float scratchBleeding = 0.12f;
        public float cutBleeding = 0.45f;
        public float biteBleeding = 0.6f;

        /// <summary>From clean to fever without any treatment.</summary>
        public float cutInfectionSeconds = 420f;
        public float biteInfectionSeconds = 220f;

        /// <summary>From here on a bandage alone does not stop it.</summary>
        public float visibleInfection = 0.3f;
        public float feverDamage = 0.35f;
        public float bandageLastsSeconds = 150f;

        /// <summary>A strike with less damage than this is seldom worse than a scratch.</summary>
        public float strongStrike = 20f;
        public float fractureFallDamage = 20f;
        public float bothLegsFallDamage = 45f;

        public float maxSlowing = 0.5f;
        public float armSpreadDegrees = 6f;
        public float headSpreadDegrees = 4f;
        public float painReliefFactor = 0.3f;
    }

    /// <summary>
    /// The wounds of one player, one for each part of the body. They bleed, get infected and heal, and
    /// slow down or shake whoever has them.
    /// </summary>
    public sealed class Wounds
    {
        public const int PartCount = 7;

        // How often each part is hit, in the order of the enum. Together 1.
        private static readonly float[] Weights = { 0.08f, 0.2f, 0.14f, 0.16f, 0.16f, 0.13f, 0.13f };

        private readonly WoundTuning tuning;
        private readonly Wound[] parts = new Wound[PartCount];

        public Wounds(WoundTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public Wound this[BodyPart part] => parts[(int)part];

        /// <summary>Seconds that a painkiller still works.</summary>
        public float PainReliefLeft { get; private set; }

        public bool HasAny => Array.Exists(parts, wound => wound.kind != WoundKind.None);
        public bool IsBleeding => Array.Exists(parts, wound => wound.isBleeding);
        public bool HasFever => Array.Exists(parts, wound => wound.infection >= 1f);

        /// <summary>A part of the normal walking speed.</summary>
        public float SpeedFactor =>
            1f - tuning.maxSlowing * Math.Min(1f, Pain(BodyPart.LeftLeg) + Pain(BodyPart.RightLeg));

        public bool CanSprint => Math.Max(Pain(BodyPart.LeftLeg), Pain(BodyPart.RightLeg)) < 0.75f;

        /// <summary>Degrees that shots go further to the side.</summary>
        public float SpreadDegrees =>
            tuning.armSpreadDegrees * Math.Min(1f, Pain(BodyPart.LeftArm) + Pain(BodyPart.RightArm))
            + tuning.headSpreadDegrees * Pain(BodyPart.Head);

        /// <summary>A part of the normal recovery of stamina.</summary>
        public float StaminaFactor =>
            (1f - 0.6f * Math.Min(1f, Pain(BodyPart.Chest) + Pain(BodyPart.Stomach))) * (HasFever ? 0.5f : 1f);

        /// <summary>How much a part hurts right now, from 0 to 1.</summary>
        public float Pain(BodyPart part)
        {
            Wound wound = parts[(int)part];
            float pain = wound.kind == WoundKind.Fracture ? 1f
                : wound.kind == WoundKind.Bite ? 0.6f
                : wound.kind == WoundKind.Cut ? 0.5f
                : wound.kind == WoundKind.Scratch ? 0.15f : 0f;
            if (wound.kind == WoundKind.Fracture ? wound.isSplinted : wound.isBandaged) pain *= 0.5f;
            return PainReliefLeft > 0f ? pain * tuning.painReliefFactor : pain;
        }

        public bool IsInfected(BodyPart part) => parts[(int)part].infection >= tuning.visibleInfection;

        /// <summary>A strike or a bite.</summary>
        /// <param name="damage">Of the strike. More makes a bad wound more likely.</param>
        /// <param name="roll">Returns a random number from 0 to 1.</param>
        /// <param name="worn">Protection, below which there is nothing worse than a scratch.</param>
        public void Attack(float damage, Func<float> roll, Gear worn = Gear.None)
        {
            float at = roll();
            int part = 0;
            while (part < PartCount - 1 && at >= Weights[part]) at -= Weights[part++];

            bool isStrong = damage >= tuning.strongStrike;
            float bite = isStrong ? 0.22f : 0.08f;
            float cut = isStrong ? 0.4f : 0.22f;
            float how = roll();
            if (Armor.Covers(worn, (BodyPart)part)) how = 1f;
            Add((BodyPart)part, how < bite ? WoundKind.Bite : how < bite + cut ? WoundKind.Cut : WoundKind.Scratch);
        }

        /// <summary>A bite into a leg that is infected at once. Disinfectant helps.</summary>
        public void Poison(Func<float> roll)
        {
            const float venom = 0.7f;
            BodyPart part = roll() < 0.5f ? BodyPart.LeftLeg : BodyPart.RightLeg;
            Add(part, WoundKind.Bite);
            Wound wound = parts[(int)part];
            wound.infection = Math.Max(venom, wound.infection);
            parts[(int)part] = wound;
        }

        /// <summary>A fall that hurt.</summary>
        public void Fall(float damage, Func<float> roll)
        {
            WoundKind kind = damage >= tuning.fractureFallDamage ? WoundKind.Fracture : WoundKind.Scratch;
            bool isLeft = roll() < 0.5f;
            Add(isLeft ? BodyPart.LeftLeg : BodyPart.RightLeg, kind);
            if (damage >= tuning.bothLegsFallDamage) Add(isLeft ? BodyPart.RightLeg : BodyPart.LeftLeg, kind);
        }

        /// <summary>Adds a wound to a part. It opens what was treated there before.</summary>
        public void Add(BodyPart part, WoundKind kind)
        {
            Wound wound = parts[(int)part];
            wound.kind = (WoundKind)Math.Max((byte)wound.kind, (byte)kind);
            wound.healLeft = Math.Max(wound.healLeft, HealSeconds(kind));
            if (kind == WoundKind.Fracture)
            {
                wound.isSplinted = false;
            }
            else
            {
                wound.isBleeding = true;
                wound.isBandaged = wound.isDirty = wound.isDisinfected = false;
            }

            parts[(int)part] = wound;
        }

        /// <summary>Lets time pass. Returns the health it costs.</summary>
        public float Tick(float deltaTime)
        {
            PainReliefLeft = Math.Max(0f, PainReliefLeft - deltaTime);
            float damage = HasFever ? tuning.feverDamage * deltaTime : 0f;
            for (int i = 0; i < PartCount; i++)
            {
                Wound wound = parts[i];
                if (wound.kind == WoundKind.None) continue;

                if (wound.isBleeding) damage += Bleeding(wound.kind) * deltaTime;
                if (wound.isBandaged)
                {
                    wound.bandageAge += deltaTime;
                    wound.isDirty |= wound.bandageAge >= tuning.bandageLastsSeconds;
                }

                Infect(ref wound, deltaTime);
                Heal(ref wound, deltaTime);
                parts[i] = wound.healLeft <= 0f ? default : wound;
            }

            return damage;
        }

        /// <summary>Whether at least a part of the treatment helps here now.</summary>
        public bool CanTreat(BodyPart part, Treatment treatment) => Useful(parts[(int)part], treatment) != Treatment.None;

        /// <summary>Does what helps, and nothing else.</summary>
        public void Treat(BodyPart part, Treatment treatment)
        {
            Wound wound = parts[(int)part];
            Treatment useful = Useful(wound, treatment);
            if ((useful & Treatment.Bandage) != 0)
            {
                wound.isBleeding = false;
                wound.isBandaged = true;
                wound.isDirty = false;
                wound.bandageAge = 0f;
            }

            if ((useful & Treatment.Disinfect) != 0)
            {
                wound.isDisinfected = true;
                wound.infection = 0f;
            }

            if ((useful & Treatment.Splint) != 0) wound.isSplinted = true;
            parts[(int)part] = wound;
        }

        /// <summary>The part that needs a treatment most, or null when it helps nowhere.</summary>
        public BodyPart? FindWorst(Treatment treatment)
        {
            BodyPart? worst = null;
            float most = -1f;
            for (int i = 0; i < PartCount; i++)
            {
                if (!CanTreat((BodyPart)i, treatment)) continue;
                Wound wound = parts[i];
                float need = (float)wound.kind + wound.infection * 3f + (wound.isBleeding ? 5f : 0f);
                if (need <= most) continue;
                most = need;
                worst = (BodyPart)i;
            }

            return worst;
        }

        /// <summary>For somebody who was helped up.</summary>
        public void StopBleeding()
        {
            for (int i = 0; i < PartCount; i++) parts[i].isBleeding = false;
        }

        public void RelievePain(float seconds) => PainReliefLeft = Math.Max(PainReliefLeft, seconds);

        /// <summary>Copies a part from the host or from a saved game.</summary>
        public void Mirror(BodyPart part, in Wound wound) => parts[(int)part] = wound;

        /// <summary>Copies whether a painkiller works on the host.</summary>
        public void MirrorPainRelief(bool isWorking) => PainReliefLeft = isWorking ? 1f : 0f;

        public IReadOnlyList<Wound> Parts => parts;

        private static Treatment Useful(in Wound wound, Treatment treatment)
        {
            if (wound.kind == WoundKind.None) return Treatment.None;
            var useful = Treatment.None;
            // A broken leg that was also bitten bleeds.
            bool isOpen = wound.kind != WoundKind.Fracture || wound.isBleeding || wound.isBandaged;
            if (isOpen && (!wound.isBandaged || wound.isDirty)) useful |= Treatment.Bandage;
            bool canInfect = wound.kind == WoundKind.Cut || wound.kind == WoundKind.Bite || wound.infection > 0f;
            if (canInfect && !wound.isDisinfected) useful |= Treatment.Disinfect;
            if (wound.kind == WoundKind.Fracture && !wound.isSplinted) useful |= Treatment.Splint;
            return useful & treatment;
        }

        private void Infect(ref Wound wound, float deltaTime)
        {
            if (wound.isDisinfected) return;
            bool isDeep = wound.kind == WoundKind.Cut || wound.kind == WoundKind.Bite;
            bool isCovered = wound.isBandaged && !wound.isDirty;
            if (wound.infection < tuning.visibleInfection && (isCovered || !isDeep)) return;
            float seconds = wound.kind == WoundKind.Bite ? tuning.biteInfectionSeconds : tuning.cutInfectionSeconds;
            wound.infection = Math.Min(1f, wound.infection + deltaTime / seconds);
        }

        private void Heal(ref Wound wound, float deltaTime)
        {
            if (wound.infection >= tuning.visibleInfection) return;
            bool isCovered = wound.isBandaged && !wound.isDirty;
            float rate = wound.kind == WoundKind.Fracture ? wound.isSplinted ? 1f : tuning.noSplintFactor
                : wound.kind == WoundKind.Scratch || isCovered ? 1f : 0f;
            wound.healLeft -= deltaTime * rate;
            // A scratch closes by itself.
            if (wound.kind == WoundKind.Scratch && wound.healLeft < tuning.scratchHealSeconds / 2f) wound.isBleeding = false;
        }

        private float Bleeding(WoundKind kind) =>
            kind == WoundKind.Scratch ? tuning.scratchBleeding : kind == WoundKind.Bite ? tuning.biteBleeding : tuning.cutBleeding;

        private float HealSeconds(WoundKind kind)
        {
            switch (kind)
            {
                case WoundKind.Scratch: return tuning.scratchHealSeconds;
                case WoundKind.Cut: return tuning.cutHealSeconds;
                case WoundKind.Bite: return tuning.biteHealSeconds;
                default: return tuning.fractureHealSeconds;
            }
        }
    }
}

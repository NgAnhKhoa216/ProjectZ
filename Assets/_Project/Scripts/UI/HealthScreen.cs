using System;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>The body of the local player with every wound, and what can be done about it.</summary>
    internal sealed class HealthScreen : VisualElement
    {
        private const float BodyScale = 1.75f;

        private static readonly Color Bad = new Color(0.9f, 0.3f, 0.22f);
        private static readonly Color Good = new Color(0.5f, 0.78f, 0.4f);

        private static readonly (Treatment Treatment, string Title)[] Treatments =
        {
            (Treatment.Bandage, "Bandage"), (Treatment.Disinfect, "Disinfect"), (Treatment.Splint, "Splint")
        };

        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly BodyView body;
        private readonly Label status;
        private readonly Label feelings;
        private readonly Button painkiller;
        private readonly List<Row> rows = new List<Row>();

        /// <summary>One for each part. They stay, because a button that is made again misses its click.</summary>
        private sealed class Row
        {
            public BodyPart Part;
            public VisualElement Root;
            public Label State;
            public Button[] Buttons;
        }

        public HealthScreen(PlayerCharacter player, LocalPlayerInput input)
        {
            this.player = player;
            this.input = input;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            VisualElement panel = UiStyle.CreatePanel(18f);
            panel.style.flexDirection = FlexDirection.Row;
            Add(panel);
            panel.Add(body = new BodyView(BodyScale, TreatBest));

            var side = new VisualElement();
            side.style.width = 400f;
            side.style.marginLeft = 24f;
            side.Add(status = UiStyle.CreateText("", 22, TextAnchor.MiddleLeft));
            side.Add(feelings = UiStyle.CreateText("", 15, TextAnchor.MiddleLeft));
            feelings.style.color = UiStyle.Warning;
            feelings.style.marginTop = 4f;
            for (int i = 0; i < Wounds.PartCount; i++) side.Add(AddRow((BodyPart)i));

            side.Add(painkiller = UiStyle.CreateButton("", UsePainkiller));
            Label hint = UiStyle.CreateText("Click a part of the body to treat it with what you have.     H  close", 13, TextAnchor.MiddleLeft);
            hint.style.color = UiStyle.Faint;
            hint.style.marginTop = 12f;
            side.Add(hint);
            panel.Add(side);
        }

        public void Refresh()
        {
            Wounds wounds = player.Wounds;
            body.Refresh(wounds);
            float share = player.Health.Current / player.Health.Max;
            status.text = share > 0.9f ? "Healthy" : share > 0.6f ? "Slightly hurt" : share > 0.3f ? "Badly hurt" : "Critical";
            status.style.color = share > 0.6f ? Good : share > 0.3f ? UiStyle.Warning : Bad;
            string heat = DescribeHeat(player.Heat);
            feelings.text = $"Body {player.Heat.Measured:0.0} °C     {Describe(wounds)}" + (heat.Length > 0 ? $"\n{heat}" : "");

            foreach (Row row in rows)
            {
                Wound wound = wounds[row.Part];
                UiStyle.Show(row.Root, wound.kind != WoundKind.None);
                if (wound.kind == WoundKind.None) continue;
                row.State.text = Describe(wound, wounds.IsInfected(row.Part));
                row.State.style.color = wound.isBleeding || wounds.IsInfected(row.Part) ? Bad
                    : wound.isBandaged && !wound.isDirty || wound.isSplinted ? Good : UiStyle.Warning;
                for (int i = 0; i < Treatments.Length; i++)
                {
                    Treatment treatment = Treatments[i].Treatment;
                    UiStyle.Show(row.Buttons[i], wounds.CanTreat(row.Part, treatment));
                    row.Buttons[i].text = $"{Treatments[i].Title} ({Count(treatment)})";
                    row.Buttons[i].SetEnabled(!player.IsTreating && FindSlot(treatment) >= 0);
                }
            }

            int pills = FindPainkiller();
            UiStyle.Show(painkiller, pills >= 0);
            if (pills >= 0) painkiller.text = $"Take painkillers ({player.Inventory.Slots[pills].Count})";
        }

        /// <summary>Empty when there is nothing to say.</summary>
        internal static string DescribeHeat(BodyHeat heat)
        {
            var words = new List<string>();
            if (heat.IsFreezing) words.Add("Freezing");
            else if (heat.IsCold) words.Add("Cold");
            if (heat.HasHeatStroke) words.Add("Heat stroke");
            else if (heat.IsHot) words.Add("Too hot");
            if (heat.IsWet) words.Add("Wet");
            if (heat.HasFever) words.Add("High fever");
            else if (heat.IsSick) words.Add("Coughing");
            return string.Join("  -  ", words);
        }

        private static string Describe(Wounds wounds)
        {
            var words = new List<string>();
            if (wounds.IsBleeding) words.Add("Bleeding");
            if (wounds.HasFever) words.Add("Fever");
            if (!wounds.CanSprint) words.Add("Cannot run");
            else if (wounds.SpeedFactor < 0.97f) words.Add("Limping");
            if (wounds.SpreadDegrees > 0.5f) words.Add("Shaky hands");
            if (wounds.StaminaFactor < 0.95f) words.Add("Short of breath");
            if (wounds.PainReliefLeft > 0f) words.Add("Painkillers work");
            return words.Count == 0 ? "No wounds" : string.Join("  -  ", words);
        }

        private static string Describe(in Wound wound, bool isInfected)
        {
            string text = wound.kind == WoundKind.Scratch ? "Scratched" : wound.kind == WoundKind.Cut ? "Deep cut"
                : wound.kind == WoundKind.Bite ? "Bitten" : "Broken";
            if (wound.isBleeding) text += ", bleeding";
            if (isInfected) text += wound.infection >= 1f ? ", badly infected" : ", infected";
            if (wound.isBandaged) text += wound.isDirty ? ", dirty bandage" : ", bandaged";
            if (wound.isSplinted) text += ", splinted";
            if (wound.isDisinfected) text += ", clean";
            return text;
        }

        private VisualElement AddRow(BodyPart part)
        {
            var row = new Row { Part = part, Root = new VisualElement(), Buttons = new Button[Treatments.Length] };
            row.Root.style.marginTop = 8f;
            row.Root.Add(UiStyle.CreateText(NameOf(part), 16, TextAnchor.MiddleLeft));
            row.Root.Add(row.State = UiStyle.CreateText("", 14, TextAnchor.MiddleLeft));
            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            for (int i = 0; i < Treatments.Length; i++)
            {
                Treatment treatment = Treatments[i].Treatment;
                Button button = UiStyle.CreateButton("", () => Treat(part, treatment));
                button.style.height = 26f;
                button.style.fontSize = 13;
                button.style.marginTop = 3f;
                buttons.Add(row.Buttons[i] = button);
            }

            row.Root.Add(buttons);
            rows.Add(row);
            return row.Root;
        }

        private static string NameOf(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.LeftArm: return "Left arm";
                case BodyPart.RightArm: return "Right arm";
                case BodyPart.LeftLeg: return "Left leg";
                case BodyPart.RightLeg: return "Right leg";
                default: return part.ToString();
            }
        }

        private void TreatBest(BodyPart part)
        {
            foreach ((Treatment treatment, string _) in Treatments)
            {
                if (!player.Wounds.CanTreat(part, treatment) || FindSlot(treatment) < 0) continue;
                Treat(part, treatment);
                return;
            }
        }

        private void Treat(BodyPart part, Treatment treatment)
        {
            int slot = FindSlot(treatment);
            if (slot >= 0) input.RequestTreat(slot, part);
        }

        private void UsePainkiller()
        {
            int slot = FindPainkiller();
            if (slot >= 0) input.RequestUse(slot);
        }

        /// <summary>The first slot that helps, and one that does only this before a whole kit. -1 without any.</summary>
        private int FindSlot(Treatment treatment)
        {
            int kit = -1;
            for (int i = 0; i < player.Inventory.Slots.Count; i++)
            {
                ItemConfig item = player.Inventory.Slots[i].Item;
                if (player.Inventory.Slots[i].IsEmpty || (item.Treats & treatment) == 0) continue;
                if (item.Treats == treatment) return i;
                if (kit < 0) kit = i;
            }

            return kit;
        }

        private int Count(Treatment treatment)
        {
            int count = 0;
            foreach (ItemStack<ItemConfig> slot in player.Inventory.Slots)
            {
                if (!slot.IsEmpty && (slot.Item.Treats & treatment) != 0) count += slot.Count;
            }

            return count;
        }

        private int FindPainkiller()
        {
            for (int i = 0; i < player.Inventory.Slots.Count; i++)
            {
                ItemStack<ItemConfig> slot = player.Inventory.Slots[i];
                if (!slot.IsEmpty && slot.Item.PainReliefSeconds > 0f) return i;
            }

            return -1;
        }
    }
}

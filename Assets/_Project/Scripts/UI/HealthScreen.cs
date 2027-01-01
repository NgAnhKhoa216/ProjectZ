using System;
using System.Collections.Generic;
using System.Linq;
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

        private static readonly (Treatment Treatment, string Title)[] Treatments =
        {
            (Treatment.Bandage, "Bandage"), (Treatment.Disinfect, "Disinfect"), (Treatment.Splint, "Splint")
        };

        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly BodyView body;
        private readonly Label status;
        private readonly Label temperature;
        private readonly VitalsView vitals;
        private readonly List<(string Text, bool IsBad)> words = new List<(string, bool)>();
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
            style.flexDirection = FlexDirection.Row;

            VisualElement figure = UiStyle.CreateSection("Body", out temperature);
            figure.style.width = 340f;
            var middle = new VisualElement();
            middle.style.flexGrow = 1f;
            middle.style.alignItems = Align.Center;
            middle.style.justifyContent = Justify.Center;
            middle.Add(body = new BodyView(BodyScale, TreatBest));
            figure.Add(middle);
            figure.Add(vitals = new VitalsView(player));
            Add(figure);

            VisualElement side = UiStyle.CreateSection("Condition", out _);
            side.style.flexGrow = 1f;
            side.Add(status = UiStyle.CreateHead("", 28));
            side.Add(feelings = UiStyle.CreateFaint("", 15));
            feelings.style.marginBottom = 8f;
            for (int i = 0; i < Wounds.PartCount; i++) side.Add(AddRow((BodyPart)i));
            side.Add(painkiller = UiStyle.CreateButton("", UsePainkiller));
            painkiller.style.width = 220f;
            painkiller.style.marginTop = 14f;
            Add(side);
        }

        public void Refresh()
        {
            Wounds wounds = player.Wounds;
            body.Refresh(wounds);
            float share = player.Health.Current / player.Health.Max;
            status.text = share > 0.9f ? "Healthy" : share > 0.6f ? "Slightly hurt" : share > 0.3f ? "Badly hurt" : "Critical";
            status.style.color = share > 0.6f ? UiStyle.Good : share > 0.3f ? UiStyle.Warning : UiStyle.Bad;
            vitals.Refresh();
            temperature.text = $"{player.Heat.Measured:0.0} °C";
            Feelings.Describe(player, words);
            feelings.text = words.Count > 0 ? string.Join("     ", words.Select(word => word.Text)) : wounds.HasAny ? "" : "No wounds";

            foreach (Row row in rows)
            {
                Wound wound = wounds[row.Part];
                UiStyle.Show(row.Root, wound.kind != WoundKind.None);
                if (wound.kind == WoundKind.None) continue;
                row.State.text = Describe(wound, wounds.IsInfected(row.Part));
                row.State.style.color = wound.isBleeding || wounds.IsInfected(row.Part) ? UiStyle.Bad
                    : wound.isBandaged && !wound.isDirty || wound.isSplinted ? UiStyle.Good : UiStyle.Warning;
                for (int i = 0; i < Treatments.Length; i++)
                {
                    Treatment treatment = Treatments[i].Treatment;
                    UiStyle.Show(row.Buttons[i], wounds.CanTreat(row.Part, treatment));
                    row.Buttons[i].text = $"{Treatments[i].Title} ({Count(treatment)})";
                    row.Buttons[i].SetEnabled(!player.IsTreating && FindSlot(treatment) >= 0);
                }
            }

            (ItemStack<ItemConfig> Stack, int Place)? pills = FindPainkiller();
            UiStyle.Show(painkiller, pills.HasValue);
            if (pills.HasValue) painkiller.text = $"Take painkillers ({pills.Value.Stack.Count})";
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
            row.Root.style.flexDirection = FlexDirection.Row;
            row.Root.style.alignItems = Align.Center;
            row.Root.style.height = 44f;
            row.Root.style.borderTopWidth = 1f;
            row.Root.style.borderTopColor = UiStyle.Line;
            Label name = UiStyle.CreateText(NameOf(part), 16, TextAnchor.MiddleLeft);
            name.style.width = 100f;
            row.Root.Add(name);
            row.Root.Add(row.State = UiStyle.CreateText("", 14, TextAnchor.MiddleLeft));
            row.State.style.flexGrow = 1f;
            for (int i = 0; i < Treatments.Length; i++)
            {
                Treatment treatment = Treatments[i].Treatment;
                Button button = UiStyle.CreateButton("", () => Treat(part, treatment), true);
                button.style.height = 28f;
                button.style.fontSize = 14;
                button.style.marginTop = 0f;
                button.style.marginLeft = 6f;
                row.Root.Add(row.Buttons[i] = button);
            }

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
            if (FindPainkiller() is (ItemStack<ItemConfig> _, int place)) input.RequestUse(place);
        }

        /// <summary>The bag and then the open box, each with its ItemPlace.</summary>
        private IEnumerable<(ItemStack<ItemConfig> Stack, int Place)> Supplies()
        {
            for (int i = 0; i < player.Inventory.Slots.Count; i++) if (!player.Inventory.Slots[i].IsEmpty) yield return (player.Inventory.Slots[i], i);
            IReadOnlyList<ItemStack<ItemConfig>> box = player.OpenBox;
            for (int i = 0; box != null && i < box.Count; i++) if (!box[i].IsEmpty) yield return (box[i], ItemPlace.Box + i);
        }

        /// <summary>The first place that helps, and one that does only this before a whole kit. -1 without any.</summary>
        private int FindSlot(Treatment treatment)
        {
            int kit = -1;
            foreach ((ItemStack<ItemConfig> stack, int place) in Supplies())
            {
                if (stack.Item.Treats == treatment) return place;
                if (kit < 0 && (stack.Item.Treats & treatment) != 0) kit = place;
            }

            return kit;
        }

        private int Count(Treatment treatment) => Supplies().Where(one => (one.Stack.Item.Treats & treatment) != 0).Sum(one => one.Stack.Count);

        private (ItemStack<ItemConfig> Stack, int Place)? FindPainkiller()
        {
            foreach ((ItemStack<ItemConfig> Stack, int Place) one in Supplies()) if (one.Stack.Item.PainReliefSeconds > 0f) return one;
            return null;
        }
    }
}

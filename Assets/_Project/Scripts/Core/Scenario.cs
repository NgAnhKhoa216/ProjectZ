using System;
using System.Collections.Generic;
using ProjectZ.TownPlan;

namespace ProjectZ.Core
{
    /// <summary>What a player has to do before the next step comes.</summary>
    public enum Deed : byte
    {
        OpensGuide,
        TakesWeapon,
        TreatsWound,
        Kills,
        MakesBag,
        Drinks,
        Eats,
        Dries,
        Leaves,
        OpensMap,
        ReachesHouse,
        FindsBetterWeapon,
        Sleeps
    }

    /// <summary>One thing that a new player learns by doing it.</summary>
    public readonly struct ScenarioStep
    {
        public ScenarioStep(Deed deed, string title, string hint)
        {
            Deed = deed;
            Title = title;
            Hint = hint;
        }

        public Deed Deed { get; }
        public string Title { get; }
        public string Hint { get; }
    }

    /// <summary>The first hours of a game, told differently for every arrival. Each player has their own.</summary>
    public sealed class Scenario
    {
        private static readonly ScenarioStep Guide = new ScenarioStep(Deed.OpensGuide, "Open your guide book", "Press G. It only holds what you have seen yourself. G closes it again.");
        private static readonly ScenarioStep House = new ScenarioStep(Deed.ReachesHouse, "Find a house", "The ring on the map (M) shows the nearest one. Crouch with C, and they notice you late.");
        private static readonly ScenarioStep Night = new ScenarioStep(Deed.Sleeps, "Live through the first night", "After dark, close the doors and press E at a bed. Not hungry, not thirsty, and none of them near.");

        // In the order of ArrivalKind.
        private static readonly (string Name, ScenarioStep[] Steps)[] All =
        {
            ("Flight 417", new[]
            {
                Guide,
                new ScenarioStep(Deed.TakesWeapon, "Pick up the crash axe", "It lies at your feet. Stand over it and press E."),
                new ScenarioStep(Deed.TreatsWound, "Look after your leg", "The bandages and the splint lie around you and in the wreck. Then press H and click on the leg."),
                new ScenarioStep(Deed.Kills, "One passenger still moves", "That is no survivor. Left button strikes, right button is a strong blow. Hit, and step back."),
                new ScenarioStep(Deed.MakesBag, "Make a bag", "Search the luggage with E for cloth, then press T. Three pieces make a small bag."),
                House,
                Night
            }),
            ("Nine days at sea", new[]
            {
                Guide,
                new ScenarioStep(Deed.TakesWeapon, "Pick up the crowbar", "It lies in the sand next to you. Stand over it and press E."),
                new ScenarioStep(Deed.Kills, "The captain has left the cabin", "Whatever scratched at that door got in. Left button strikes, right button is a strong blow."),
                new ScenarioStep(Deed.Drinks, "Drink something", "The hold of the ship is open. Search the boxes with E, and click twice on a bottle."),
                new ScenarioStep(Deed.Dries, "Get dry", "Wet clothes make you cold, and then you cough. A roof helps, and a campfire (B) helps more."),
                House,
                new ScenarioStep(Deed.Eats, "Eat something", "Every kitchen had food once. Look into the fridge."),
                Night
            }),
            ("The third week", new[]
            {
                Guide,
                new ScenarioStep(Deed.TakesWeapon, "Pick up the fire extinguisher", "It lies at your feet. Stand over it and press E."),
                new ScenarioStep(Deed.Leaves, "Get away from the bunker", "Everything for miles has heard the blast. Shift runs, Ctrl walks quietly."),
                new ScenarioStep(Deed.Kills, "Somebody from the laboratory followed you", "Yesterday you made coffee for them. Left button strikes, right button is a strong blow."),
                new ScenarioStep(Deed.OpensMap, "Find out where you are", "Press M. A click sets a mark of your own."),
                House,
                new ScenarioStep(Deed.FindsBetterWeapon, "Find a better weapon", "Sheds have axes. The police, checkpoints and dead cops have guns."),
                Night
            })
        };

        /// <param name="kind">How the player came here.</param>
        /// <param name="index">The step it goes on with, in a saved game.</param>
        public Scenario(ArrivalKind kind, int index = 0)
        {
            Kind = kind;
            Index = Math.Max(0, Math.Min(index, Steps.Count));
        }

        public ArrivalKind Kind { get; }
        public int Index { get; private set; }
        public string Name => All[(int)Kind].Name;
        public IReadOnlyList<ScenarioStep> Steps => All[(int)Kind].Steps;
        public bool IsOver => Index >= Steps.Count;

        /// <summary>Only while it is not over.</summary>
        public ScenarioStep Current => Steps[Index];

        /// <summary>Goes on when the current step is done.</summary>
        /// <param name="isDone">Whether the player has done something.</param>
        /// <returns>Whether there is another step now, or the end.</returns>
        public bool Advance(Func<Deed, bool> isDone)
        {
            if (IsOver || !isDone(Current.Deed)) return false;
            Index++;
            return true;
        }
    }
}

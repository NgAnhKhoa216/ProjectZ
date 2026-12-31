using System;

namespace ProjectZ.Core
{
    /// <summary>What somebody was before, only in co-op. The number is used in messages.</summary>
    public enum Role : byte
    {
        None,
        Police,
        Doctor,
        Mechanic,
        Scavenger,
        Firefighter,
        Hunter
    }

    /// <summary>What a role changes. Every number is a factor, and 1 changes nothing.</summary>
    public sealed class RoleTraits
    {
        private static readonly RoleTraits[] All =
        {
            new RoleTraits("Survivor", "", "", ""),
            new RoleTraits("Police officer", "Starts with a pistol and 24 rounds", "Reloads 30% faster, guns do 10% more damage", "Bandages 25% slower")
                { Reload = 1.43f, Gun = 1.1f, Treat = 1.25f },
            new RoleTraits("Doctor", "Starts with a big medical kit for three uses", "Treats twice as fast, medicine gives 40% more health", "Hits 20% weaker with melee weapons")
                { Treat = 0.5f, Healing = 1.4f, Melee = 0.8f },
            new RoleTraits("Mechanic", "Starts with a wrench and scrap", "Repairs cars three times as fast and twice as well", "Sprints 8% slower")
                { Repair = 0.33f, RepairShare = 2f, Sprint = 0.92f },
            new RoleTraits("Scavenger", "Starts with a survival knife", "Searches 45% faster, sprints 12% faster", "15 less health")
                { Search = 0.55f, Sprint = 1.12f, Health = -15f },
            new RoleTraits("Firefighter", "Starts with an axe", "Fire hurts a third, 12% more melee damage", "Gets hungry and thirsty 25% faster")
                { Fire = 0.34f, Melee = 1.12f, Needs = 1.25f },
            new RoleTraits("Hunter", "Starts with a hunting rifle and 10 rounds", "Noticed 25% later, guns hit closer to the middle", "Reloads 15% slower")
                { Detect = 0.75f, Spread = 0.7f, Reload = 0.87f }
        };

        public const int Count = 7;

        private RoleTraits(string name, string special, string pros, string cons)
        {
            Name = name;
            Special = special;
            Pros = pros;
            Cons = cons;
        }

        public string Name { get; }
        public string Special { get; }
        public string Pros { get; }
        public string Cons { get; }

        /// <summary>How fast.</summary>
        public float Reload { get; private set; } = 1f;
        public float Sprint { get; private set; } = 1f;

        /// <summary>Of the damage.</summary>
        public float Gun { get; private set; } = 1f;
        public float Melee { get; private set; } = 1f;
        public float Fire { get; private set; } = 1f;

        /// <summary>Of the seconds it takes.</summary>
        public float Treat { get; private set; } = 1f;
        public float Search { get; private set; } = 1f;
        public float Repair { get; private set; } = 1f;

        /// <summary>Of what medicine and scrap restore.</summary>
        public float Healing { get; private set; } = 1f;
        public float RepairShare { get; private set; } = 1f;
        public float Needs { get; private set; } = 1f;

        /// <summary>Of the distance at which somebody is noticed.</summary>
        public float Detect { get; private set; } = 1f;
        public float Spread { get; private set; } = 1f;

        /// <summary>On top of the usual health.</summary>
        public float Health { get; private set; }

        /// <summary>An unknown number, from a message, changes nothing.</summary>
        public static RoleTraits Of(Role role) => All[(int)role < All.Length ? (int)role : 0];
    }
}

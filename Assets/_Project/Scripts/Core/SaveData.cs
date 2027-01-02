using System;
using System.Collections.Generic;

namespace ProjectZ.Core
{
    /// <summary>
    /// A saved game, as plain fields that Unity turns into JSON. Items and weapons are numbers in the
    /// content catalog. A new field is 0 or empty in an old file. Raise the version only when old files
    /// cannot be read any more.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version;
        public string scene;
        public int day;
        public float hour;
        public int kills;

        /// <summary>From the middle to the east and west edge. 0 in a file from before the map got this large.</summary>
        public float townSize;

        /// <summary>Which buildings stood there. 0 in a file from before all of them were built anew.</summary>
        public int townPlan;

        /// <summary>Raise it when buildings change, so that nobody wakes up inside of a wall.</summary>
        public const int CurrentTownPlan = 4;
        public WeatherKind weather;
        public float weatherLeft;
        public float snow;
        public Difficulty difficulty;

        /// <summary>What the host's player has seen of the map.</summary>
        public string explored = "";

        /// <summary>The way of the host's player through the first hours: the arrival plus 1, or 0 without one, and the step.</summary>
        public byte scenario;
        public int scenarioStep;

        /// <summary>None in Endless Survival.</summary>
        public StoryStage storyStage;
        public byte storyParts;
        public float storyLeft;

        /// <summary>The boxes in which the parts of the radio are.</summary>
        public List<PlaceSave> storyHiding = new List<PlaceSave>();

        /// <summary>The one who plays at the computer with the file. In co-op the host, with 0 health when dead.</summary>
        public PlayerSave player = new PlayerSave();

        /// <summary>The living others of a co-op game, also those who left it.</summary>
        public List<PlayerSave> team = new List<PlayerSave>();
        public List<StructureSave> structures = new List<StructureSave>();
        public List<LootSave> loot = new List<LootSave>();
        public List<StackSave> drops = new List<StackSave>();
        public List<PlaceSave> brokenWindows = new List<PlaceSave>();
        public List<PlaceSave> felledTrees = new List<PlaceSave>();
        public List<PlaceSave> marks = new List<PlaceSave>();

        /// <summary>In the order of their numbers. Empty in a file from before the town had cars.</summary>
        public List<CarSave> cars = new List<CarSave>();

        /// <summary>
        /// Finds a teammate by name and takes them out of the list, so that two with the same name get one
        /// each. Null for somebody new.
        /// </summary>
        public PlayerSave TakeTeammate(string name)
        {
            int index = team.FindIndex(saved => string.Equals(saved.name, name, StringComparison.OrdinalIgnoreCase));
            if (index < 0) return null;
            PlayerSave found = team[index];
            team.RemoveAt(index);
            return found;
        }
    }

    [Serializable]
    public struct PlaceSave
    {
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public sealed class PlayerSave
    {
        /// <summary>Empty when played alone.</summary>
        public string name = "";
        public PlaceSave place;
        public float health;
        public float maxHealth;
        public float hunger;
        public float thirst;
        public int level = 1;
        public int points;

        /// <summary>One for every slot of the bag, also for an empty one.</summary>
        public List<StackSave> slots = new List<StackSave>();
        public List<WeaponSave> weapons = new List<WeaponSave>();
        public int currentWeapon;

        /// <summary>One for every part of the body, or none in an older file.</summary>
        public List<Wound> wounds = new List<Wound>();
        public float painRelief;
        public bool isDown;
        public float downLeft;
        public int downCount;
        public int lastRounds;
        public float wetness;

        /// <summary>0 in an older file.</summary>
        public float bodyTemperature;
        public float sickness;
        public Gear worn;

        /// <summary>In the order of Skill, or none in an older file.</summary>
        public List<byte> skills = new List<byte>();
    }

    [Serializable]
    public struct CarSave
    {
        public PlaceSave place;
        public float yaw;
        public float fuel;
        public float health;
        public float glassDamage;
    }

    [Serializable]
    public struct StackSave
    {
        public byte item;
        public int count;

        /// <summary>Only for something on the ground.</summary>
        public PlaceSave place;
    }

    [Serializable]
    public struct WeaponSave
    {
        public byte weapon;

        /// <summary>Rounds in the magazine, or hits until it breaks.</summary>
        public int left;
    }

    [Serializable]
    public struct StructureSave
    {
        public byte type;
        public float x;
        public float z;
        public byte turn;
        public bool isOpen;

        /// <summary>From 0 to 1.</summary>
        public float health;

        /// <summary>Of a storage box. Can be null.</summary>
        public List<StackSave> contents;
    }

    /// <summary>A box to search. It is found by its place, so a changed town only loses the changed boxes.</summary>
    [Serializable]
    public sealed class LootSave
    {
        public PlaceSave place;
        public List<StackSave> contents = new List<StackSave>();
        public float restockLeft;
        public bool isSearched;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ProjectZ.Core.Lan
{
    public enum BuildAction : byte
    {
        None,
        Place,
        Repair,
        TakeDown
    }

    /// <summary>What a guest wants to do. It never carries results, because the host decides those.</summary>
    public struct InputMessage
    {
        /// <summary>Marks a value of UseSlot, DiscardSlot or Craft as not used.</summary>
        public const sbyte None = -1;

        public uint Sequence;
        public float MoveX, MoveZ;
        /// <summary>Holds the weapon in the way.</summary>
        public bool Block;
        public float AimX, AimY, AimZ;
        public bool Sprint, Crouch, Light, Jump, Walk, Fire, Reload, Interact, Aim;
        public sbyte UseSlot, DiscardSlot, Craft, SwitchWeapon;

        /// <summary>The part of the body that UseSlot is for.</summary>
        public sbyte TreatPart;

        /// <summary>Slots of the bag and of the open storage box to move to the other side.</summary>
        public sbyte StoreSlot, TakeSlot;

        /// <summary>Something goes from this ItemPlace to that one.</summary>
        public sbyte MoveFrom, MoveTo;
        public bool CloseBox;

        /// <summary>The skill to use a point on.</summary>
        public sbyte RaiseSkill;

        public BuildAction Build;

        /// <summary>What to place, where, and turned by how many steps of 45 degrees.</summary>
        public byte BuildType;
        public float BuildX, BuildZ;
        public byte BuildTurn;

        /// <summary>Which structure to repair or take down.</summary>
        public ushort BuildTarget;

        public static InputMessage Idle => new InputMessage { UseSlot = None, DiscardSlot = None, Craft = None, TreatPart = None,
            StoreSlot = None, TakeSlot = None, MoveFrom = None, MoveTo = None, RaiseSkill = None };
    }

    /// <summary>What teammates see of somebody's wounds, and can help with.</summary>
    [Flags]
    public enum PlayerCondition : uint
    {
        None = 0,
        Down = 1,
        Treating = 2,
        LimpsLeft = 4,
        LimpsRight = 8,
        Bleeding = 16,
        NeedsBandage = 32,
        NeedsDisinfectant = 64,
        NeedsSplint = 128,
        Sleeping = 256,

        /// <summary>Searching something on the ground.</summary>
        Kneeling = 512,
        HurtsHead = 1024,
        HurtsChest = 2048,
        HurtsBelly = 4096,
        HurtsArmLeft = 8192,
        HurtsArmRight = 16384,

        /// <summary>Together the number of the bag, from 0 to 3.</summary>
        BagLow = 32768,
        BagHigh = 65536,
        Vest = 131072,
        Helmet = 262144,
        Refueling = 524288,
        Repairing = 1048576,
        Burning = 2097152,

        /// <summary>Sits in a bear trap.</summary>
        Trapped = 4194304,
        OnLadder = 8388608,

        /// <summary>Holds the weapon in the way.</summary>
        Guarding = 16777216,
        Staggered = 33554432,
        Fallen = 67108864
    }

    /// <summary>What somebody does at a car.</summary>
    public enum PlayerWork : byte
    {
        None,
        Refueling,
        Repairing,

        /// <summary>A leg out of a bear trap.</summary>
        Freeing
    }

    /// <summary>Short messages to one player.</summary>
    public enum PlayerNotice : byte
    {
        BagFull,
        NotTired,
        Danger,
        StillBleeding,
        BedTaken,
        NoWood,
        NoCar,
        CarIsFine,
        TooManyZombies,
        TooHungry,
        TooThirsty,
        TooColdToSleep,
        BearTrap,
        Poisoned,
        GetOutFirst,
        OnFire
    }

    /// <summary>One player as everyone sees them.</summary>
    public struct PlayerSnapshot
    {
        /// <summary>Place in the list the game started with.</summary>
        public byte Index;

        /// <summary>Last input of this player that the host has used.</summary>
        public uint Sequence;

        public float X, Y, Z, Yaw;
        public bool IsCrouching, IsLightOn, IsClimbing, IsVaulting, IsSearching, IsAirborne, IsAiming, IsReloading;
        public PlayerCondition Condition;
        public float Health, MaxHealth;

        /// <summary>Catalog id of the weapon in hand.</summary>
        public byte Weapon;

        /// <summary>Catalog id of what is being eaten, drunk or applied, or 0.</summary>
        public byte UsedItem;
    }

    /// <summary>One zombie, alive or lying dead.</summary>
    public struct ZombieSnapshot
    {
        public ushort Id;
        public byte Type;
        public float X, Y, Z, Yaw;
        public ZombieState State;

        /// <summary>From 0 to 1. For a dead one: 1 while there is still something to take.</summary>
        public float Health;
        public LostParts Lost;
        public bool IsBurning;
    }

    /// <summary>
    /// The zombies and animals of one moment. A large crowd comes in several parts, because only so many
    /// fit into one packet.
    /// </summary>
    public sealed class CrowdSnapshot
    {
        public uint Tick;

        /// <summary>Counted from 0, and how many there are.</summary>
        public byte Part, Parts = 1;
        public readonly List<ZombieSnapshot> Zombies = new List<ZombieSnapshot>();
    }

    /// <summary>Everything that moves, sent many times a second. A lost one is replaced by the next.</summary>
    public sealed class WorldSnapshot
    {
        public uint Tick;
        public int Day = 1;
        public float Hour;
        public int Kills;

        /// <summary>Goes up with every horde, which comes from this direction in steps of 45 degrees.</summary>
        public byte Hordes, HordeDirection;
        public WeatherKind Weather;

        /// <summary>What lies on the ground, from 0 to 1.</summary>
        public float Snow;
        public Difficulty Difficulty;

        /// <summary>How everybody came here, in the first moments of a new game. 0 afterwards.</summary>
        public byte Arrival;

        /// <summary>See Story.</summary>
        public StoryStage Story;
        public byte StoryParts;
        public float StoryLeft;

        /// <summary>Goes up with every lightning.</summary>
        public byte Strikes;

        /// <summary>Which part of the three lists below it carries, see GameMessages.PartOf. The rest is empty.</summary>
        public byte Part;

        /// <summary>One bit per loot box, set when it is empty.</summary>
        public readonly ulong[] EmptyLoot = new ulong[GameMessages.MaxLootBoxes / 64];

        /// <summary>One bit per window, set when its glass is broken.</summary>
        public readonly ulong[] BrokenWindows = new ulong[GameMessages.MaxWindows / 64];
        public readonly ulong[] FelledTrees = new ulong[GameMessages.MaxTrees / 64];

        public readonly List<PlayerSnapshot> Players = new List<PlayerSnapshot>();
        public readonly List<CarSnapshot> Cars = new List<CarSnapshot>();
    }

    /// <summary>A car at one moment, with the players in it.</summary>
    public struct CarSnapshot
    {
        public const int Seats = 4;

        public float X, Z, Yaw, Speed;

        /// <summary>From 0 to 1.</summary>
        public float Fuel, Health;
        public bool IsLightOn, IsGlassBroken;

        /// <summary>Three bits for each seat: the index of the player and 1, or 0 when it is free.</summary>
        public ushort Riders;

        /// <summary>The index of the player in a seat, or -1.</summary>
        public int RiderIn(int seat) => ((Riders >> (seat * 3)) & 7) - 1;

        public void SetRider(int seat, int player) => Riders |= (ushort)((player + 1) << (seat * 3));
    }

    public struct SlotState
    {
        public byte Item;
        public ushort Count;
    }

    public struct WeaponState
    {
        public byte Weapon;

        /// <summary>Rounds in the magazine, or hits until it breaks.</summary>
        public ushort Left;

        public bool IsReloading;
    }

    /// <summary>What only the player it belongs to needs to know.</summary>
    public sealed class OwnerState
    {
        public float Stamina, Hunger, Thirst;
        public bool IsExhausted;
        public ushort Level = 1;
        public int Points;

        /// <summary>In the order of Skill.</summary>
        public readonly byte[] Skills = new byte[Core.Skills.Count];

        /// <summary>Goes up with every notice, so that the same one can come twice.</summary>
        public byte NoticeCount;
        public PlayerNotice Notice;

        /// <summary>How far the search of a box is, from 0 to 1.</summary>
        public float SearchProgress;
        public bool IsTreating;
        public PlayerWork Work;
        public bool HasPainRelief;
        public bool IsDown;
        public float DownLeft;
        public byte LastRounds;

        /// <summary>See BodyHeat.</summary>
        public float Wetness, BodyTemperature, Sickness;
        public bool IsSleeping;

        /// <summary>How firmly the player stands, and seconds until that changes.</summary>
        public Footing Footing;
        public float FootingLeft;
        public Gear Worn;

        /// <summary>What is in the storage box that this player has open, or null.</summary>
        public List<SlotState> Box;

        /// <summary>One for each part of the body, without the seconds, which only the host needs.</summary>
        public readonly Wound[] Wounds = new Wound[Core.Wounds.PartCount];

        public byte CurrentWeapon;
        public readonly List<SlotState> Slots = new List<SlotState>();
        public readonly List<WeaponState> Weapons = new List<WeaponState>();
    }

    /// <summary>A stack of items on the ground.</summary>
    public struct DropState
    {
        public ushort Id;
        public byte Item;
        public ushort Count;
        public float X, Y, Z;
    }

    /// <summary>Something players built.</summary>
    public struct StructureState
    {
        public ushort Id;
        public byte Type;
        public float X, Z;

        /// <summary>Steps of 45 degrees.</summary>
        public byte Turn;

        /// <summary>Only for doors.</summary>
        public bool IsOpen;

        /// <summary>Whether a door was last moved carefully.</summary>
        public bool IsQuiet;

        /// <summary>From 0 to 1.</summary>
        public float Health;
    }

    public enum ActionKind : byte
    {
        Shot,
        Swing,
        UseItem,
        Craft,
        Cough,

        /// <summary>A car knocked over a prop. Player and Subject are its number, and the line is its speed.</summary>
        Knock,

        /// <summary>A zombie beats on a window. Player and Subject are its number.</summary>
        Beat,

        /// <summary>A car hit something hard. Player is its number, Subject the kind, and the line starts there.</summary>
        Crash,

        /// <summary>An axe hits a tree. Player and Subject are its number, FromX is 1 when it falls, and the line is the direction.</summary>
        Chop,

        /// <summary>Something flies. Subject is the item, and the line goes from the hand to the place where it lands.</summary>
        Throw
    }

    /// <summary>Something a player did that others can see or hear.</summary>
    public struct ActionMessage
    {
        public byte Player;
        public ActionKind Kind;

        /// <summary>Catalog id of the used item, or place of the crafted recipe.</summary>
        public byte Subject;

        /// <summary>Line of a shot.</summary>
        public float FromX, FromY, FromZ, ToX, ToY, ToZ;
    }

    /// <summary>Writes and reads the messages of a running game, with the same guarantees as LanMessages.</summary>
    public static class GameMessages
    {
        /// <summary>Keeps one part of a crowd within one unreliable packet.</summary>
        public const int ZombiesPerPacket = 90;

        /// <summary>With the doors of the town.</summary>
        public const int MaxStructures = 1500;

        /// <summary>Netcode takes no longer message, so the list is sent in parts.</summary>
        public const int StructuresPerMessage = 700;

        /// <summary>Keeps the list of dropped items within one packet.</summary>
        public const int MaxDrops = 100;

        /// <summary>One bit each in WorldSnapshot.BrokenWindows.</summary>
        public const int MaxWindows = 1280;

        /// <summary>One bit each in WorldSnapshot.FelledTrees.</summary>
        public const int MaxTrees = 3072;

        /// <summary>One bit each in WorldSnapshot.EmptyLoot.</summary>
        public const int MaxLootBoxes = 6144;

        public const int MaxCars = 32;

        /// <summary>A snapshot carries only one of so many parts of the three lists of bits, in turns.</summary>
        public const int WorldParts = 4;

        /// <summary>The part of a list of this length that belongs to one of the turns.</summary>
        public static (int From, int To) PartOf(int length, int part) => (length * part / WorldParts, length * (part + 1) / WorldParts);
        private const float CarYawSteps = 100f;
        private const float CarSpeedSteps = 6f;

        /// <summary>In metres per second. Has to fit in one byte with these steps, and no vehicle is faster.</summary>
        public const float MaxCarSpeed = 21f;

        /// <summary>Above the three bits for each seat.</summary>
        private const int CarLight = 1 << (CarSnapshot.Seats * 3);
        private const int CarGlass = CarLight << 1;

        /// <summary>Shares a byte with the direction, which only needs the lower bits.</summary>
        private const byte OpenDoor = 128;
        private const byte QuietDoor = 64;

        /// <summary>The same byte also has the type. shortcut: only 8 types and 8 directions fit, add a byte for a ninth.</summary>
        private const int TypeShift = 3;

        // Two centimetres, so that two bytes reach 655 m from the middle of the town.
        private const float StepsPerMetre = 50f;
        // Height of a zombie in one byte.
        private const float HeightSteps = 20f;
        private const float MaxHeight = 255f / HeightSteps;

        private const float YawSteps = 256f / 360f;

        public static byte[] WriteInput(in InputMessage message)
        {
            InputMessage input = message;
            return LanMessages.Write(LanMessages.Kind.Input, writer =>
            {
                writer.Write(input.Sequence);
                writer.Write(input.MoveX);
                writer.Write(input.MoveZ);
                writer.Write(input.AimX);
                writer.Write(input.AimY);
                writer.Write(input.AimZ);
                writer.Write((byte)((input.Sprint ? 1 : 0) | (input.Crouch ? 2 : 0) | (input.Fire ? 4 : 0)
                    | (input.Reload ? 8 : 0) | (input.Interact ? 16 : 0)
                    | (input.Light ? 32 : 0) | (input.Jump ? 64 : 0) | (input.Walk ? 128 : 0)));
                writer.Write((byte)((input.Aim ? 1 : 0) | (input.Block ? 2 : 0)));
                writer.Write(input.UseSlot);
                writer.Write(input.DiscardSlot);
                writer.Write(input.Craft);
                writer.Write(input.SwitchWeapon);
                writer.Write(input.TreatPart);
                writer.Write(input.StoreSlot);
                writer.Write(input.TakeSlot);
                writer.Write(input.MoveFrom);
                writer.Write(input.MoveTo);
                writer.Write(input.CloseBox);
                writer.Write(input.RaiseSkill);
                writer.Write((byte)input.Build);
                writer.Write(input.BuildType);
                writer.Write(input.BuildX);
                writer.Write(input.BuildZ);
                writer.Write(input.BuildTurn);
                writer.Write(input.BuildTarget);
            });
        }

        public static bool TryReadInput(byte[] bytes, out InputMessage input)
        {
            var read = new InputMessage();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.Input, reader =>
            {
                read.Sequence = reader.ReadUInt32();
                read.MoveX = ReadFinite(reader);
                read.MoveZ = ReadFinite(reader);
                read.AimX = ReadFinite(reader);
                read.AimY = ReadFinite(reader);
                read.AimZ = ReadFinite(reader);
                byte flags = reader.ReadByte();
                read.Sprint = (flags & 1) != 0;
                read.Crouch = (flags & 2) != 0;
                read.Fire = (flags & 4) != 0;
                read.Reload = (flags & 8) != 0;
                read.Interact = (flags & 16) != 0;
                read.Light = (flags & 32) != 0;
                read.Jump = (flags & 64) != 0;
                read.Walk = (flags & 128) != 0;
                byte hands = reader.ReadByte();
                read.Aim = (hands & 1) != 0;
                read.Block = (hands & 2) != 0;
                read.UseSlot = reader.ReadSByte();
                read.DiscardSlot = reader.ReadSByte();
                read.Craft = reader.ReadSByte();
                read.SwitchWeapon = reader.ReadSByte();
                read.TreatPart = reader.ReadSByte();
                read.StoreSlot = reader.ReadSByte();
                read.TakeSlot = reader.ReadSByte();
                read.MoveFrom = reader.ReadSByte();
                read.MoveTo = reader.ReadSByte();
                read.CloseBox = reader.ReadBoolean();
                read.RaiseSkill = reader.ReadSByte();
                if (read.RaiseSkill < InputMessage.None || read.RaiseSkill >= Skills.Count) throw new FormatException("No such skill");
                if (read.TreatPart < InputMessage.None || read.TreatPart >= Wounds.PartCount) throw new FormatException("No such part");
                read.Build = (BuildAction)reader.ReadByte();
                if (read.Build > BuildAction.TakeDown) throw new FormatException("Unknown build action");
                read.BuildType = reader.ReadByte();
                read.BuildX = ReadFinite(reader);
                read.BuildZ = ReadFinite(reader);
                read.BuildTurn = reader.ReadByte();
                read.BuildTarget = reader.ReadUInt16();
            });
            input = ok ? read : InputMessage.Idle;
            return ok;
        }

        public static byte[] WriteWorld(WorldSnapshot world) => LanMessages.Write(LanMessages.Kind.World, writer =>
        {
            writer.Write(world.Tick);
            writer.Write((ushort)world.Day);
            writer.Write(world.Hour);
            writer.Write(world.Kills);
            writer.Write(world.Part);
            foreach (ulong[] list in new[] { world.EmptyLoot, world.BrokenWindows, world.FelledTrees })
            {
                (int from, int to) = PartOf(list.Length, world.Part);
                for (int i = from; i < to; i++) writer.Write(list[i]);
            }

            writer.Write(world.Hordes);
            writer.Write(world.HordeDirection);
            writer.Write((byte)world.Weather);
            writer.Write(PackShare(world.Snow));
            writer.Write((byte)world.Difficulty);
            writer.Write(world.Arrival);
            writer.Write(world.Strikes);
            writer.Write((byte)world.Story);
            writer.Write(world.StoryParts);
            writer.Write(world.StoryLeft);

            writer.Write((byte)world.Players.Count);
            foreach (PlayerSnapshot player in world.Players)
            {
                writer.Write(player.Index);
                writer.Write(player.Sequence);
                writer.Write(player.X);
                writer.Write(player.Y);
                writer.Write(player.Z);
                writer.Write(PackYaw(player.Yaw));
                writer.Write((byte)((player.IsCrouching ? 1 : 0) | (player.IsLightOn ? 2 : 0)
                    | (player.IsClimbing ? 4 : 0) | (player.IsSearching ? 8 : 0) | (player.IsVaulting ? 16 : 0)
                    | (player.IsAirborne ? 32 : 0) | (player.IsAiming ? 64 : 0) | (player.IsReloading ? 128 : 0)));
                writer.Write((uint)player.Condition);
                writer.Write(player.Health);
                writer.Write(player.MaxHealth);
                writer.Write(player.Weapon);
                writer.Write(player.UsedItem);
            }

            writer.Write((byte)Math.Min(world.Cars.Count, MaxCars));
            foreach (CarSnapshot car in world.Cars.Take(MaxCars))
            {
                writer.Write((short)Math.Round(car.X * StepsPerMetre));
                writer.Write((short)Math.Round(car.Z * StepsPerMetre));
                writer.Write((ushort)Math.Round((car.Yaw % 360f + 360f) % 360f * CarYawSteps));
                writer.Write((sbyte)Math.Round(Math.Max(-MaxCarSpeed, Math.Min(MaxCarSpeed, car.Speed)) * CarSpeedSteps));
                writer.Write(PackShare(car.Fuel));
                writer.Write(PackShare(car.Health));
                writer.Write((ushort)(car.Riders | (car.IsLightOn ? CarLight : 0) | (car.IsGlassBroken ? CarGlass : 0)));
            }
        });

        public static byte[] WriteCrowd(CrowdSnapshot crowd) => LanMessages.Write(LanMessages.Kind.Crowd, writer =>
        {
            writer.Write(crowd.Tick);
            writer.Write(crowd.Part);
            writer.Write(crowd.Parts);
            int count = Math.Min(crowd.Zombies.Count, ZombiesPerPacket);
            writer.Write((byte)count);
            for (int i = 0; i < count; i++)
            {
                ZombieSnapshot zombie = crowd.Zombies[i];
                writer.Write(zombie.Id);
                writer.Write(zombie.Type);
                writer.Write((short)Math.Round(zombie.X * StepsPerMetre));
                writer.Write((short)Math.Round(zombie.Z * StepsPerMetre));
                writer.Write((byte)Math.Round(Math.Max(0f, Math.Min(zombie.Y, MaxHeight)) * HeightSteps));
                writer.Write(PackYaw(zombie.Yaw));
                writer.Write((byte)((byte)zombie.State | (zombie.IsBurning ? BurningBit : 0)));
                writer.Write(PackShare(zombie.Health));
                writer.Write((byte)zombie.Lost);
            }
        });

        public static bool TryReadCrowd(byte[] bytes, out CrowdSnapshot crowd)
        {
            var read = new CrowdSnapshot();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.Crowd, reader =>
            {
                read.Tick = reader.ReadUInt32();
                read.Part = reader.ReadByte();
                read.Parts = reader.ReadByte();
                if (read.Part >= read.Parts || read.Parts > 32) throw new FormatException("No such part of a crowd");
                int zombies = ReadCount(reader, ZombiesPerPacket);
                for (int i = 0; i < zombies; i++)
                {
                    read.Zombies.Add(new ZombieSnapshot
                    {
                        Id = reader.ReadUInt16(),
                        Type = reader.ReadByte(),
                        X = reader.ReadInt16() / StepsPerMetre,
                        Z = reader.ReadInt16() / StepsPerMetre,
                        Y = reader.ReadByte() / HeightSteps,
                        Yaw = reader.ReadByte() / YawSteps,
                        State = ReadState(reader, out bool isBurning),
                        IsBurning = isBurning,
                        Health = reader.ReadByte() / 255f,
                        Lost = (LostParts)reader.ReadByte()
                    });
                }
            });
            crowd = ok ? read : null;
            return ok;
        }

        public static bool TryReadWorld(byte[] bytes, out WorldSnapshot world)
        {
            var read = new WorldSnapshot();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.World, reader =>
            {
                read.Tick = reader.ReadUInt32();
                read.Day = Math.Max(1, (int)reader.ReadUInt16());
                read.Hour = ReadFinite(reader);
                read.Kills = reader.ReadInt32();
                read.Part = reader.ReadByte();
                if (read.Part >= WorldParts) throw new FormatException("Unknown part of the world");
                foreach (ulong[] list in new[] { read.EmptyLoot, read.BrokenWindows, read.FelledTrees })
                {
                    (int from, int to) = PartOf(list.Length, read.Part);
                    for (int i = from; i < to; i++) list[i] = reader.ReadUInt64();
                }

                read.Hordes = reader.ReadByte();
                read.HordeDirection = reader.ReadByte();
                read.Weather = (WeatherKind)reader.ReadByte();
                if (read.Weather > WeatherKind.Blizzard) throw new FormatException("Unknown weather");
                read.Snow = reader.ReadByte() / 255f;
                read.Difficulty = (Difficulty)reader.ReadByte();
                if (read.Difficulty > Difficulty.Nightmare) throw new FormatException("Unknown difficulty");
                read.Arrival = reader.ReadByte();
                read.Strikes = reader.ReadByte();
                read.Story = (StoryStage)reader.ReadByte();
                if (read.Story > StoryStage.Rescued) throw new FormatException("Unknown part of the story");
                read.StoryParts = reader.ReadByte();
                read.StoryLeft = ReadFinite(reader);

                int players = ReadCount(reader, LanProtocol.MaxPlayers);
                for (int i = 0; i < players; i++)
                {
                    var player = new PlayerSnapshot
                    {
                        Index = reader.ReadByte(),
                        Sequence = reader.ReadUInt32(),
                        X = ReadFinite(reader),
                        Y = ReadFinite(reader),
                        Z = ReadFinite(reader),
                        Yaw = reader.ReadByte() / YawSteps
                    };
                    byte does = reader.ReadByte();
                    player.IsCrouching = (does & 1) != 0;
                    player.IsLightOn = (does & 2) != 0;
                    player.IsClimbing = (does & 4) != 0;
                    player.IsSearching = (does & 8) != 0;
                    player.IsVaulting = (does & 16) != 0;
                    player.IsAirborne = (does & 32) != 0;
                    player.IsAiming = (does & 64) != 0;
                    player.IsReloading = (does & 128) != 0;
                    player.Condition = (PlayerCondition)reader.ReadUInt32();
                    player.Health = ReadFinite(reader);
                    player.MaxHealth = ReadFinite(reader);
                    player.Weapon = reader.ReadByte();
                    player.UsedItem = reader.ReadByte();
                    read.Players.Add(player);
                }

                int cars = ReadCount(reader, MaxCars);
                for (int i = 0; i < cars; i++)
                {
                    var car = new CarSnapshot
                    {
                        X = reader.ReadInt16() / StepsPerMetre,
                        Z = reader.ReadInt16() / StepsPerMetre,
                        Yaw = reader.ReadUInt16() / CarYawSteps,
                        Speed = reader.ReadSByte() / CarSpeedSteps,
                        Fuel = reader.ReadByte() / 255f,
                        Health = reader.ReadByte() / 255f
                    };
                    ushort riders = reader.ReadUInt16();
                    car.IsLightOn = (riders & CarLight) != 0;
                    car.IsGlassBroken = (riders & CarGlass) != 0;
                    car.Riders = (ushort)(riders & (CarLight - 1));
                    read.Cars.Add(car);
                }
            });
            world = ok ? read : null;
            return ok;
        }

        public static byte[] WriteOwner(OwnerState state) => LanMessages.Write(LanMessages.Kind.Owner, writer =>
        {
            writer.Write(state.Stamina);
            writer.Write(state.IsExhausted);
            writer.Write(state.Hunger);
            writer.Write(state.Thirst);
            writer.Write(state.Level);
            writer.Write(state.Points);
            writer.Write(state.Skills);
            writer.Write(state.NoticeCount);
            writer.Write((byte)state.Notice);
            writer.Write(PackShare(state.SearchProgress));
            writer.Write(state.IsTreating);
            writer.Write((byte)state.Work);
            writer.Write(state.HasPainRelief);
            writer.Write(state.IsDown);
            writer.Write(state.DownLeft);
            writer.Write(state.LastRounds);
            writer.Write(state.Wetness);
            writer.Write(state.BodyTemperature);
            writer.Write(state.Sickness);
            writer.Write(state.IsSleeping);
            writer.Write((byte)state.Footing);
            writer.Write(state.FootingLeft);
            writer.Write((byte)state.Worn);
            writer.Write(state.Box != null);
            if (state.Box != null) WriteSlots(writer, state.Box);
            foreach (Wound wound in state.Wounds)
            {
                writer.Write((byte)wound.kind);
                writer.Write((byte)((wound.isBleeding ? 1 : 0) | (wound.isBandaged ? 2 : 0) | (wound.isDirty ? 4 : 0)
                    | (wound.isDisinfected ? 8 : 0) | (wound.isSplinted ? 16 : 0)));
                writer.Write(PackShare(wound.infection));
            }

            WriteSlots(writer, state.Slots);

            writer.Write(state.CurrentWeapon);
            writer.Write((byte)state.Weapons.Count);
            foreach (WeaponState weapon in state.Weapons)
            {
                writer.Write(weapon.Weapon);
                writer.Write(weapon.Left);
                writer.Write(weapon.IsReloading);
            }
        });

        private static void WriteSlots(BinaryWriter writer, List<SlotState> slots)
        {
            writer.Write((byte)slots.Count);
            foreach (SlotState slot in slots)
            {
                writer.Write(slot.Item);
                writer.Write(slot.Count);
            }
        }

        private static void ReadSlots(BinaryReader reader, List<SlotState> slots)
        {
            int count = reader.ReadByte();
            for (int i = 0; i < count; i++)
            {
                slots.Add(new SlotState { Item = reader.ReadByte(), Count = reader.ReadUInt16() });
            }
        }

        public static bool TryReadOwner(byte[] bytes, out OwnerState state)
        {
            var read = new OwnerState();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.Owner, reader =>
            {
                read.Stamina = ReadFinite(reader);
                read.IsExhausted = reader.ReadBoolean();
                read.Hunger = ReadFinite(reader);
                read.Thirst = ReadFinite(reader);
                read.Level = reader.ReadUInt16();
                read.Points = reader.ReadInt32();
                for (int i = 0; i < read.Skills.Length; i++) read.Skills[i] = reader.ReadByte();
                read.NoticeCount = reader.ReadByte();
                read.Notice = (PlayerNotice)reader.ReadByte();
                read.SearchProgress = reader.ReadByte() / 255f;
                read.IsTreating = reader.ReadBoolean();
                read.Work = (PlayerWork)reader.ReadByte();
                read.HasPainRelief = reader.ReadBoolean();
                read.IsDown = reader.ReadBoolean();
                read.DownLeft = ReadFinite(reader);
                read.LastRounds = reader.ReadByte();
                read.Wetness = ReadFinite(reader);
                read.BodyTemperature = ReadFinite(reader);
                read.Sickness = ReadFinite(reader);
                read.IsSleeping = reader.ReadBoolean();
                read.Footing = (Footing)reader.ReadByte();
                if (read.Footing > Footing.Groggy) throw new FormatException("Unknown footing");
                read.FootingLeft = ReadFinite(reader);
                read.Worn = (Gear)reader.ReadByte();
                if (reader.ReadBoolean()) ReadSlots(reader, read.Box = new List<SlotState>());
                for (int i = 0; i < read.Wounds.Length; i++)
                {
                    var kind = (WoundKind)reader.ReadByte();
                    if (kind > WoundKind.Fracture) throw new FormatException("Unknown wound");
                    byte flags = reader.ReadByte();
                    read.Wounds[i] = new Wound
                    {
                        kind = kind, isBleeding = (flags & 1) != 0, isBandaged = (flags & 2) != 0,
                        isDirty = (flags & 4) != 0, isDisinfected = (flags & 8) != 0, isSplinted = (flags & 16) != 0,
                        infection = reader.ReadByte() / 255f
                    };
                }

                ReadSlots(reader, read.Slots);

                read.CurrentWeapon = reader.ReadByte();
                int weapons = reader.ReadByte();
                for (int i = 0; i < weapons; i++)
                {
                    read.Weapons.Add(new WeaponState
                    {
                        Weapon = reader.ReadByte(),
                        Left = reader.ReadUInt16(),
                        IsReloading = reader.ReadBoolean()
                    });
                }

                if (read.CurrentWeapon >= weapons) throw new FormatException("No such weapon");
            });
            state = ok ? read : null;
            return ok;
        }

        /// <param name="structures">All of them.</param>
        /// <returns>One message for each part. They have to arrive in order.</returns>
        public static IEnumerable<byte[]> WriteStructures(IReadOnlyList<StructureState> structures)
        {
            int parts = Math.Max(1, (structures.Count + StructuresPerMessage - 1) / StructuresPerMessage);
            for (int part = 0; part < parts; part++) yield return WriteStructures(structures, part * StructuresPerMessage, part == parts - 1);
        }

        private static byte[] WriteStructures(IReadOnlyList<StructureState> structures, int from, bool isLast) =>
            LanMessages.Write(LanMessages.Kind.Structures, writer =>
            {
                int count = Math.Min(StructuresPerMessage, structures.Count - from);
                writer.Write(from == 0);
                writer.Write(isLast);
                writer.Write((ushort)count);
                for (int i = from; i < from + count; i++)
                {
                    StructureState structure = structures[i];
                    writer.Write(structure.Id);
                    writer.Write((short)Math.Round(structure.X * StepsPerMetre));
                    writer.Write((short)Math.Round(structure.Z * StepsPerMetre));
                    writer.Write((byte)(structure.Turn | (structure.IsOpen ? OpenDoor : 0)
                        | (structure.IsQuiet ? QuietDoor : 0) | (structure.Type << TypeShift)));
                    writer.Write(PackShare(structure.Health));
                }
            });

        /// <param name="bytes">One message.</param>
        /// <param name="structures">What is in it, or null.</param>
        /// <param name="isFirst">Whether a new list begins.</param>
        /// <param name="isLast">Whether the list is complete now.</param>
        public static bool TryReadStructures(byte[] bytes, out List<StructureState> structures, out bool isFirst, out bool isLast)
        {
            bool begins = false, ends = false;
            var read = new List<StructureState>();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.Structures, reader =>
            {
                begins = reader.ReadBoolean();
                ends = reader.ReadBoolean();
                int count = reader.ReadUInt16();
                if (count > StructuresPerMessage) throw new FormatException("Too many structures");
                for (int i = 0; i < count; i++)
                {
                    var state = new StructureState
                    {
                        Id = reader.ReadUInt16(),
                        X = reader.ReadInt16() / StepsPerMetre,
                        Z = reader.ReadInt16() / StepsPerMetre,
                        Turn = reader.ReadByte(),
                        Health = reader.ReadByte() / 255f
                    };
                    state.IsOpen = (state.Turn & OpenDoor) != 0;
                    state.IsQuiet = (state.Turn & QuietDoor) != 0;
                    state.Type = (byte)(state.Turn >> TypeShift & 7);
                    state.Turn &= 7;
                    read.Add(state);
                }
            });
            isFirst = begins;
            isLast = ends;
            structures = ok ? read : null;
            return ok;
        }

        public static byte[] WriteDrops(IReadOnlyList<DropState> drops) => LanMessages.Write(LanMessages.Kind.Drops, writer =>
        {
            writer.Write((byte)drops.Count);
            foreach (DropState drop in drops)
            {
                writer.Write(drop.Id);
                writer.Write(drop.Item);
                writer.Write(drop.Count);
                writer.Write((short)Math.Round(drop.X * StepsPerMetre));
                writer.Write((short)Math.Round(drop.Y * StepsPerMetre));
                writer.Write((short)Math.Round(drop.Z * StepsPerMetre));
            }
        });

        public static bool TryReadDrops(byte[] bytes, out List<DropState> drops)
        {
            var read = new List<DropState>();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.Drops, reader =>
            {
                int count = ReadCount(reader, MaxDrops);
                for (int i = 0; i < count; i++)
                {
                    read.Add(new DropState
                    {
                        Id = reader.ReadUInt16(),
                        Item = reader.ReadByte(),
                        Count = reader.ReadUInt16(),
                        X = reader.ReadInt16() / StepsPerMetre,
                        Y = reader.ReadInt16() / StepsPerMetre,
                        Z = reader.ReadInt16() / StepsPerMetre
                    });
                }
            });
            drops = ok ? read : null;
            return ok;
        }

        public static byte[] WriteAction(in ActionMessage message)
        {
            ActionMessage action = message;
            return LanMessages.Write(LanMessages.Kind.Action, writer =>
            {
                writer.Write(action.Player);
                writer.Write((byte)action.Kind);
                writer.Write(action.Subject);
                writer.Write(action.FromX);
                writer.Write(action.FromY);
                writer.Write(action.FromZ);
                writer.Write(action.ToX);
                writer.Write(action.ToY);
                writer.Write(action.ToZ);
            });
        }

        public static bool TryReadAction(byte[] bytes, out ActionMessage action)
        {
            var read = new ActionMessage();
            bool ok = LanMessages.TryRead(bytes, LanMessages.Kind.Action, reader =>
            {
                read.Player = reader.ReadByte();
                read.Kind = (ActionKind)reader.ReadByte();
                if (read.Kind > ActionKind.Throw) throw new FormatException("Unknown action");
                read.Subject = reader.ReadByte();
                read.FromX = ReadFinite(reader);
                read.FromY = ReadFinite(reader);
                read.FromZ = ReadFinite(reader);
                read.ToX = ReadFinite(reader);
                read.ToY = ReadFinite(reader);
                read.ToZ = ReadFinite(reader);
            });
            action = read;
            return ok;
        }

        /// <summary>From 0 to 1. Rounded up, so that something barely alive does not look dead.</summary>
        private static byte PackShare(float share) => (byte)Math.Ceiling(Math.Max(0f, Math.Min(1f, share)) * 255f);

        private static byte PackYaw(float degrees) => (byte)((int)Math.Round(degrees * YawSteps) & 255);

        /// <summary>One NaN in a position would spread through the whole simulation.</summary>
        private static float ReadFinite(BinaryReader reader)
        {
            float value = reader.ReadSingle();
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new FormatException("Not a finite number");
            return value;
        }

        private static int ReadCount(BinaryReader reader, int max)
        {
            int count = reader.ReadByte();
            if (count > max) throw new FormatException("Too many entries");
            return count;
        }

        /// <summary>Shares a byte with the state of a zombie.</summary>
        private const int BurningBit = 128;

        private static ZombieState ReadState(BinaryReader reader, out bool isBurning)
        {
            byte packed = reader.ReadByte();
            isBurning = (packed & BurningBit) != 0;
            var state = (ZombieState)(packed & ~BurningBit);
            if (state > ZombieState.Climbing) throw new FormatException("Unknown zombie state");
            return state;
        }
    }
}

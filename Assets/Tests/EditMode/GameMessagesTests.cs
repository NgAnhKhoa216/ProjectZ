using System.Linq;
using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.Core.Lan;

namespace ProjectZ.Tests
{
    public sealed class GameMessagesTests
    {
        private static CrowdSnapshot CreateCrowd(int zombies)
        {
            var crowd = new CrowdSnapshot { Tick = 70, Part = 1, Parts = 3 };
            for (int i = 0; i < zombies; i++)
            {
                crowd.Zombies.Add(new ZombieSnapshot
                {
                    Id = (ushort)i, Type = 1, X = -49.87f, Y = 3.2f, Z = 12.34f, Yaw = 270f, State = ZombieState.Windup,
                    Health = 0.001f, Lost = LostParts.LeftLeg | LostParts.Head, IsBurning = i % 2 == 1
                });
            }
            return crowd;
        }

        private static WorldSnapshot CreateWorld()
        {
            var world = new WorldSnapshot { Tick = 9, Day = 3, Hour = 21.5f, Kills = 12, Hordes = 2,
                HordeDirection = 7, Weather = WeatherKind.Storm, Snow = 0.6f, Difficulty = Difficulty.Nightmare, Arrival = 2, Strikes = 200,
                Story = StoryStage.HoldOut, StoryParts = 15, StoryLeft = 121.5f };
            world.EmptyLoot[1] = 1UL << 40;
            world.BrokenWindows[0] = 1UL << 33;
            world.FelledTrees[10] = 1UL << 63;
            for (int i = 0; i < GameMessages.MaxCars; i++)
            {
                var car = new CarSnapshot { X = -92.4f, Z = 88.08f, Yaw = 271.5f, Speed = -4.5f, Fuel = 0.5f, Health = 1f, IsLightOn = true, IsGlassBroken = true };
                car.SetRider(0, 3);
                car.SetRider(3, 0);
                world.Cars.Add(car);
            }

            for (byte i = 0; i < LanProtocol.MaxPlayers; i++)
            {
                world.Players.Add(new PlayerSnapshot
                {
                    Index = i, Sequence = 77, X = 1.5f, Y = 0.1f, Z = -48.25f, Yaw = 90f, IsCrouching = true, IsLightOn = true,
                    IsSearching = true,
                    Health = 60f, MaxHealth = 105f, Weapon = 2
                });
            }

            return world;
        }

        [TestCaseSource(nameof(VehicleKinds))]
        public void World_VehicleAtFullSpeed_KeepsItsSpeed(VehicleKind kind)
        {
            float speed = VehicleSpec.Of(kind).Tuning.maxSpeed;
            var world = new WorldSnapshot { Tick = 1, Day = 1 };
            world.Cars.Add(new CarSnapshot { Speed = speed });

            Assert.That(GameMessages.TryReadWorld(GameMessages.WriteWorld(world), out WorldSnapshot read), Is.True);
            Assert.That(read.Cars[0].Speed, Is.EqualTo(speed).Within(0.1f));
        }

        private static System.Array VehicleKinds => System.Enum.GetValues(typeof(VehicleKind));

        /// <summary>It is sent without being cut into pieces, so it has to fit into one packet.</summary>
        [Test]
        public void World_FitsIntoOnePacket()
        {
            const int packet = 1200, players = 4;
            var world = new WorldSnapshot();
            for (int i = 0; i < players; i++) world.Players.Add(new PlayerSnapshot());
            for (int i = 0; i < GameMessages.MaxCars; i++) world.Cars.Add(new CarSnapshot());
            Assert.That(GameMessages.WriteWorld(world).Length, Is.LessThan(packet));
        }

        [Test]
        public void World_RoundTrip_KeepsValuesToTwoCentimetres()
        {
            Assert.That(GameMessages.TryReadWorld(GameMessages.WriteWorld(CreateWorld()), out WorldSnapshot read), Is.True);

            Assert.That(read.Tick, Is.EqualTo(9));
            Assert.That(read.Day, Is.EqualTo(3));
            Assert.That(read.Hour, Is.EqualTo(21.5f));
            Assert.That(read.Kills, Is.EqualTo(12));
            Assert.That(read.EmptyLoot.Select((bits, i) => bits == (i == 1 ? 1UL << 40 : 0UL)), Is.All.True);
            Assert.That(read.BrokenWindows.Select((bits, i) => bits == (i == 0 ? 1UL << 33 : 0UL)), Is.All.True);
            Assert.That(read.FelledTrees[10], Is.EqualTo(1UL << 63));
            CarSnapshot car = read.Cars[1];
            Assert.That(car.X, Is.EqualTo(-92.4f).Within(0.011f));
            Assert.That(car.Yaw, Is.EqualTo(271.5f).Within(0.01f));
            Assert.That(car.Speed, Is.EqualTo(-4.5f));
            Assert.That(car.Fuel, Is.EqualTo(0.5f).Within(0.005f));
            Assert.That(car.IsLightOn && car.IsGlassBroken, Is.True);
            Assert.That(new[] { car.RiderIn(0), car.RiderIn(1), car.RiderIn(2), car.RiderIn(3) }, Is.EqualTo(new[] { 3, -1, -1, 0 }));
            Assert.That(read.Hordes, Is.EqualTo(2));
            Assert.That(read.HordeDirection, Is.EqualTo(7));
            Assert.That(read.Weather, Is.EqualTo(WeatherKind.Storm));
            Assert.That(read.Snow, Is.EqualTo(0.6f).Within(0.01f));
            Assert.That(read.Difficulty, Is.EqualTo(Difficulty.Nightmare));
            Assert.That(read.Arrival, Is.EqualTo(2));
            Assert.That(read.Strikes, Is.EqualTo(200));
            Assert.That((read.Story, read.StoryParts, read.StoryLeft), Is.EqualTo((StoryStage.HoldOut, (byte)15, 121.5f)));
            Assert.That(read.Players[1].IsLightOn, Is.True);
            Assert.That(read.Players[1].IsClimbing, Is.False);
            Assert.That(read.Players[1].IsSearching, Is.True);
            Assert.That(read.Players[1].Weapon, Is.EqualTo(2));
            Assert.That(read.Players.Count, Is.EqualTo(LanProtocol.MaxPlayers));
            Assert.That(read.Players[1].Yaw, Is.EqualTo(90f).Within(1f));
            Assert.That(read.Players[1].Z, Is.EqualTo(-48.25f));
            Assert.That(read.Players[1].IsCrouching, Is.True);
        }

        /// <summary>Four snapshots together carry every bit, and each only its own part.</summary>
        [Test]
        public void World_AllPartsTogether_HaveEveryBit()
        {
            ulong[] all = new ulong[GameMessages.MaxTrees / 64];
            for (byte part = 0; part < GameMessages.WorldParts; part++)
            {
                var world = new WorldSnapshot { Part = part };
                for (int i = 0; i < world.FelledTrees.Length; i++) world.FelledTrees[i] = ulong.MaxValue;
                Assert.That(GameMessages.TryReadWorld(GameMessages.WriteWorld(world), out WorldSnapshot read), Is.True);
                for (int i = 0; i < all.Length; i++)
                {
                    Assert.That(all[i] & read.FelledTrees[i], Is.Zero);
                    all[i] |= read.FelledTrees[i];
                }
            }

            Assert.That(all, Is.All.EqualTo(ulong.MaxValue));
        }

        [Test]
        public void World_StaysWithinOnePacket() =>
            Assert.That(GameMessages.WriteWorld(CreateWorld()).Length, Is.LessThan(1200));

        [Test]
        public void Crowd_RoundTrip_KeepsValuesToTwoCentimetres()
        {
            Assert.That(GameMessages.TryReadCrowd(GameMessages.WriteCrowd(CreateCrowd(2)), out CrowdSnapshot read), Is.True);
            Assert.That((read.Tick, read.Part, read.Parts), Is.EqualTo((70u, (byte)1, (byte)3)));
            Assert.That(read.Zombies[1].Lost, Is.EqualTo(LostParts.LeftLeg | LostParts.Head));
            Assert.That(read.Zombies[1].X, Is.EqualTo(-49.87f).Within(0.011f));
            Assert.That(read.Zombies[1].Y, Is.EqualTo(3.2f).Within(0.03f));
            Assert.That(read.Zombies[1].State, Is.EqualTo(ZombieState.Windup));
            Assert.That((read.Zombies[0].IsBurning, read.Zombies[1].IsBurning), Is.EqualTo((false, true)));
            Assert.That(read.Zombies[1].Health, Is.GreaterThan(0f), "barely alive must not look dead");
        }

        [Test]
        public void Action_Throw_KeepsHandAndPlace()
        {
            var thrown = new ActionMessage { Player = 2, Kind = ActionKind.Throw, Subject = 41, FromX = -3.5f, FromY = 1.55f, FromZ = 8f, ToX = 4f, ToY = 3f, ToZ = -1.25f };
            Assert.That(GameMessages.TryReadAction(GameMessages.WriteAction(thrown), out ActionMessage read), Is.True);
            Assert.That(read, Is.EqualTo(thrown));
        }

        [Test]
        public void Crowd_FullPart_StaysWithinOnePacket()
        {
            byte[] bytes = GameMessages.WriteCrowd(CreateCrowd(GameMessages.ZombiesPerPacket + 50));
            Assert.That(bytes.Length, Is.LessThan(1200));
            Assert.That(GameMessages.TryReadCrowd(bytes, out CrowdSnapshot read), Is.True);
            Assert.That(read.Zombies.Count, Is.EqualTo(GameMessages.ZombiesPerPacket));
        }

        [Test]
        public void Input_RoundTrip_KeepsEveryField()
        {
            var input = new InputMessage
            {
                Sequence = 5, MoveX = 0.5f, MoveZ = -1f, AimX = 1f, AimY = 1.2f, AimZ = 3f, Crouch = true, Light = true, Fire = true,
                Jump = true, Walk = true, Aim = true,
                Interact = true, UseSlot = 7, RaiseSkill = 5, TreatPart = 5, StoreSlot = 3, TakeSlot = 100, MoveFrom = 4, MoveTo = 1, CloseBox = true, DiscardSlot = InputMessage.None, Craft = 2, SwitchWeapon = -1,
                Build = BuildAction.Repair, BuildType = 1, BuildX = -3.5f, BuildZ = 8f, BuildTurn = 3,
                BuildTarget = 700
            };

            Assert.That(GameMessages.TryReadInput(GameMessages.WriteInput(input), out InputMessage read), Is.True);
            Assert.That(read, Is.EqualTo(input));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Input_NotFinite_IsRejected(float bad)
        {
            InputMessage input = InputMessage.Idle;
            input.MoveX = bad;

            Assert.That(GameMessages.TryReadInput(GameMessages.WriteInput(input), out _), Is.False);
        }

        [Test]
        public void Owner_RoundTrip_KeepsSlotsAndWeapons()
        {
            var state = new OwnerState { Stamina = 12f, IsExhausted = true, Hunger = 50f, Thirst = 20f, Level = 4,
                Points = 33, NoticeCount = 2, Wetness = 0.5f, BodyTemperature = 35.5f, Sickness = 0.25f, Notice = PlayerNotice.Danger, IsSleeping = true, Worn = Gear.Helmet, CurrentWeapon = 1 };
            state.IsTreating = true;
            state.Skills[(int)Skill.Endurance] = 6;
            state.Work = PlayerWork.Refueling;
            state.IsDown = true;
            state.DownLeft = 41.5f;
            state.LastRounds = 9;
            state.Wounds[(int)BodyPart.RightLeg] = new Wound { kind = WoundKind.Bite, isBandaged = true, isDirty = true, infection = 1f };
            state.Box = new List<SlotState> { new SlotState { Item = 9, Count = 4 }, new SlotState() };
            state.Slots.Add(new SlotState { Item = 3, Count = 48 });
            state.Slots.Add(new SlotState());
            state.Weapons.Add(new WeaponState { Weapon = 1, Left = 12 });
            state.Weapons.Add(new WeaponState { Weapon = 2, Left = 5, IsReloading = true });

            Assert.That(GameMessages.TryReadOwner(GameMessages.WriteOwner(state), out OwnerState read), Is.True);
            Assert.That(read.Slots, Is.EqualTo(state.Slots));
            Assert.That(read.Wounds, Is.EqualTo(state.Wounds));
            Assert.That(read.IsTreating, Is.True);
            Assert.That(read.Skills, Is.EqualTo(state.Skills));
            Assert.That(read.Work, Is.EqualTo(PlayerWork.Refueling));
            Assert.That(read.Wetness == 0.5f && read.BodyTemperature == 35.5f && read.Sickness == 0.25f, Is.True);
            Assert.That(read.Box, Is.EqualTo(state.Box));
            Assert.That(read.IsSleeping && read.Notice == PlayerNotice.Danger, Is.True);
            Assert.That(read.Worn, Is.EqualTo(Gear.Helmet));
            Assert.That(read.IsDown && read.DownLeft == 41.5f && read.LastRounds == 9, Is.True);
            Assert.That(read.Weapons, Is.EqualTo(state.Weapons));
            Assert.That(read.CurrentWeapon, Is.EqualTo(1));
            Assert.That(read.Level, Is.EqualTo(4));
            Assert.That(read.IsExhausted, Is.True);
        }

        [Test]
        public void Owner_CurrentWeaponDoesNotExist_IsRejected()
        {
            Assert.That(GameMessages.TryReadOwner(GameMessages.WriteOwner(new OwnerState()), out _), Is.False);
        }

        [Test]
        public void Structures_MostPossible_RoundTripInParts()
        {
            var structures = new List<StructureState>();
            for (int i = 0; i < GameMessages.MaxStructures; i++)
            {
                structures.Add(new StructureState { Id = (ushort)(i + 900), Type = 1, X = -34.5f, Z = 29f,
                    Turn = 5, IsOpen = i % 2 == 0, IsQuiet = i % 3 == 0, Health = 1f });
            }

            var read = new List<StructureState>();
            bool isComplete = false;
            foreach (byte[] bytes in GameMessages.WriteStructures(structures))
            {
                // Sent in several packets, but Netcode takes no longer message.
                Assert.That(bytes.Length, Is.LessThan(6000));
                Assert.That(GameMessages.TryReadStructures(bytes, out List<StructureState> part, out bool isFirst, out isComplete), Is.True);
                Assert.That(isFirst, Is.EqualTo(read.Count == 0));
                read.AddRange(part);
            }

            Assert.That(isComplete, Is.True);
            Assert.That(read, Is.EqualTo(structures));
        }

        [Test]
        public void Drops_MostPossible_RoundTripInOnePacket()
        {
            var drops = new List<DropState>();
            for (int i = 0; i < GameMessages.MaxDrops; i++)
            {
                drops.Add(new DropState { Id = (ushort)(i + 900), Item = 3, Count = 48, X = -34.5f, Y = 6.4f, Z = 29f });
            }

            byte[] bytes = GameMessages.WriteDrops(drops);

            Assert.That(bytes.Length, Is.LessThan(1200));
            Assert.That(GameMessages.TryReadDrops(bytes, out List<DropState> read), Is.True);
            Assert.That(read, Is.EqualTo(drops));
        }

        [Test]
        public void Action_RoundTrip_KeepsKindAndSubject()
        {
            var action = new ActionMessage { Player = 2, Kind = ActionKind.UseItem, Subject = 9, ToZ = 1.5f };

            Assert.That(GameMessages.TryReadAction(GameMessages.WriteAction(action), out ActionMessage read), Is.True);
            Assert.That(read, Is.EqualTo(action));
        }

        [Test]
        public void EveryReader_RandomBytes_NeverThrows()
        {
            // Fixed seed: the same bytes every run.
            var random = new Random(2);
            byte[][] samples =
            {
                GameMessages.WriteWorld(CreateWorld()), GameMessages.WriteInput(InputMessage.Idle),
                GameMessages.WriteAction(new ActionMessage())
            };
            for (int i = 0; i < 3000; i++)
            {
                byte[] bytes = (byte[])samples[i % samples.Length].Clone();
                for (int j = 7; j < bytes.Length; j++) bytes[j] = (byte)random.Next(256);
                Assert.DoesNotThrow(() =>
                {
                    GameMessages.TryReadWorld(bytes, out _);
                    GameMessages.TryReadInput(bytes, out _);
                    GameMessages.TryReadAction(bytes, out _);
                    GameMessages.TryReadStructures(bytes, out _, out _, out _);
                    GameMessages.TryReadDrops(bytes, out _);
                });
            }
        }
    }
}

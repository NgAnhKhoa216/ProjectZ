using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectZ.Network
{
    /// <summary>
    /// Runs one co-op game. The host simulates everything and sends snapshots. A guest sends its inputs,
    /// moves its own character at once, and shows the rest as the host reports it.
    /// </summary>
    public sealed class NetworkGame : MonoBehaviour
    {
        private const string InputName = "ProjectZ.Input";
        private const string WorldName = "ProjectZ.World";
        private const string CrowdName = "ProjectZ.Crowd";
        private const string OwnerName = "ProjectZ.Owner";
        private const string ActionName = "ProjectZ.Action";
        private const string StructuresName = "ProjectZ.Structures";
        private const string DropsName = "ProjectZ.Drops";

        private const float SecondsBetweenInputs = 1f / 30f;
        private const float SecondsBetweenWorlds = 1f / 20f;
        private const float SecondsBetweenOwners = 1f / 10f;

        // Structures and dropped items are sent when they changed, and now and then for a guest who was still loading.
        private const float MinSecondsBetweenStructures = 0.1f;
        private const float MaxSecondsBetweenStructures = 2f;

        /// <summary>A guest that is silent for this long lets go of its keys.</summary>
        private const float SilenceSeconds = 0.5f;

        /// <summary>How fast shown positions follow the last snapshot. Higher is closer but less smooth.</summary>
        private const float FollowRate = 15f;

        // Prediction errors, in metres: jump beyond the first, correct slowly beyond the second. Smaller
        // ones while moving are only timing.
        private const float JumpError = 2f;
        private const float MovingError = 0.35f;
        private const float RestingError = 0.02f;
        private const float CorrectionShare = 0.2f;
        private const float HeightError = 0.3f;
        private const float SecondsAfterCar = 0.25f;
        private const float SecondsOfWrongHeight = 0.4f;

        private readonly Dictionary<ushort, ZombieReplica> zombies = new Dictionary<ushort, ZombieReplica>();
        private readonly HashSet<ushort> reported = new HashSet<ushort>();
        private readonly InputBuffer localInput = new InputBuffer();
        private readonly PredictionHistory history = new PredictionHistory();

        private RoomSession room;
        private GameSession session;
        private ZombieSpawner spawner;
        private StructureManager structures;
        private DroppedItems drops;
        private float sinceDrops;
        private int sentDrops;
        private float sinceStructures;
        private int sentStructures = -1;
        private readonly List<StructureState> arriving = new List<StructureState>();
        private LootContainer[] containers;
        private WindowPane[] windows;
        private Member[] members;
        private Member local;
        private bool isHost;
        private bool isMoving;
        private float heightAgreedAt;
        private float leftCarAt = float.NegativeInfinity;
        private float untilSend;
        private float untilOwner;
        private uint sequence;
        private uint tick;
        private uint crowdTick;
        private uint crowdParts;
        private byte noticeCount;
        private bool hasOwnerState;

        /// <summary>One player of this game. The place in the array is the index in messages.</summary>
        private sealed class Member
        {
            public ulong Id;
            public byte Index;
            public PlayerCharacter Character;
            public readonly InputBuffer Input = new InputBuffer();
            public float LastHeard;
            public byte NoticeCount;
            public PlayerNotice Notice;
            public Vector3 Position;
            public Quaternion Rotation;
            public bool IsCrouching;
            public bool IsLightOn;
            public bool IsClimbing;
            public bool IsVaulting;
            public bool IsSearching;
            public bool IsAirborne;
            public bool IsAiming;
            public bool IsReloading;
        }

        private sealed class ZombieReplica
        {
            public ZombieController Zombie;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        /// <summary>Must run after the scene's Awake and before its Start.</summary>
        internal void Begin(RoomSession owner, Scene scene, IReadOnlyList<LobbyPlayer> players)
        {
            room = owner;
            isHost = room.IsHost;
            session = Find<GameSession>(scene).Single();
            spawner = Find<ZombieSpawner>(scene).Single();
            structures = Find<StructureManager>(scene).SingleOrDefault();
            drops = Find<DroppedItems>(scene).SingleOrDefault();
            // The same order on every computer: by position, because the boxes have no other identity.
            containers = Find<LootContainer>(scene)
                .OrderBy(box => box.transform.position.x).ThenBy(box => box.transform.position.z).ThenBy(box => box.transform.position.y).ToArray();
            windows = Find<WindowPane>(scene).OrderBy(window => window.transform.position.x)
                .ThenBy(window => window.transform.position.z).ThenBy(window => window.transform.position.y).ToArray();
            if (windows.Length > GameMessages.MaxWindows)
            {
                Debug.LogError($"Only {GameMessages.MaxWindows} windows fit in a snapshot.", session);
                Array.Resize(ref windows, GameMessages.MaxWindows);
            }

            if (session.Catalog == null || structures == null || drops == null)
            {
                Debug.LogError("The scene has no content catalog, structures or dropped items. " +
                    "Run the menu Project Z > Set Up Prototype.", session);
                room.Leave();
                enabled = false;
                return;
            }

            if (containers.Length > GameMessages.MaxLootBoxes)
            {
                Debug.LogError($"Only {GameMessages.MaxLootBoxes} loot boxes fit in a snapshot.", session);
                Array.Resize(ref containers, GameMessages.MaxLootBoxes);
            }

            CreateMembers(players);
            session.ReturnToMenuHandler = room.Leave;
            if (isHost) BeginAsHost();
            else BeginAsGuest();
        }

        private void OnDestroy()
        {
            if (room == null) return;
            room.PlayerLeft -= OnPlayerLeft;
            LooseProp.Knocked -= SendKnock;
            ChopTree.Chopped -= SendChop;
            foreach (string message in new[] { InputName, WorldName, CrowdName, OwnerName, ActionName, StructuresName, DropsName })
            {
                room.StopListening(message);
            }
        }

        private static IEnumerable<T> Find<T>(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>());

        private void CreateMembers(IReadOnlyList<LobbyPlayer> players)
        {
            // The scene has one player, which is always the one at this computer. The others are copies.
            PlayerCharacter own = session.Players[0];
            Vector3 center = own.transform.position;
            members = new Member[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                bool isLocal = players[i].Id == room.LocalId;
                PlayerCharacter character = isLocal ? own : CopyAsTeammate(own);
                character.DisplayName = players[i].Name;
                character.TakeRole(players[i].Role);
                Vector3 place = center + new Vector3(i % 2 == 0 ? -1f : 1f, 0f, i < 2 ? -1f : 1f);
                place.y += TownView.GroundAt(place.x, place.z) - TownView.GroundAt(center.x, center.z);
                character.Teleport(place);
                character.GetComponentInChildren<PlayerFigure>().Wear(i, players[i].Role);
                members[i] = new Member
                {
                    Id = players[i].Id,
                    Index = (byte)i,
                    Character = character,
                    Position = character.transform.position,
                    Rotation = character.transform.rotation
                };
                if (isLocal) local = members[i];
            }
        }

        private PlayerCharacter CopyAsTeammate(PlayerCharacter original)
        {
            PlayerCharacter copy = Instantiate(original);
            copy.name = "Teammate";
            DestroyImmediate(copy.GetComponent<LocalPlayerInput>());
            // Removing the copy's input also took the crosshair away.
            Crosshair.Show();
            session.AddPlayer(copy);
            return copy;
        }

        private void Update()
        {
            if (isHost) UpdateHost();
            else UpdateGuest();
        }

        // ---- Host ----

        private void BeginAsHost()
        {
            session.RestartHandler = room.StartGame;
            room.PlayerLeft += OnPlayerLeft;
            room.Listen(InputName, OnInput);
            LooseProp.Knocked += SendKnock;
            ChopTree.Chopped += SendChop;
            for (int i = 0; i < Vehicle.All.Count; i++)
            {
                byte number = (byte)i;
                Vehicle.All[i].Crashed += (place, kind) => SendAction(new ActionMessage
                {
                    Player = number, Kind = ActionKind.Crash, Subject = (byte)kind, FromX = place.x, FromY = place.y, FromZ = place.z
                });
            }

            for (int i = 0; i < windows.Length; i++)
            {
                int number = i;
                windows[i].Beaten += place => SendAction(new ActionMessage { Player = (byte)(number >> 8), Kind = ActionKind.Beat, Subject = (byte)number });
            }

            foreach (Member member in members)
            {
                member.LastHeard = Time.time;
                member.Character.Noticed += notice =>
                {
                    member.Notice = notice;
                    member.NoticeCount++;
                };
                member.Character.Weapons.Fired += (from, to) => SendAction(new ActionMessage
                {
                    Player = member.Index,
                    FromX = from.x, FromY = from.y, FromZ = from.z,
                    ToX = to.x, ToY = to.y, ToZ = to.z
                });
                member.Character.Weapons.Swung += move => SendAction(new ActionMessage
                {
                    Player = member.Index, Kind = ActionKind.Swing, Subject = (byte)move
                });
                member.Character.ItemUsed += item => SendAction(new ActionMessage
                {
                    Player = member.Index, Kind = ActionKind.UseItem, Subject = session.Catalog.IdOf(item)
                });
                member.Character.Thrown += (item, from, to) => SendAction(new ActionMessage
                {
                    Player = member.Index, Kind = ActionKind.Throw, Subject = session.Catalog.IdOf(item),
                    FromX = from.x, FromY = from.y, FromZ = from.z,
                    ToX = to.x, ToY = to.y, ToZ = to.z
                });
                member.Character.Coughed += () => SendAction(new ActionMessage { Player = member.Index, Kind = ActionKind.Cough });
                member.Character.Crafted += recipe => SendAction(new ActionMessage
                {
                    Player = member.Index, Kind = ActionKind.Craft,
                    Subject = (byte)member.Character.Recipes.ToList().IndexOf(recipe)
                });
            }
        }

        private void OnInput(ulong sender, byte[] bytes)
        {
            // The sender's id comes from Netcode, so a guest can only steer its own character.
            Member member = Array.Find(members, other => other != null && other.Id == sender);
            if (member == null || !GameMessages.TryReadInput(bytes, out InputMessage input)) return;
            member.Input.Add(input);
            member.LastHeard = Time.time;
        }

        private void OnPlayerLeft(ulong id)
        {
            int index = Array.FindIndex(members, member => member != null && member.Id == id);
            if (index >= 0) RemoveMember(index);
        }

        private void RemoveMember(int index)
        {
            session.RemovePlayer(members[index].Character);
            Destroy(members[index].Character.gameObject);
            members[index] = null;
        }

        private void UpdateHost()
        {
            foreach (Member member in members)
            {
                if (member == null || member == local || session.IsOver) continue;
                if (Time.time - member.LastHeard > SilenceSeconds) member.Input.Release();
                member.Character.Simulate(ToIntent(member.Input.Take()), Time.deltaTime);
            }

            untilSend -= Time.deltaTime;
            if (untilSend <= 0f)
            {
                untilSend = SecondsBetweenWorlds;
                room.SendToGuests(WorldName, GameMessages.WriteWorld(DescribeWorld()), NetworkDelivery.Unreliable);
                SendCrowd();
            }

            SendStructures();
            SendDrops();

            untilOwner -= Time.deltaTime;
            if (untilOwner > 0f) return;
            untilOwner = SecondsBetweenOwners;
            foreach (Member member in members)
            {
                if (member == null || member == local) continue;
                room.Send(OwnerName, member.Id, GameMessages.WriteOwner(DescribeOwner(member)),
                    NetworkDelivery.ReliableSequenced);
            }
        }

        private void SendStructures()
        {
            sinceStructures += Time.deltaTime;
            bool hasChanged = structures.Version != sentStructures && sinceStructures >= MinSecondsBetweenStructures;
            if (!hasChanged && sinceStructures < MaxSecondsBetweenStructures) return;
            sinceStructures = 0f;
            sentStructures = structures.Version;

            StructureState[] states = structures.Structures.Select(structure => new StructureState
            {
                Id = structure.Id,
                Type = structure.Type,
                X = structure.transform.position.x,
                Z = structure.transform.position.z,
                Turn = structure.Turn,
                IsOpen = structure.TryGetComponent(out Door door) && door.IsOpen,
                IsQuiet = door != null && door.IsQuiet,
                Health = structure.Health.Current / structure.Health.Max
            }).ToArray();
            foreach (byte[] message in GameMessages.WriteStructures(states)) room.SendToGuests(StructuresName, message, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void SendDrops()
        {
            sinceDrops += Time.deltaTime;
            bool hasChanged = drops.Version != sentDrops && sinceDrops >= MinSecondsBetweenStructures;
            if (!hasChanged && sinceDrops < MaxSecondsBetweenStructures) return;
            sinceDrops = 0f;
            sentDrops = drops.Version;

            DropState[] states = drops.Items.Select(drop => new DropState
            {
                Id = drop.Id,
                Item = session.Catalog.IdOf(drop.Item),
                Count = (ushort)drop.Count,
                X = drop.transform.position.x,
                Y = drop.transform.position.y,
                Z = drop.transform.position.z
            }).ToArray();
            room.SendToGuests(DropsName, GameMessages.WriteDrops(states), NetworkDelivery.ReliableSequenced);
        }

        private void SendChop(ChopTree tree, Vector3 way, bool falls) => SendAction(new ActionMessage
        {
            Player = (byte)(tree.Number >> 8), Kind = ActionKind.Chop, Subject = (byte)tree.Number, FromX = falls ? 1f : 0f, ToX = way.x, ToZ = way.z
        });

        private void SendKnock(LooseProp prop, Vector3 velocity) => SendAction(new ActionMessage
        {
            Player = (byte)(prop.Number >> 8), Kind = ActionKind.Knock, Subject = (byte)prop.Number,
            ToX = velocity.x, ToY = velocity.y, ToZ = velocity.z
        });

        private void SendAction(in ActionMessage action) =>
            room.SendToGuests(ActionName, GameMessages.WriteAction(action), NetworkDelivery.ReliableSequenced);

        private WorldSnapshot DescribeWorld()
        {
            var world = new WorldSnapshot
            {
                Tick = ++tick, Part = (byte)(tick % GameMessages.WorldParts), Day = session.Clock.Day, Hour = session.Clock.Hour, Kills = session.Kills,
                Hordes = session.Hordes, HordeDirection = session.HordeDirection,
                Weather = session.Weather.Kind, Strikes = session.Weather.Strikes, Snow = session.Weather.SnowCover,
                Difficulty = session.Difficulty, Arrival = session.Arrival
            };
            if (session.Story != null)
            {
                Story story = session.Story.Progress;
                world.Story = story.Stage;
                world.StoryParts = story.Parts;
                world.StoryLeft = story.SecondsLeft;
            }

            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i].IsEmpty) world.EmptyLoot[i / 64] |= 1UL << (i % 64);
            }

            for (int i = 0; i < windows.Length; i++)
            {
                if (windows[i].IsBroken) world.BrokenWindows[i / 64] |= 1UL << (i % 64);
            }

            for (int i = 0; i < Mathf.Min(ChopTree.All.Count, GameMessages.MaxTrees); i++)
            {
                if (ChopTree.All[i].IsDown) world.FelledTrees[i / 64] |= 1UL << (i % 64);
            }

            foreach (Member member in members)
            {
                if (member == null) continue;
                PlayerCharacter character = member.Character;
                Vector3 position = character.transform.position;
                world.Players.Add(new PlayerSnapshot
                {
                    Index = member.Index,
                    Sequence = member.Input.LastSequence,
                    X = position.x,
                    Y = position.y,
                    Z = position.z,
                    Yaw = character.transform.eulerAngles.y,
                    IsCrouching = character.IsCrouching,
                    IsLightOn = character.IsLightOn,
                    IsClimbing = character.IsClimbing,
                    IsVaulting = character.IsVaulting,
                    IsSearching = character.IsSearching,
                    IsAirborne = character.IsAirborne,
                    IsAiming = character.IsAiming,
                    IsReloading = character.IsReloading,
                    Condition = character.Condition,
                    Health = character.Health.Current,
                    MaxHealth = character.Health.Max,
                    Weapon = session.Catalog.IdOf(character.Weapons.Current.Config),
                    UsedItem = character.UsedItem == null ? (byte)0 : session.Catalog.IdOf(character.UsedItem)
                });
            }

            foreach (Vehicle car in Vehicle.All)
            {
                var state = new CarSnapshot
                {
                    X = car.transform.position.x, Z = car.transform.position.z, Yaw = car.transform.eulerAngles.y,
                    Speed = car.Speed, Fuel = car.Fuel, Health = car.Health, IsLightOn = car.IsLightOn,
                    IsGlassBroken = car.IsGlassBroken
                };
                for (int seat = 0; seat < Vehicle.SeatCount; seat++)
                {
                    int rider = Array.FindIndex(members, member => member != null && member.Character == car.RiderIn(seat));
                    if (car.RiderIn(seat) != null && rider >= 0) state.SetRider(seat, rider);
                }

                world.Cars.Add(state);
            }

            return world;
        }

        /// <summary>All zombies and animals, in as many packets as they need.</summary>
        private void SendCrowd()
        {
            var all = new List<ZombieSnapshot>();
            foreach (ZombieController zombie in spawner.Spawned)
            {
                Vector3 position = zombie.transform.position;
                all.Add(new ZombieSnapshot
                {
                    Id = zombie.Id,
                    Type = zombie.Type,
                    X = position.x,
                    // Above the land, because one byte does not reach over a hill and a house.
                    Y = position.y - TownView.GroundAt(position.x, position.z),
                    Z = position.z,
                    Yaw = zombie.transform.eulerAngles.y,
                    State = zombie.Brain.State,
                    Health = zombie.Health.IsDead
                        ? zombie.HasMeat ? 1f : 0f
                        : zombie.Health.Current / zombie.Health.Max,
                    Lost = zombie.Limbs.Lost,
                    IsBurning = zombie.IsBurning
                });
            }

            int parts = Mathf.Max(1, Mathf.CeilToInt(all.Count / (float)GameMessages.ZombiesPerPacket));
            for (int part = 0; part < parts; part++)
            {
                var crowd = new CrowdSnapshot { Tick = tick, Part = (byte)part, Parts = (byte)parts };
                crowd.Zombies.AddRange(all.Skip(part * GameMessages.ZombiesPerPacket).Take(GameMessages.ZombiesPerPacket));
                room.SendToGuests(CrowdName, GameMessages.WriteCrowd(crowd), NetworkDelivery.Unreliable);
            }
        }

        private OwnerState DescribeOwner(Member member)
        {
            PlayerCharacter character = member.Character;
            var state = new OwnerState
            {
                Stamina = character.Stamina.Current,
                IsExhausted = character.Stamina.IsExhausted,
                Hunger = character.Hunger.Current,
                Thirst = character.Thirst.Current,
                Level = (ushort)character.Experience.Level,
                Points = character.Experience.Points,
                NoticeCount = member.NoticeCount,
                Notice = member.Notice,
                SearchProgress = character.SearchProgress,
                IsTreating = character.IsTreating,
                Work = character.Work,
                HasPainRelief = character.Wounds.PainReliefLeft > 0f,
                IsDown = character.IsDown,
                DownLeft = character.DownSecondsLeft,
                LastRounds = (byte)character.Weapons.LastRounds,
                IsSleeping = character.IsSleeping,
                Footing = character.Footing,
                FootingLeft = character.FootingLeft,
                Worn = character.Worn,
                Wetness = character.Heat.Wetness,
                BodyTemperature = character.Heat.Temperature,
                Sickness = character.Heat.Sickness
            };
            if (character.OpenBox != null)
            {
                state.Box = character.OpenBox.Select(slot =>
                    new SlotState { Item = session.Catalog.IdOf(slot.Item), Count = (ushort)slot.Count }).ToList();
            }

            for (int i = 0; i < state.Wounds.Length; i++) state.Wounds[i] = character.Wounds.Parts[i];
            for (int i = 0; i < state.Skills.Length; i++) state.Skills[i] = character.Skills.Levels[i];
            foreach (ItemStack<ItemConfig> slot in character.Inventory.Slots)
            {
                state.Slots.Add(new SlotState { Item = session.Catalog.IdOf(slot.Item), Count = (ushort)slot.Count });
            }

            for (int i = 0; i < character.Weapons.Owned.Count; i++)
            {
                OwnedWeapon weapon = character.Weapons.Owned[i];
                if (weapon == character.Weapons.Current) state.CurrentWeapon = (byte)i;
                state.Weapons.Add(new WeaponState
                {
                    Weapon = session.Catalog.IdOf(weapon.Config),
                    Left = (ushort)(weapon.Gun?.Rounds ?? weapon.Melee.HitsLeft),
                    IsReloading = weapon.Gun?.IsReloading ?? false
                });
            }

            return state;
        }

        // ---- Guest ----

        private void BeginAsGuest()
        {
            session.BecomeReplica();
            session.RestartHandler = () => { };
            spawner.BecomeReplica();
            structures.BecomeReplica();
            foreach (LootContainer container in containers) container.BecomeReplica();
            foreach (WindowPane window in WindowPane.All) window.BecomeReplica();
            foreach (Vehicle car in Vehicle.All) car.BecomeReplica();
            local.Character.GetComponent<LocalPlayerInput>().IntentHandler = Predict;
            room.Listen(WorldName, OnWorld);
            room.Listen(CrowdName, OnCrowd);
            room.Listen(OwnerName, OnOwner);
            room.Listen(ActionName, OnAction);
            room.Listen(StructuresName, OnStructures);
            room.Listen(DropsName, OnDrops);
        }

        private void Predict(PlayerIntent intent, float deltaTime)
        {
            isMoving = intent.Move != Vector3.zero;
            localInput.Add(ToMessage(intent));
            local.Character.PredictMovement(intent, deltaTime);
        }

        private void UpdateGuest()
        {
            untilSend -= Time.deltaTime;
            if (untilSend <= 0f)
            {
                untilSend = SecondsBetweenInputs;
                InputMessage input = localInput.Take();
                input.Sequence = ++sequence;
                Vector3 position = local.Character.transform.position;
                history.Record(sequence, position.x, position.y, position.z);
                room.Send(InputName, NetworkManager.ServerClientId, GameMessages.WriteInput(input),
                    NetworkDelivery.ReliableSequenced);
            }

            float share = 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            foreach (Member member in members)
            {
                if (member == null || member == local) continue;
                // The car carries them.
                if (member.Character.Car != null) continue;
                Transform body = member.Character.transform;
                member.Character.MirrorPose(Follow(body.position, member.Position, share),
                    Quaternion.Slerp(body.rotation, member.Rotation, share), member.IsCrouching, member.IsLightOn,
                    member.IsClimbing, member.IsVaulting, member.IsSearching, member.IsAirborne,
                    member.IsAiming, member.IsReloading);
            }

            foreach (ZombieReplica replica in zombies.Values)
            {
                Transform body = replica.Zombie.transform;
                body.SetPositionAndRotation(Follow(body.position, replica.Position, share),
                    Quaternion.Slerp(body.rotation, replica.Rotation, share));
            }
        }

        private static Vector3 Follow(Vector3 shown, Vector3 reported, float share) =>
            (reported - shown).sqrMagnitude > JumpError * JumpError ? reported : Vector3.Lerp(shown, reported, share);

        // One bit for each part of the world that the host has sent.
        private int knownParts;

        private void OnWorld(ulong sender, byte[] bytes)
        {
            // Snapshots can arrive late or twice.
            if (!GameMessages.TryReadWorld(bytes, out WorldSnapshot world) || world.Tick <= tick) return;
            bool isFirst = tick == 0;
            tick = world.Tick;
            session.Mirror(world.Day, world.Hour, world.Kills);
            session.MirrorHorde(world.Hordes, world.HordeDirection);
            session.Weather.Mirror(world.Weather, world.Strikes, world.Snow);
            session.Difficulty = world.Difficulty;
            session.Arrival = world.Arrival;
            if (session.Story != null) session.Story.Progress.Mirror(world.Story, world.StoryParts, world.StoryLeft);
            // At once, as in a saved game that the host goes on with.
            if (isFirst) session.Weather.Restore(world.Weather, 0f, world.Snow);
            // What was broken before this guest came makes no noise.
            bool isNewPart = (knownParts & (1 << world.Part)) == 0;
            knownParts |= 1 << world.Part;
            (int from, int to) = BitsOf(world.EmptyLoot, containers.Length);
            for (int i = from; i < to; i++) containers[i].Mirror((world.EmptyLoot[i / 64] & (1UL << (i % 64))) != 0);
            (from, to) = BitsOf(world.BrokenWindows, windows.Length);
            for (int i = from; i < to; i++) windows[i].Mirror((world.BrokenWindows[i / 64] & (1UL << (i % 64))) != 0, isNewPart);
            (from, to) = BitsOf(world.FelledTrees, ChopTree.All.Count);
            for (int i = from; i < to; i++)
            {
                if ((world.FelledTrees[i / 64] & (1UL << (i % 64))) != 0) ChopTree.All[i].MirrorDown(isNewPart);
            }

            (int From, int To) BitsOf(ulong[] list, int count)
            {
                (int first, int end) = GameMessages.PartOf(list.Length, world.Part);
                return (Mathf.Min(first * 64, count), Mathf.Min(end * 64, count));
            }

            ApplyCars(world.Cars);
            ApplyPlayers(world.Players);
        }

        private void ApplyCars(List<CarSnapshot> cars)
        {
            var riding = new Vehicle[members.Length];
            for (int i = 0; i < Mathf.Min(cars.Count, Vehicle.All.Count); i++)
            {
                Vehicle car = Vehicle.All[i];
                CarSnapshot state = cars[i];
                car.Mirror(new Vector3(state.X, 0f, state.Z), state.Yaw, state.Speed, state.Fuel, state.Health, state.IsLightOn,
                    state.IsGlassBroken);
                for (int seat = 0; seat < Vehicle.SeatCount; seat++)
                {
                    int rider = state.RiderIn(seat);
                    bool isKnown = rider >= 0 && rider < members.Length && members[rider] != null;
                    car.MirrorSeat(seat, isKnown ? members[rider].Character : null);
                    if (isKnown) riding[rider] = car;
                }
            }

            for (int i = 0; i < members.Length; i++)
            {
                if (members[i] == null) continue;
                bool isLeaving = members[i].Character.Car != null && riding[i] == null;
                members[i].Character.MirrorCar(riding[i]);
                if (isLeaving && members[i] == local) leftCarAt = Time.time;
            }
        }

        private void ApplyPlayers(List<PlayerSnapshot> players)
        {
            for (int i = 0; i < members.Length; i++)
            {
                if (members[i] == null || members[i] == local) continue;
                if (!players.Exists(player => player.Index == i)) RemoveMember(i);
            }

            foreach (PlayerSnapshot player in players)
            {
                Member member = player.Index < members.Length ? members[player.Index] : null;
                if (member == null) continue;

                member.Character.Health.Mirror(player.Health, player.MaxHealth);
                member.Character.MirrorUsed(session.Catalog.ItemAt(player.UsedItem));
                member.Position = new Vector3(player.X, player.Y, player.Z);
                if (member == local)
                {
                    local.Character.MirrorBurning((player.Condition & PlayerCondition.Burning) != 0);
                    // Asleep the bed gives the direction, and not the mouse.
                    if (local.Character.IsSleeping) local.Character.transform.rotation = Quaternion.Euler(0f, player.Yaw, 0f);
                    // The car decides, and right after getting out there is nothing yet to compare with.
                    bool hasJustLeft = Time.time - leftCarAt < SecondsAfterCar;
                    if (hasJustLeft) local.Character.Teleport(member.Position);
                    else if (local.Character.Car == null) CorrectPrediction(player);
                    continue;
                }

                member.Rotation = Quaternion.Euler(0f, player.Yaw, 0f);
                member.IsCrouching = player.IsCrouching;
                member.IsLightOn = player.IsLightOn;
                member.IsClimbing = player.IsClimbing;
                member.IsVaulting = player.IsVaulting;
                member.IsSearching = player.IsSearching;
                member.IsAirborne = player.IsAirborne;
                member.IsAiming = player.IsAiming;
                member.IsReloading = player.IsReloading;
                member.Character.MirrorCondition(player.Condition);
                WeaponConfig weapon = session.Catalog.WeaponAt(player.Weapon);
                if (weapon != null && weapon != member.Character.Weapons.Current.Config)
                {
                    member.Character.Weapons.Mirror(new[] { (weapon, 0, false) }, 0);
                }
            }
        }

        private void CorrectPrediction(in PlayerSnapshot player)
        {
            if (!history.TryGetError(player.Sequence, player.X, player.Y, player.Z, out float x, out float y,
                    out float z)) return;

            // A jump is a little earlier or later on the host. Only a lasting difference is an error, for
            // example when just one of the two climbed something.
            if (Mathf.Abs(y) < HeightError) heightAgreedAt = Time.time;
            bool isWrongHeight = Time.time - heightAgreedAt > SecondsOfWrongHeight;
            var error = new Vector3(x, isWrongHeight ? y : 0f, z);
            if (isWrongHeight || error.magnitude > JumpError)
            {
                local.Character.Teleport(local.Character.transform.position + error);
            }
            else if (error.magnitude > (isMoving ? MovingError : RestingError))
            {
                // A wall can stop it early. Remembering the full correction would hide the error that is left.
                error = local.Character.Nudge(error * CorrectionShare);
            }
            else
            {
                return;
            }

            history.Shift(error.x, error.y, error.z);
        }

        private void OnCrowd(ulong sender, byte[] bytes)
        {
            if (!GameMessages.TryReadCrowd(bytes, out CrowdSnapshot crowd) || crowd.Tick < crowdTick) return;
            if (crowd.Tick > crowdTick)
            {
                crowdTick = crowd.Tick;
                crowdParts = 0;
                reported.Clear();
            }

            crowdParts |= 1u << crowd.Part;
            ApplyZombies(crowd.Zombies);
            // Whoever is in none of the parts is gone. When one got lost, the next moment tells.
            if (crowdParts != (crowd.Parts == 32 ? uint.MaxValue : (1u << crowd.Parts) - 1u)) return;
            foreach (ushort id in zombies.Keys.Where(id => !reported.Contains(id)).ToArray())
            {
                Destroy(zombies[id].Zombie.gameObject);
                zombies.Remove(id);
            }
        }

        private void ApplyZombies(List<ZombieSnapshot> snapshots)
        {
            foreach (ZombieSnapshot snapshot in snapshots)
            {
                var position = new Vector3(snapshot.X, snapshot.Y + TownView.GroundAt(snapshot.X, snapshot.Z), snapshot.Z);
                Quaternion rotation = Quaternion.Euler(0f, snapshot.Yaw, 0f);
                if (!zombies.TryGetValue(snapshot.Id, out ZombieReplica replica))
                {
                    // A corpse that was never seen alive is not worth creating.
                    if (snapshot.State == ZombieState.Dead) continue;
                    ZombieController zombie = spawner.SpawnReplica(snapshot.Id, snapshot.Type, position, rotation);
                    if (zombie == null) continue;
                    replica = new ZombieReplica { Zombie = zombie };
                    zombies.Add(snapshot.Id, replica);
                }

                reported.Add(snapshot.Id);
                replica.Position = position;
                replica.Rotation = rotation;
                replica.Zombie.Mirror(snapshot.State, snapshot.Health, snapshot.Lost, snapshot.IsBurning);
            }
        }

        private void OnOwner(ulong sender, byte[] bytes)
        {
            if (!GameMessages.TryReadOwner(bytes, out OwnerState state)) return;

            var weapons = new List<(WeaponConfig, int, bool)>();
            foreach (WeaponState weapon in state.Weapons)
            {
                WeaponConfig config = session.Catalog.WeaponAt(weapon.Weapon);
                if (config == null) return;
                weapons.Add((config, weapon.Left, weapon.IsReloading));
            }

            PlayerCharacter character = local.Character;
            character.Weapons.Mirror(weapons, state.CurrentWeapon);
            character.MirrorSearch(state.SearchProgress, state.IsTreating);
            character.MirrorWork(state.Work);
            for (int i = 0; i < state.Wounds.Length; i++) character.Wounds.Mirror((BodyPart)i, state.Wounds[i]);
            character.Wounds.MirrorPainRelief(state.HasPainRelief);
            character.MirrorKnockdown(state.IsDown, state.DownLeft, state.LastRounds);
            character.MirrorSleep(state.IsSleeping);
            character.MirrorFooting(state.Footing, state.FootingLeft);
            character.MirrorWorn(state.Worn);
            character.Heat.Mirror(state.Wetness, state.BodyTemperature, state.Sickness);
            if (state.Box == null) character.MirrorBoxClosed();
            else for (int i = 0; i < state.Box.Count; i++)
            {
                character.MirrorBoxSlot(i, session.Catalog.ItemAt(state.Box[i].Item), state.Box[i].Count);
            }

            // First, because it sets how much stamina there can be.
            character.MirrorSkills(state.Skills);
            character.Stamina.Mirror(state.Stamina, state.IsExhausted);
            character.Hunger.Mirror(state.Hunger);
            character.Thirst.Mirror(state.Thirst);
            character.Experience.Mirror(state.Level, state.Points);
            character.Inventory.Grow(state.Slots.Count);
            for (int i = 0; i < Mathf.Min(state.Slots.Count, character.Inventory.Slots.Count); i++)
            {
                character.Inventory.MirrorSlot(i, session.Catalog.ItemAt(state.Slots[i].Item), state.Slots[i].Count);
            }

            if (hasOwnerState && state.NoticeCount != noticeCount) character.Notice(state.Notice);
            noticeCount = state.NoticeCount;
            hasOwnerState = true;
        }

        private void OnStructures(ulong sender, byte[] bytes)
        {
            if (!GameMessages.TryReadStructures(bytes, out List<StructureState> states, out bool isFirst, out bool isLast)) return;
            if (isFirst) arriving.Clear();
            // Only complete, because whatever is missing in the list is taken down.
            arriving.AddRange(states);
            if (arriving.Count <= GameMessages.MaxStructures && isLast) structures.Mirror(arriving);
        }

        private void OnDrops(ulong sender, byte[] bytes)
        {
            if (GameMessages.TryReadDrops(bytes, out List<DropState> states)) drops.Mirror(states);
        }

        private void OnAction(ulong sender, byte[] bytes)
        {
            if (!GameMessages.TryReadAction(bytes, out ActionMessage action)) return;
            if (action.Kind == ActionKind.Chop)
            {
                int tree = action.Player << 8 | action.Subject;
                if (tree < ChopTree.All.Count) ChopTree.All[tree].ShowStrike(new Vector3(action.ToX, 0f, action.ToZ), action.FromX > 0.5f);
                return;
            }

            if (action.Kind == ActionKind.Crash)
            {
                if (action.Player < Vehicle.All.Count) Vehicle.All[action.Player].ShowCrash(new Vector3(action.FromX, action.FromY, action.FromZ), (CrashKind)action.Subject);
                return;
            }

            if (action.Kind == ActionKind.Beat)
            {
                int window = action.Player << 8 | action.Subject;
                if (window < windows.Length) windows[window].ShowBeat();
                return;
            }

            if (action.Kind == ActionKind.Knock)
            {
                LooseProp.Knock(action.Player << 8 | action.Subject, new Vector3(action.ToX, action.ToY, action.ToZ));
                return;
            }

            PlayerCharacter character = action.Player < members.Length ? members[action.Player]?.Character : null;
            if (character == null) return;

            switch (action.Kind)
            {
                case ActionKind.Shot:
                    character.Weapons.ShowShot(new Vector3(action.FromX, action.FromY, action.FromZ),
                        new Vector3(action.ToX, action.ToY, action.ToZ));
                    break;

                case ActionKind.Swing:
                    if (action.Subject <= (byte)MeleeMove.Block) character.Weapons.ShowSwing((MeleeMove)action.Subject);
                    break;

                case ActionKind.UseItem:
                    ItemConfig item = session.Catalog.ItemAt(action.Subject);
                    if (item != null) character.ShowItemUsed(item);
                    break;

                case ActionKind.Throw:
                    ItemConfig thrown = session.Catalog.ItemAt(action.Subject);
                    if (thrown != null && thrown.Throws != ThrowKind.None)
                    {
                        character.ShowThrown(thrown, new Vector3(action.FromX, action.FromY, action.FromZ), new Vector3(action.ToX, action.ToY, action.ToZ));
                    }

                    break;

                case ActionKind.Cough:
                    character.ShowCough();
                    break;

                case ActionKind.Craft:
                    if (action.Subject < character.Recipes.Count)
                    {
                        character.ShowCrafted(character.Recipes[action.Subject]);
                    }

                    break;
            }
        }

        // ---- Both ----

        private static InputMessage ToMessage(in PlayerIntent intent) => new InputMessage
        {
            MoveX = intent.Move.x,
            MoveZ = intent.Move.z,
            AimX = intent.AimPoint.x,
            AimY = intent.AimPoint.y,
            AimZ = intent.AimPoint.z,
            Sprint = intent.Sprint,
            Crouch = intent.Crouch,
            Light = intent.Light,
            Walk = intent.Walk,
            Aim = intent.Aim,
            Block = intent.Block,
            Jump = intent.Jump,
            Fire = intent.Fire,
            Reload = intent.Reload,
            Interact = intent.Interact,
            UseSlot = (sbyte)(intent.UseSlot ?? InputMessage.None),
            StoreSlot = (sbyte)(intent.StoreSlot ?? InputMessage.None),
            TakeSlot = (sbyte)(intent.TakeSlot ?? InputMessage.None),
            MoveFrom = (sbyte)(intent.MoveFrom ?? InputMessage.None),
            MoveTo = (sbyte)(intent.MoveTo ?? InputMessage.None),
            CloseBox = intent.CloseBox,
            RaiseSkill = (sbyte)((int?)intent.RaiseSkill ?? InputMessage.None),
            TreatPart = intent.TreatPart.HasValue ? (sbyte)intent.TreatPart.Value : InputMessage.None,
            DiscardSlot = (sbyte)(intent.DiscardSlot ?? InputMessage.None),
            Craft = (sbyte)(intent.Craft ?? InputMessage.None),
            SwitchWeapon = (sbyte)intent.SwitchWeapon,
            Build = intent.Build?.Action ?? BuildAction.None,
            BuildType = intent.Build?.Type ?? 0,
            BuildX = intent.Build?.X ?? 0f,
            BuildZ = intent.Build?.Z ?? 0f,
            BuildTurn = intent.Build?.Turn ?? 0,
            BuildTarget = intent.Build?.Target ?? 0
        };

        private static PlayerIntent ToIntent(in InputMessage input) => new PlayerIntent
        {
            Move = new Vector3(input.MoveX, 0f, input.MoveZ),
            AimPoint = new Vector3(input.AimX, input.AimY, input.AimZ),
            Sprint = input.Sprint,
            Crouch = input.Crouch,
            Light = input.Light,
            Walk = input.Walk,
            Aim = input.Aim,
            Block = input.Block,
            Jump = input.Jump,
            Fire = input.Fire,
            Reload = input.Reload,
            Interact = input.Interact,
            UseSlot = ToNullable(input.UseSlot),
            StoreSlot = ToNullable(input.StoreSlot),
            TakeSlot = ToNullable(input.TakeSlot),
            MoveFrom = ToNullable(input.MoveFrom),
            MoveTo = ToNullable(input.MoveTo),
            CloseBox = input.CloseBox,
            RaiseSkill = (Skill?)ToNullable(input.RaiseSkill),
            TreatPart = (BodyPart?)ToNullable(input.TreatPart),
            DiscardSlot = ToNullable(input.DiscardSlot),
            Craft = ToNullable(input.Craft),
            SwitchWeapon = input.SwitchWeapon,
            Build = ToOrder(input)
        };

        private static BuildOrder? ToOrder(in InputMessage input)
        {
            switch (input.Build)
            {
                case BuildAction.Place:
                    return BuildOrder.Place(input.BuildType, input.BuildX, input.BuildZ, input.BuildTurn);
                case BuildAction.Repair: return BuildOrder.Repair(input.BuildTarget);
                case BuildAction.TakeDown: return BuildOrder.TakeDown(input.BuildTarget);
                default: return null;
            }
        }

        private static int? ToNullable(sbyte value) => value == InputMessage.None ? (int?)null : value;
    }
}

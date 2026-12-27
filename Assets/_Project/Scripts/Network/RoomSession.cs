using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using ProjectZ.Core.Lan;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectZ.Network
{
    public enum RoomState
    {
        Offline,
        Searching,
        Connecting,
        InRoom
    }

    /// <summary>
    /// Creates, finds, joins and leaves a LAN room, and keeps its lobby. Discovery only finds the host;
    /// everything after that goes through Netcode for GameObjects.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class RoomSession : MonoBehaviour
    {
        private const string LobbyMessage = "ProjectZ.Lobby";
        private const string ReadyMessage = "ProjectZ.Ready";

        // Sent as the reason when the host turns someone away. They are shown as they are.
        private const string ReasonFull = "The room is full.";
        private const string ReasonVersion = "The host runs a different version of the game.";
        private const string ReasonClosed = "The host closed the room.";

        [SerializeField, Min(0.5f)] private float searchSeconds = 4f;
        [SerializeField, Min(0.1f)] private float duplicateCheckSeconds = 0.6f;
        [SerializeField, Min(1)] private int connectAttempts = 6;

        private readonly List<LobbyPlayer> players = new List<LobbyPlayer>();
        private readonly Dictionary<ulong, string> approvedNames = new Dictionary<ulong, string>();
        private NetworkManager network;
        private UnityTransport transport;
        private RoomBeacon beacon;
        private Coroutine search;
        private RoomSearch activeSearch;
        private long roomId;
        private string endMessage;

        /// <summary>Raised when anything shown in the menu may have changed.</summary>
        public event Action Changed;

        public RoomState State { get; private set; }

        /// <summary>What to tell the player: progress, or why something failed. Empty when there is nothing.</summary>
        public string Message { get; private set; } = "";

        /// <summary>Known to the host, and to those who joined by code.</summary>
        public string Code { get; private set; }

        public bool IsHost => network.IsHost;
        public ulong LocalId => network.LocalClientId;
        public IReadOnlyList<LobbyPlayer> Players => players;

        /// <summary>More than one entry only when several rooms share the code. The player then picks one.</summary>
        public IReadOnlyList<FoundRoom> FoundRooms { get; private set; } = Array.Empty<FoundRoom>();

        private void Awake()
        {
            network = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            transport.MaxConnectAttempts = connectAttempts;
            network.NetworkConfig ??= new NetworkConfig();
            network.NetworkConfig.NetworkTransport = transport;
            network.NetworkConfig.ConnectionApproval = true;
            // The lobby has nothing to load. Phase 4 step 2 turns this on to load the town for everyone.
            network.NetworkConfig.EnableSceneManagement = false;
            network.ConnectionApprovalCallback = Approve;
            network.OnClientConnectedCallback += OnConnected;
            network.OnClientDisconnectCallback += OnDisconnected;
            network.OnClientStopped += OnStopped;
        }

        // Netcode marks its object to survive scene changes. The lobby belongs to the menu, and a second one
        // would appear on every return to it.
        private void Start() => SceneManager.MoveGameObjectToScene(gameObject, SceneManager.GetActiveScene());

        private void Update() => beacon?.Poll();

        private void OnDestroy()
        {
            beacon?.Dispose();
            activeSearch?.Dispose();
            if (network == null) return;
            network.OnClientConnectedCallback -= OnConnected;
            network.OnClientDisconnectCallback -= OnDisconnected;
            network.OnClientStopped -= OnStopped;
        }

        public void CreateRoom(string playerName)
        {
            if (State == RoomState.Offline) search = StartCoroutine(CreateRoomWithFreeCode(playerName));
        }

        public void JoinByCode(string code, string playerName)
        {
            if (State != RoomState.Offline) return;
            code = code.Trim();
            if (RoomCode.IsValid(code)) search = StartCoroutine(FindAndJoin(code, playerName));
            else SetState(RoomState.Offline, $"A room code has {RoomCode.Length} digits.");
        }

        public void JoinFound(FoundRoom room, string playerName)
        {
            if (State == RoomState.Offline) Connect(room.Address, room.Info.GamePort, room.Info.Code, playerName);
        }

        public void JoinByAddress(string address, string port, string playerName)
        {
            if (State != RoomState.Offline) return;
            if (!IPAddress.TryParse(address.Trim(), out IPAddress ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                SetState(RoomState.Offline, "Enter an address such as 192.168.1.20.");
            }
            else if (!ushort.TryParse(port.Trim(), out ushort portNumber) || portNumber == 0)
            {
                SetState(RoomState.Offline, $"Enter a port such as {LanProtocol.GamePort}.");
            }
            else
            {
                Connect(ip, portNumber, null, playerName);
            }
        }

        public void SetReady(bool isReady)
        {
            if (State != RoomState.InRoom) return;
            if (IsHost)
            {
                SetReady(LocalId, isReady);
                return;
            }

            using (var writer = new FastBufferWriter(1, Allocator.Temp))
            {
                writer.WriteByteSafe(isReady ? (byte)1 : (byte)0);
                network.CustomMessagingManager.SendNamedMessage(
                    ReadyMessage, NetworkManager.ServerClientId, writer);
            }
        }

        /// <summary>Leaves the room, or cancels a search or a connection attempt.</summary>
        public void Leave()
        {
            if (search != null) StopCoroutine(search);
            search = null;
            activeSearch?.Dispose();
            activeSearch = null;
            endMessage = "";
            if (network.IsHost)
            {
                foreach (LobbyPlayer player in players.ToArray())
                {
                    if (!player.IsHost) network.DisconnectClient(player.Id, ReasonClosed);
                }
            }

            if (network.IsListening) network.Shutdown();
            else SetState(RoomState.Offline, "");
        }

        private IEnumerator CreateRoomWithFreeCode(string playerName)
        {
            SetState(RoomState.Searching, "Creating the room...");
            var random = new System.Random();
            string code;
            do
            {
                code = RoomCode.Create(random);
                yield return Search(code, duplicateCheckSeconds);
            }
            while (FoundRooms.Count > 0);

            search = null;
            roomId = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);
            Code = code;
            endMessage = "The room could not be opened. "
                + $"Port {LanProtocol.GamePort} may be in use by another room on this computer.";
            network.NetworkConfig.ConnectionData = LanMessages.WriteJoinRequest(PlayerName.Clean(playerName));
            transport.SetConnectionData("127.0.0.1", LanProtocol.GamePort, "0.0.0.0");
            SetState(RoomState.Connecting, "Creating the room...");
            if (!network.StartHost())
            {
                SetState(RoomState.Offline, endMessage);
                yield break;
            }

            network.CustomMessagingManager.RegisterNamedMessageHandler(ReadyMessage, OnReadyMessage);
            string warning = "";
            try
            {
                beacon = new RoomBeacon(DescribeRoom);
            }
            catch (SocketException)
            {
                warning = $"Others cannot find this room by code, because port {LanProtocol.DiscoveryPort} is in use. "
                    + "They can still join by address.";
            }

            endMessage = "The room was closed.";
            SetState(RoomState.InRoom, warning);
        }

        private IEnumerator FindAndJoin(string code, string playerName)
        {
            SetState(RoomState.Searching, $"Searching for room {code}...");
            yield return Search(code, searchSeconds);
            search = null;
            if (FoundRooms.Count == 0)
            {
                SetState(RoomState.Offline, $"Room {code} was not found. Check the code, that both computers are on "
                    + "the same network, and that the host's firewall allows the game. You can also join by address.");
            }
            else if (FoundRooms.Count > 1)
            {
                SetState(RoomState.Offline, "More than one room has this code. Pick one:");
            }
            else
            {
                FoundRoom room = FoundRooms[0];
                Connect(room.Address, room.Info.GamePort, code, playerName);
            }
        }

        private IEnumerator Search(string code, float seconds)
        {
            FoundRooms = Array.Empty<FoundRoom>();
            try
            {
                activeSearch = new RoomSearch(code, seconds, LanAddresses.SearchTargets());
            }
            catch (SocketException)
            {
                // No usable network. The caller reports that nothing was found.
                yield break;
            }

            while (!activeSearch.IsFinished)
            {
                activeSearch.Poll(Time.unscaledDeltaTime);
                yield return null;
            }

            FoundRooms = activeSearch.Rooms;
            activeSearch.Dispose();
            activeSearch = null;
        }

        private void Connect(IPAddress address, ushort port, string code, string playerName)
        {
            FoundRooms = Array.Empty<FoundRoom>();
            Code = code;
            endMessage = $"No answer from {address}:{port}. Check the address, and that the host's firewall "
                + "allows the game.";
            network.NetworkConfig.ConnectionData = LanMessages.WriteJoinRequest(PlayerName.Clean(playerName));
            transport.SetConnectionData(address.ToString(), port);
            SetState(RoomState.Connecting, $"Connecting to {address}:{port}...");
            if (!network.StartClient())
            {
                SetState(RoomState.Offline, "The connection could not be started.");
                return;
            }

            network.CustomMessagingManager.RegisterNamedMessageHandler(LobbyMessage, OnLobbyMessage);
        }

        private RoomInfo DescribeRoom() => new RoomInfo
        {
            RoomId = roomId,
            Code = Code,
            HostName = players.Count > 0 ? players[0].Name : PlayerName.Fallback,
            GamePort = LanProtocol.GamePort,
            Players = players.Count
        };

        private void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            if (!LanMessages.TryReadJoinRequest(request.Payload, out string playerName))
            {
                response.Reason = ReasonVersion;
            }
            else if (approvedNames.Count >= LanProtocol.MaxPlayers)
            {
                response.Reason = ReasonFull;
            }
            else
            {
                response.Approved = true;
                approvedNames[request.ClientNetworkId] = playerName;
            }
        }

        private void OnConnected(ulong id)
        {
            if (network.IsServer)
            {
                players.Add(new LobbyPlayer(id, approvedNames[id], false, id == NetworkManager.ServerClientId));
                SendLobby();
            }
            else
            {
                endMessage = "The connection to the host was lost.";
                SetState(RoomState.InRoom, "");
            }
        }

        private void OnDisconnected(ulong id)
        {
            if (network.IsServer)
            {
                approvedNames.Remove(id);
                if (players.RemoveAll(player => player.Id == id) > 0) SendLobby();
                return;
            }

            // Netcode fills in its own technical text when the host gave no reason.
            string reason = network.DisconnectReason;
            if (reason == ReasonFull || reason == ReasonVersion || reason == ReasonClosed) endMessage = reason;
        }

        private void OnStopped(bool wasHost)
        {
            beacon?.Dispose();
            beacon = null;
            players.Clear();
            approvedNames.Clear();
            SetState(RoomState.Offline, endMessage);
        }

        private void SetReady(ulong id, bool isReady)
        {
            int index = players.FindIndex(player => player.Id == id);
            if (index < 0) return;
            players[index] = new LobbyPlayer(id, players[index].Name, isReady, players[index].IsHost);
            SendLobby();
        }

        private void SendLobby()
        {
            // Netcode still reports disconnects while it shuts down, when it can no longer send.
            if (network.CustomMessagingManager == null) return;

            byte[] bytes = LanMessages.WriteLobby(players);
            using (var writer = new FastBufferWriter(bytes.Length, Allocator.Temp))
            {
                writer.WriteBytesSafe(bytes);
                foreach (LobbyPlayer player in players)
                {
                    if (player.IsHost) continue;
                    network.CustomMessagingManager.SendNamedMessage(LobbyMessage, player.Id, writer);
                }
            }

            Changed?.Invoke();
        }

        // The sender's id comes from Netcode, so a client can only change its own state.
        private void OnReadyMessage(ulong sender, FastBufferReader reader)
        {
            byte[] bytes = ReadAll(reader);
            if (bytes.Length == 1) SetReady(sender, bytes[0] == 1);
        }

        private void OnLobbyMessage(ulong sender, FastBufferReader reader)
        {
            if (!LanMessages.TryReadLobby(ReadAll(reader), out List<LobbyPlayer> read)) return;
            players.Clear();
            players.AddRange(read);
            Changed?.Invoke();
        }

        private static byte[] ReadAll(FastBufferReader reader)
        {
            var bytes = new byte[reader.Length - reader.Position];
            reader.ReadBytesSafe(ref bytes, bytes.Length);
            return bytes;
        }

        private void SetState(RoomState state, string message)
        {
            State = state;
            Message = message;
            Changed?.Invoke();
        }
    }
}

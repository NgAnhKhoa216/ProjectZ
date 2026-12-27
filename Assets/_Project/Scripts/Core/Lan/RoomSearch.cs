using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace ProjectZ.Core.Lan
{
    /// <summary>A room that answered, and where.</summary>
    public readonly struct FoundRoom
    {
        public FoundRoom(RoomInfo info, IPAddress address)
        {
            Info = info;
            Address = address;
        }

        public RoomInfo Info { get; }
        public IPAddress Address { get; }
    }

    /// <summary>
    /// The joining side of discovery: asks the network who has a code. Call Poll every frame until
    /// IsFinished. It never blocks.
    /// </summary>
    public sealed class RoomSearch : IDisposable
    {
        private const float SecondsBetweenQueries = 0.4f;

        /// <summary>Extra wait after the first answer, in case a second room has the same code.</summary>
        private const float SecondsAfterFirstAnswer = 0.5f;

        private readonly Socket socket;
        private readonly byte[] query;
        private readonly string code;
        private readonly int port;
        private readonly IReadOnlyList<IPAddress> targets;
        private readonly byte[] buffer = new byte[512];
        private readonly List<FoundRoom> rooms = new List<FoundRoom>();
        private float secondsLeft;
        private float untilNextQuery;

        /// <exception cref="SocketException">This computer has no usable network.</exception>
        public RoomSearch(string code, float seconds, IReadOnlyList<IPAddress> targets,
            int port = LanProtocol.DiscoveryPort)
        {
            this.code = code;
            this.port = port;
            this.targets = targets;
            secondsLeft = seconds;
            query = LanMessages.WriteRoomQuery(code);
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.EnableBroadcast = true;
            socket.Bind(new IPEndPoint(IPAddress.Any, 0));
        }

        public IReadOnlyList<FoundRoom> Rooms => rooms;
        public bool IsFinished => secondsLeft <= 0f;

        /// <summary>A host answered that runs another version of the game.</summary>
        public bool FoundOtherVersion { get; private set; }

        public void Poll(float deltaTime)
        {
            if (IsFinished) return;
            secondsLeft -= deltaTime;
            untilNextQuery -= deltaTime;
            if (untilNextQuery <= 0f)
            {
                untilNextQuery = SecondsBetweenQueries;
                foreach (IPAddress target in targets)
                {
                    UdpPackets.TrySend(socket, query, new IPEndPoint(target, port));
                }
            }

            while (UdpPackets.TryReceive(socket, buffer, out byte[] packet, out IPEndPoint sender))
            {
                FoundOtherVersion |= LanMessages.IsOtherVersion(packet);
                if (!LanMessages.TryReadRoomReply(packet, out RoomInfo room) || room.Code != code) continue;

                // The same room can answer through several adapters.
                if (rooms.Exists(known => known.Info.RoomId == room.RoomId)) continue;
                rooms.Add(new FoundRoom(room, sender.Address));
                secondsLeft = Math.Min(secondsLeft, SecondsAfterFirstAnswer);
            }
        }

        public void Dispose() => socket.Dispose();
    }
}

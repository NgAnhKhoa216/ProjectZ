using System;
using System.Net;
using System.Net.Sockets;

namespace ProjectZ.Core.Lan
{
    /// <summary>
    /// The host's side of discovery: answers searches for its own code and stays silent for others.
    /// Call Poll every frame. It never blocks.
    /// </summary>
    public sealed class RoomBeacon : IDisposable
    {
        private const int MaxPacketsPerPoll = 32;

        private readonly Func<RoomInfo> describeRoom;
        private readonly Socket socket;
        private readonly byte[] buffer = new byte[512];

        /// <exception cref="SocketException">The port is taken, for example by another room on this computer.</exception>
        public RoomBeacon(Func<RoomInfo> describeRoom, int port = LanProtocol.DiscoveryPort)
        {
            this.describeRoom = describeRoom;
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            try
            {
                // Unity's Mono shares UDP ports on Linux by default, which would hide that the port is taken.
                socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, false);
                socket.Bind(new IPEndPoint(IPAddress.Any, port));
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        public int Port => ((IPEndPoint)socket.LocalEndPoint).Port;

        public void Poll()
        {
            for (int i = 0; i < MaxPacketsPerPoll; i++)
            {
                if (!UdpPackets.TryReceive(socket, buffer, out byte[] packet, out IPEndPoint sender)) return;
                if (LanMessages.IsOtherVersion(packet))
                {
                    UdpPackets.TrySend(socket, LanMessages.WriteVersionNotice(), sender);
                    continue;
                }

                if (!LanMessages.TryReadRoomQuery(packet, out string code)) continue;

                RoomInfo room = describeRoom();
                if (room.Code == code) UdpPackets.TrySend(socket, LanMessages.WriteRoomReply(room), sender);
            }
        }

        public void Dispose() => socket.Dispose();
    }

    /// <summary>UDP calls that treat network trouble as no packet instead of an exception.</summary>
    internal static class UdpPackets
    {
        public static bool TryReceive(Socket socket, byte[] buffer, out byte[] packet, out IPEndPoint sender)
        {
            packet = null;
            sender = null;
            while (socket.Available > 0)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                try
                {
                    int length = socket.ReceiveFrom(buffer, ref from);
                    packet = new byte[length];
                    Array.Copy(buffer, packet, length);
                    sender = (IPEndPoint)from;
                    return true;
                }
                catch (SocketException)
                {
                    // Windows reports an earlier send that nobody received, and packets that are too long.
                }
            }

            return false;
        }

        public static bool TrySend(Socket socket, byte[] packet, IPEndPoint target)
        {
            try
            {
                socket.SendTo(packet, target);
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectZ.Core.Lan
{
    /// <summary>Numbers both sides must agree on.</summary>
    public static class LanProtocol
    {
        /// <summary>Raise it whenever a message changes, so different versions refuse each other clearly.</summary>
        public const ushort Version = 43;

        public const int MaxPlayers = 4;
        public const ushort GamePort = 7777;
        public const ushort DiscoveryPort = 47777;
    }

    /// <summary>What a room tells someone who searches for its code.</summary>
    public sealed class RoomInfo
    {
        /// <summary>Random per room. Tells two rooms apart, and one room heard twice.</summary>
        public long RoomId { get; set; }

        public string Code { get; set; }
        public string HostName { get; set; }
        public ushort GamePort { get; set; }
        public int Players { get; set; }
    }

    /// <summary>One line of the lobby.</summary>
    public readonly struct LobbyPlayer
    {
        public LobbyPlayer(ulong id, string name, bool isReady, bool isHost, Role role = Role.None)
        {
            Role = role;
            Id = id;
            Name = name;
            IsReady = isReady;
            IsHost = isHost;
        }

        public ulong Id { get; }
        public string Name { get; }
        public bool IsReady { get; }
        public bool IsHost { get; }
        public Role Role { get; }
    }

    /// <summary>
    /// Writes and reads every LAN message. Reading never throws: bytes from the network can be anything.
    /// BinaryWriter is little-endian on every platform, so Windows and Linux agree.
    /// </summary>
    public static class LanMessages
    {
        private const uint Magic = 0x4E4C5A50; // "PZLN"

        internal enum Kind : byte
        {
            RoomQuery = 1,
            RoomReply = 2,
            JoinRequest = 3,
            Lobby = 4,
            StartGame = 5,
            Input = 6,
            World = 7,
            Owner = 8,
            Action = 9,
            Structures = 10,
            Drops = 11,
            Crowd = 12
        }

        public static byte[] WriteRoomQuery(string code) => Write(Kind.RoomQuery, writer => writer.Write(code));

        public static bool TryReadRoomQuery(byte[] bytes, out string code)
        {
            string read = null;
            bool ok = TryRead(bytes, Kind.RoomQuery, reader => read = reader.ReadString()) && RoomCode.IsValid(read);
            code = ok ? read : null;
            return ok;
        }

        /// <summary>Answers a search from another version. Only the header, which every version can read.</summary>
        public static byte[] WriteVersionNotice() => Write(Kind.RoomReply, _ => { });

        /// <summary>True for a message of this game, but of another version.</summary>
        public static bool IsOtherVersion(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 6) return false;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            {
                return reader.ReadUInt32() == Magic && reader.ReadUInt16() != LanProtocol.Version;
            }
        }

        public static byte[] WriteRoomReply(RoomInfo room) => Write(Kind.RoomReply, writer =>
        {
            writer.Write(room.RoomId);
            writer.Write(room.Code);
            writer.Write(room.HostName);
            writer.Write(room.GamePort);
            writer.Write((byte)room.Players);
        });

        public static bool TryReadRoomReply(byte[] bytes, out RoomInfo room)
        {
            var read = new RoomInfo();
            bool ok = TryRead(bytes, Kind.RoomReply, reader =>
            {
                read.RoomId = reader.ReadInt64();
                read.Code = reader.ReadString();
                read.HostName = PlayerName.Clean(reader.ReadString());
                read.GamePort = reader.ReadUInt16();
                read.Players = reader.ReadByte();
            }) && RoomCode.IsValid(read.Code) && read.GamePort != 0;
            room = ok ? read : null;
            return ok;
        }

        public static byte[] WriteJoinRequest(string playerName) =>
            Write(Kind.JoinRequest, writer => writer.Write(playerName));

        /// <summary>False for another game or another version of this one.</summary>
        public static bool TryReadJoinRequest(byte[] bytes, out string playerName)
        {
            string read = null;
            bool ok = TryRead(bytes, Kind.JoinRequest, reader => read = PlayerName.Clean(reader.ReadString()));
            playerName = ok ? read : null;
            return ok;
        }

        public static byte[] WriteLobby(IReadOnlyList<LobbyPlayer> players) => WritePlayers(Kind.Lobby, players);

        public static bool TryReadLobby(byte[] bytes, out List<LobbyPlayer> players) =>
            TryReadPlayers(bytes, Kind.Lobby, out players);

        /// <summary>The players of the game that starts now. Their order gives everyone's index.</summary>
        public static byte[] WriteStartGame(IReadOnlyList<LobbyPlayer> players) =>
            WritePlayers(Kind.StartGame, players);

        public static bool TryReadStartGame(byte[] bytes, out List<LobbyPlayer> players) =>
            TryReadPlayers(bytes, Kind.StartGame, out players);

        private static byte[] WritePlayers(Kind kind, IReadOnlyList<LobbyPlayer> players) => Write(kind, writer =>
        {
            writer.Write((byte)players.Count);
            foreach (LobbyPlayer player in players)
            {
                writer.Write(player.Id);
                writer.Write(player.Name);
                writer.Write(player.IsReady);
                writer.Write(player.IsHost);
                writer.Write((byte)player.Role);
            }
        });

        private static bool TryReadPlayers(byte[] bytes, Kind kind, out List<LobbyPlayer> players)
        {
            var read = new List<LobbyPlayer>();
            bool ok = TryRead(bytes, kind, reader =>
            {
                int count = reader.ReadByte();
                if (count > LanProtocol.MaxPlayers) throw new FormatException("Too many players");
                for (int i = 0; i < count; i++)
                {
                    read.Add(new LobbyPlayer(reader.ReadUInt64(), PlayerName.Clean(reader.ReadString()),
                        reader.ReadBoolean(), reader.ReadBoolean(), ReadRole(reader.ReadByte())));
                }
            });
            players = ok ? read : null;
            return ok;
        }

        /// <summary>What a guest tells the host about itself: whether it is ready, and its role.</summary>
        public static byte[] WriteReady(bool isReady, Role role) => new[] { isReady ? (byte)1 : (byte)0, (byte)role };

        public static bool TryReadReady(byte[] bytes, out bool isReady, out Role role)
        {
            bool ok = bytes != null && bytes.Length == 2 && bytes[0] <= 1 && bytes[1] < RoleTraits.Count;
            isReady = ok && bytes[0] == 1;
            role = ok ? (Role)bytes[1] : Role.None;
            return ok;
        }

        private static Role ReadRole(byte number) => number < RoleTraits.Count ? (Role)number : throw new FormatException("Unknown role");

        internal static byte[] Write(Kind kind, Action<BinaryWriter> body)
        {
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(Magic);
                writer.Write(LanProtocol.Version);
                writer.Write((byte)kind);
                body(writer);
            }

            return stream.ToArray();
        }

        internal static bool TryRead(byte[] bytes, Kind kind, Action<BinaryReader> body)
        {
            if (bytes == null) return false;
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8))
                {
                    if (reader.ReadUInt32() != Magic || reader.ReadUInt16() != LanProtocol.Version
                        || reader.ReadByte() != (byte)kind) return false;
                    body(reader);
                    return true;
                }
            }
            catch (Exception exception) when (exception is IOException || exception is FormatException
                || exception is ArgumentException)
            {
                return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Net;
using NUnit.Framework;
using ProjectZ.Core;
using ProjectZ.Core.Lan;

namespace ProjectZ.Tests
{
    public sealed class LanMessagesTests
    {
        private const string Code = "012345";

        private static RoomInfo CreateRoom() =>
            new RoomInfo { RoomId = 42, Code = Code, HostName = "Khoa", GamePort = 7777, Players = 2 };

        [Test]
        public void RoomReply_RoundTrip_KeepsEveryField()
        {
            Assert.That(LanMessages.TryReadRoomReply(LanMessages.WriteRoomReply(CreateRoom()), out RoomInfo read), Is.True);

            Assert.That(read.RoomId, Is.EqualTo(42));
            Assert.That(read.Code, Is.EqualTo(Code));
            Assert.That(read.HostName, Is.EqualTo("Khoa"));
            Assert.That(read.GamePort, Is.EqualTo(7777));
            Assert.That(read.Players, Is.EqualTo(2));
        }

        [Test]
        public void Lobby_RoundTrip_KeepsPlayersAndAccents()
        {
            var players = new List<LobbyPlayer>
            {
                new LobbyPlayer(0, "Nguyễn", true, true), new LobbyPlayer(3, "Bob", false, false, Role.Hunter)
            };

            Assert.That(LanMessages.TryReadLobby(LanMessages.WriteLobby(players), out List<LobbyPlayer> read), Is.True);
            Assert.That(read, Is.EqualTo(players));
        }

        [Test]
        public void Ready_RoundTrip_AndRejectsWhatIsNoRole()
        {
            Assert.That(LanMessages.TryReadReady(LanMessages.WriteReady(true, Role.Doctor), out bool isReady, out Role role), Is.True);
            Assert.That((isReady, role), Is.EqualTo((true, Role.Doctor)));
            foreach (byte[] bad in new[] { null, new byte[0], new byte[] { 1 }, new byte[] { 2, 0 }, new byte[] { 1, 99 } })
            {
                Assert.That(LanMessages.TryReadReady(bad, out _, out _), Is.False);
            }
        }

        [Test]
        public void Lobby_FourLongestNames_FitsInOneNetworkPacket()
        {
            var players = new List<LobbyPlayer>();
            string longest = new string('ễ', PlayerName.MaxLength);
            for (ulong i = 0; i < LanProtocol.MaxPlayers; i++) players.Add(new LobbyPlayer(i, longest, true, true));

            Assert.That(LanMessages.WriteLobby(players).Length, Is.LessThan(1000));
        }

        [Test]
        public void TryRead_CutShortAnywhere_IsRejectedWithoutThrowing()
        {
            byte[] whole = LanMessages.WriteRoomReply(CreateRoom());

            for (int length = 0; length < whole.Length; length++)
            {
                var cut = new byte[length];
                Array.Copy(whole, cut, length);
                Assert.That(LanMessages.TryReadRoomReply(cut, out _), Is.False, $"{length} bytes");
            }
        }

        [Test]
        public void TryRead_RandomBytesAfterValidHeader_NeverThrows()
        {
            // Fixed seed: the same bytes every run.
            var random = new Random(1);
            byte[] lobby = LanMessages.WriteLobby(new[] { new LobbyPlayer(1, "A", true, true) });
            for (int i = 0; i < 2000; i++)
            {
                for (int j = 7; j < lobby.Length; j++) lobby[j] = (byte)random.Next(256);
                Assert.DoesNotThrow(() => LanMessages.TryReadLobby(lobby, out _));
            }
        }

        [Test]
        public void TryRead_OtherVersionOrKind_IsRejected()
        {
            byte[] request = LanMessages.WriteJoinRequest("Bob");
            Assert.That(LanMessages.TryReadRoomQuery(request, out _), Is.False);

            request[4]++;
            Assert.That(LanMessages.TryReadJoinRequest(request, out _), Is.False);
        }

        [TestCase("  Bob ", "Bob")]
        [TestCase("<b>Bob</b>", "bBob/b")]
        [TestCase("a\nb", "ab")]
        [TestCase("   ", PlayerName.Fallback)]
        [TestCase(null, PlayerName.Fallback)]
        [TestCase("12345678901234567890", "1234567890123456")]
        public void PlayerNameClean_MakesNamesSafe(string typed, string expected)
        {
            Assert.That(PlayerName.Clean(typed), Is.EqualTo(expected));
        }

        [TestCase("000000", true)]
        [TestCase("12345", false)]
        [TestCase("12345a", false)]
        [TestCase("１２３４５６", false)]
        [TestCase(null, false)]
        public void RoomCodeIsValid_AcceptsOnlySixPlainDigits(string code, bool expected)
        {
            Assert.That(RoomCode.IsValid(code), Is.EqualTo(expected));
        }

        [TestCase("192.168.1.20", "255.255.255.0", "192.168.1.255")]
        [TestCase("10.0.5.7", "255.255.252.0", "10.0.7.255")]
        public void BroadcastOf_UsesTheMask(string address, string mask, string expected)
        {
            Assert.That(LanAddresses.BroadcastOf(IPAddress.Parse(address), IPAddress.Parse(mask)),
                Is.EqualTo(IPAddress.Parse(expected)));
        }
    }
}

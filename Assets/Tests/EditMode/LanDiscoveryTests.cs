using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;
using ProjectZ.Core.Lan;

namespace ProjectZ.Tests
{
    /// <summary>Integration test: real UDP, but only inside this computer and on ports the system picks.</summary>
    public sealed class LanDiscoveryTests
    {
        private const string Code = "123456";
        private const float Step = 0.05f;
        private static readonly IPAddress[] ThisComputer = { IPAddress.Loopback };

        private static RoomInfo Room(long id, string code) =>
            new RoomInfo { RoomId = id, Code = code, HostName = "Host", GamePort = 7777, Players = 1 };

        private static IReadOnlyList<FoundRoom> Run(RoomSearch search, params RoomBeacon[] beacons)
        {
            // Bounded: each step takes 0.05 off a search of at most 1 second.
            while (!search.IsFinished)
            {
                search.Poll(Step);
                Thread.Sleep(2);
                foreach (RoomBeacon beacon in beacons) beacon.Poll();
                Thread.Sleep(2);
            }

            return search.Rooms;
        }

        [Test]
        public void Search_MatchingCode_FindsTheRoomOnce()
        {
            using (var beacon = new RoomBeacon(() => Room(7, Code), 0))
            using (var search = new RoomSearch(Code, 1f, new[] { IPAddress.Loopback, IPAddress.Loopback }, beacon.Port))
            {
                IReadOnlyList<FoundRoom> rooms = Run(search, beacon);

                Assert.That(rooms.Count, Is.EqualTo(1));
                Assert.That(rooms[0].Info.RoomId, Is.EqualTo(7));
                Assert.That(rooms[0].Address, Is.EqualTo(IPAddress.Loopback));
            }
        }

        [Test]
        public void Search_OtherCode_FindsNothing()
        {
            using (var beacon = new RoomBeacon(() => Room(7, "654321"), 0))
            using (var search = new RoomSearch(Code, 1f, ThisComputer, beacon.Port))
            {
                Assert.That(Run(search, beacon), Is.Empty);
            }
        }

        [Test]
        public void Search_NobodyListening_EndsQuietly()
        {
            int port;
            using (var beacon = new RoomBeacon(() => Room(7, Code), 0)) port = beacon.Port;

            using (var search = new RoomSearch(Code, 1f, ThisComputer, port))
            {
                Assert.That(Run(search), Is.Empty);
            }
        }

        [Test]
        public void Beacon_GarbageFirst_StillAnswersTheNextSearch()
        {
            using (var beacon = new RoomBeacon(() => Room(7, Code), 0))
            using (var stranger = new UdpClient())
            using (var search = new RoomSearch(Code, 1f, ThisComputer, beacon.Port))
            {
                var target = new IPEndPoint(IPAddress.Loopback, beacon.Port);
                stranger.Send(new byte[] { 1, 2, 3 }, 3, target);
                stranger.Send(new byte[2000], 2000, target);

                Assert.That(Run(search, beacon).Count, Is.EqualTo(1));
            }
        }

        [Test]
        public void Beacon_SearchFromOtherVersion_IsToldSo()
        {
            using (var beacon = new RoomBeacon(() => Room(7, Code), 0))
            using (var older = new UdpClient())
            {
                byte[] query = LanMessages.WriteRoomQuery(Code);
                query[4]++;
                older.Client.ReceiveTimeout = 1000;
                older.Send(query, query.Length, new IPEndPoint(IPAddress.Loopback, beacon.Port));
                Thread.Sleep(20);
                beacon.Poll();

                var sender = new IPEndPoint(IPAddress.Any, 0);
                Assert.That(older.Receive(ref sender), Is.EqualTo(LanMessages.WriteVersionNotice()));
            }
        }

        [Test]
        public void Search_HostHasOtherVersion_ReportsItInsteadOfARoom()
        {
            using (var host = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            using (var search = new RoomSearch(Code, 1f, ThisComputer, ((IPEndPoint)host.Client.LocalEndPoint).Port))
            {
                search.Poll(Step);
                host.Client.ReceiveTimeout = 1000;
                var guest = new IPEndPoint(IPAddress.Any, 0);
                host.Receive(ref guest);
                byte[] notice = LanMessages.WriteVersionNotice();
                notice[4]++;
                host.Send(notice, notice.Length, guest);
                Thread.Sleep(20);
                search.Poll(Step);

                Assert.That(search.FoundOtherVersion, Is.True);
                Assert.That(search.Rooms, Is.Empty);
            }
        }

        [Test]
        public void Beacon_PortTaken_ThrowsSoTheHostCanSayWhy()
        {
            using (var beacon = new RoomBeacon(() => Room(7, Code), 0))
            {
                Assert.Throws<SocketException>(() => new RoomBeacon(() => Room(8, Code), beacon.Port).Dispose());
            }
        }

        [Test]
        public void SearchTargets_AlwaysIncludeBroadcastAndThisComputer()
        {
            List<IPAddress> targets = LanAddresses.SearchTargets();

            Assert.That(targets, Does.Contain(IPAddress.Broadcast));
            Assert.That(targets, Does.Contain(IPAddress.Loopback));
        }
    }
}

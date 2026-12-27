using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ProjectZ.Core.Lan
{
    /// <summary>IPv4 addresses of this computer's active network adapters.</summary>
    public static class LanAddresses
    {
        /// <summary>Addresses to show, so that someone can connect by hand.</summary>
        public static List<IPAddress> Own()
        {
            var result = new List<IPAddress>();
            ForEachAdapter((address, _) => result.Add(address));
            return result;
        }

        /// <summary>
        /// Where to send a search. Each adapter gets its own broadcast, because the general one may leave
        /// through only one of them. Loopback finds a room on the same computer.
        /// </summary>
        public static List<IPAddress> SearchTargets()
        {
            var result = new List<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
            ForEachAdapter((address, mask) =>
            {
                IPAddress broadcast = BroadcastOf(address, mask);
                if (!result.Contains(broadcast)) result.Add(broadcast);
            });
            return result;
        }

        public static IPAddress BroadcastOf(IPAddress address, IPAddress mask)
        {
            byte[] bytes = address.GetAddressBytes();
            byte[] maskBytes = mask.GetAddressBytes();
            for (int i = 0; i < bytes.Length; i++) bytes[i] |= (byte)~maskBytes[i];
            return new IPAddress(bytes);
        }

        private static void ForEachAdapter(Action<IPAddress, IPAddress> action)
        {
            try
            {
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus == OperationalStatus.Down
                        || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation info in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if (info.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        if (IPAddress.IsLoopback(info.Address) || info.IPv4Mask == null) continue;
                        action(info.Address, info.IPv4Mask);
                    }
                }
            }
            catch (NetworkInformationException)
            {
                // The system refused the list. The general broadcast and connecting by hand still work.
            }
        }
    }
}

using System;

namespace ProjectZ.Core.Lan
{
    /// <summary>The 6-digit code that names a room on the local network.</summary>
    public static class RoomCode
    {
        public const int Length = 6;

        public static string Create(Random random) => random.Next(0, 1000000).ToString("D6");

        public static bool IsValid(string code)
        {
            if (code == null || code.Length != Length) return false;
            foreach (char digit in code)
            {
                if (digit < '0' || digit > '9') return false;
            }

            return true;
        }
    }
}

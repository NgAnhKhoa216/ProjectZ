using System.Collections.Generic;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// What the player at this computer has fought, picked up or seen, for the guide book. It belongs to the computer
    /// and not to a game, so nobody has to learn the same things again after they died.
    /// </summary>
    public static class Knowledge
    {
        private const string Key = "Knowledge";
        private static HashSet<string> known;

        /// <summary>Goes up with everything new, so that an open book knows when to write it down.</summary>
        public static int Version { get; private set; }

        private static HashSet<string> Known => known ??= new HashSet<string>(PlayerPrefs.GetString(Key, "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries));

        public static bool Has(string thing) => Known.Contains(thing);

        /// <summary>Returns whether it is new.</summary>
        public static bool Learn(string thing)
        {
            if (!Known.Add(thing)) return false;
            PlayerPrefs.SetString(Key, string.Join(",", Known));
            Version++;
            return true;
        }

        /// <summary>An empty book, as on the first day.</summary>
        public static void Forget()
        {
            Known.Clear();
            PlayerPrefs.DeleteKey(Key);
            Version++;
        }
    }
}

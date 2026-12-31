namespace ProjectZ.Core
{
    /// <summary>
    /// Every place that something can be dragged from and to, as one number that also goes over the network:
    /// first the slots of the bag, then those of the open box, and then what is worn.
    /// </summary>
    public static class ItemPlace
    {
        /// <summary>Wherever there is room in the bag.</summary>
        public const int AnyInBag = 39;
        public const int Box = 40;
        public const int Weapon = 100;
        public const int Head = 104;
        public const int Torso = 105;

        /// <summary>Into the open box, or onto the ground when there is none.</summary>
        public const int Below = 120;

        public static bool IsBag(int place) => place >= 0 && place < AnyInBag;
        public static bool IsBox(int place) => place >= Box && place < Weapon;
        public static bool IsWorn(int place) => place >= Weapon && place < Below;
    }
}

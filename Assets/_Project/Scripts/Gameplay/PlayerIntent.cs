using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// What a player wants to do this tick. It never carries results such as a hit or a position,
    /// so in co-op a client can send it and the host stays the only one that decides outcomes.
    /// </summary>
    public struct PlayerIntent
    {
        /// <summary>World-space direction on the ground.</summary>
        public Vector3 Move { get; set; }

        public Vector3 AimPoint { get; set; }
        public bool Sprint { get; set; }
        public bool Crouch { get; set; }

        /// <summary>Slowly and upright.</summary>
        public bool Walk { get; set; }
        public bool Light { get; set; }

        /// <summary>Holds the gun up for a more exact shot.</summary>
        public bool Aim { get; set; }

        /// <summary>Climbs onto what is ahead, or jumps when there is nothing.</summary>
        public bool Jump { get; set; }
        public bool Fire { get; set; }
        public bool Reload { get; set; }
        public bool Interact { get; set; }

        /// <summary>Inventory slot to use, or null for none.</summary>
        public int? UseSlot { get; set; }

        /// <summary>What to treat with that slot, or null for the worst wound.</summary>
        public BodyPart? TreatPart { get; set; }

        /// <summary>Inventory slot to put into the open storage box, or null.</summary>
        public int? StoreSlot { get; set; }

        /// <summary>Slot of the open storage box to take, or null.</summary>
        public int? TakeSlot { get; set; }
        public bool CloseBox { get; set; }

        /// <summary>As TakeSlot: everything that fits.</summary>
        public const int TakeAll = 100;

        /// <summary>Moves a stack within the bag. Both or none.</summary>
        public int? MoveFrom { get; set; }
        public int? MoveTo { get; set; }

        /// <summary>Inventory slot to throw away, or null for none.</summary>
        public int? DiscardSlot { get; set; }

        /// <summary>Recipe to craft, or null for none.</summary>
        public int? Craft { get; set; }

        /// <summary>Something to build, repair or take down, or null for nothing.</summary>
        public BuildOrder? Build { get; set; }

        /// <summary>Positive for the next weapon, negative for the previous, 0 to keep the current one.</summary>
        public int SwitchWeapon { get; set; }

        /// <summary>UseSlot with this and the number of a weapon slot puts that weapon back into the bag.</summary>
        public const int StowSlot = 110;

        /// <summary>Uses a point on this.</summary>
        public Skill? RaiseSkill { get; set; }
    }
}

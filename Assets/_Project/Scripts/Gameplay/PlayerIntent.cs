using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// What a player wants to do this tick. It never carries results such as a hit or a position,
    /// so in co-op a client can send it and the host stays the only one that decides outcomes.
    /// </summary>
    public readonly struct PlayerIntent
    {
        public PlayerIntent(Vector3 move, Vector3 aimPoint, bool fire, bool reload)
        {
            Move = move;
            AimPoint = aimPoint;
            Fire = fire;
            Reload = reload;
        }

        /// <summary>World-space direction on the ground.</summary>
        public Vector3 Move { get; }

        public Vector3 AimPoint { get; }
        public bool Fire { get; }
        public bool Reload { get; }
    }
}

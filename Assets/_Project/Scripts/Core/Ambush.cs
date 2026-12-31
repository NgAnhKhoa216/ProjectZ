namespace ProjectZ.Core
{
    /// <summary>
    /// Whether a zombie that creeps up from behind stands still, because somebody looks at it. It gives up
    /// hiding when it is looked at for too long or from too near, and attacks like any other.
    /// </summary>
    public sealed class Ambush
    {
        public const float Patience = 2.5f, NearMetres = 6f;
        private float watched;

        /// <summary>Whether it hides no longer.</summary>
        public bool IsOver { get; private set; }

        /// <summary>Returns whether it stands still now.</summary>
        /// <param name="deltaTime">Seconds since the last call.</param>
        /// <param name="isWatched">Whether its target looks at it.</param>
        /// <param name="metres">To the target.</param>
        public bool Tick(float deltaTime, bool isWatched, float metres)
        {
            if (IsOver || !isWatched) return false;
            watched += deltaTime;
            IsOver = watched >= Patience || metres <= NearMetres;
            return !IsOver;
        }

        /// <summary>Somebody hurt it.</summary>
        public void Stop() => IsOver = true;

        /// <summary>It lost its target, and can surprise the next one.</summary>
        public void Reset()
        {
            IsOver = false;
            watched = 0f;
        }
    }
}

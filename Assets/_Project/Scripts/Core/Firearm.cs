using System;

namespace ProjectZ.Core
{
    /// <summary>Magazine, fire rate and reload timing of one gun.</summary>
    public sealed class Firearm
    {
        private readonly float secondsBetweenShots;
        private readonly float reloadSeconds;
        private float cooldown;
        private float reloadLeft;

        public Firearm(int magazineSize, float secondsBetweenShots, float reloadSeconds)
        {
            if (magazineSize < 1) throw new ArgumentOutOfRangeException(nameof(magazineSize));
            if (!(secondsBetweenShots >= 0f)) throw new ArgumentOutOfRangeException(nameof(secondsBetweenShots));
            if (!(reloadSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(reloadSeconds));

            MagazineSize = magazineSize;
            Rounds = magazineSize;
            this.secondsBetweenShots = secondsBetweenShots;
            this.reloadSeconds = reloadSeconds;
        }

        public int MagazineSize { get; }
        public int Rounds { get; private set; }
        public int MissingRounds => MagazineSize - Rounds;
        public bool IsReloading => reloadLeft > 0f;

        /// <summary>Returns true on the one tick where a reload ends. The owner then calls Load.</summary>
        public bool Tick(float deltaTime)
        {
            cooldown = Math.Max(0f, cooldown - deltaTime);
            if (!IsReloading) return false;

            reloadLeft -= deltaTime;
            return reloadLeft <= 0f;
        }

        /// <summary>Uses one round. Returns false while cooling down, reloading or empty.</summary>
        public bool TryFire()
        {
            if (cooldown > 0f || IsReloading || Rounds == 0) return false;

            Rounds--;
            cooldown = secondsBetweenShots;
            return true;
        }

        /// <summary>Starts a reload. Returns false when already reloading, full, or out of spare rounds.</summary>
        public bool TryReload(int spareRounds)
        {
            if (IsReloading || MissingRounds == 0 || spareRounds < 1) return false;

            reloadLeft = reloadSeconds;
            return true;
        }

        /// <summary>Drops a reload in progress, for example when switching weapons.</summary>
        public void CancelReload() => reloadLeft = 0f;

        /// <summary>Copies the host's values. A mirrored gun is only shown, never ticked.</summary>
        public void Mirror(int rounds, bool isReloading)
        {
            Rounds = rounds;
            reloadLeft = isReloading ? reloadSeconds : 0f;
        }

        /// <summary>Puts rounds in the magazine.</summary>
        public void Load(int rounds)
        {
            if (rounds < 0 || rounds > MissingRounds) throw new ArgumentOutOfRangeException(nameof(rounds));
            Rounds += rounds;
        }
    }
}

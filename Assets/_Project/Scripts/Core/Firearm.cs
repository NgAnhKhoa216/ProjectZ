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
        public bool IsReloading => reloadLeft > 0f;

        public void Tick(float deltaTime)
        {
            cooldown = Math.Max(0f, cooldown - deltaTime);
            if (!IsReloading) return;

            reloadLeft -= deltaTime;
            if (reloadLeft <= 0f) Rounds = MagazineSize;
        }

        /// <summary>Uses one round. Returns false while cooling down, reloading or empty.</summary>
        public bool TryFire()
        {
            if (cooldown > 0f || IsReloading || Rounds == 0) return false;

            Rounds--;
            cooldown = secondsBetweenShots;
            return true;
        }

        /// <summary>Starts a reload. Returns false when already reloading or full.</summary>
        public bool TryReload()
        {
            if (IsReloading || Rounds == MagazineSize) return false;

            reloadLeft = reloadSeconds;
            return true;
        }
    }
}

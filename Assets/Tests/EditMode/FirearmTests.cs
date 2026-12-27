using System;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class FirearmTests
    {
        private const int MagazineSize = 2;
        private const float ShotInterval = 0.5f;
        private const float ReloadTime = 1f;

        private static Firearm Create() => new Firearm(MagazineSize, ShotInterval, ReloadTime);

        private static Firearm CreateEmpty()
        {
            Firearm gun = Create();
            for (int i = 0; i < MagazineSize; i++)
            {
                gun.TryFire();
                gun.Tick(ShotInterval);
            }

            return gun;
        }

        [Test]
        public void TryFire_DuringCooldown_IsRejectedWithoutUsingARound()
        {
            Firearm gun = Create();

            Assert.That(gun.TryFire(), Is.True);
            Assert.That(gun.TryFire(), Is.False);
            Assert.That(gun.Rounds, Is.EqualTo(MagazineSize - 1));

            gun.Tick(ShotInterval);
            Assert.That(gun.TryFire(), Is.True);
        }

        [Test]
        public void TryFire_Empty_IsRejected()
        {
            Firearm gun = CreateEmpty();

            Assert.That(gun.TryFire(), Is.False);
            Assert.That(gun.Rounds, Is.Zero);
        }

        [Test]
        public void TryReload_Empty_BlocksFireUntilLoaded()
        {
            Firearm gun = CreateEmpty();

            Assert.That(gun.TryReload(MagazineSize), Is.True);
            Assert.That(gun.Tick(ReloadTime * 0.5f), Is.False);
            Assert.That(gun.IsReloading, Is.True);
            Assert.That(gun.TryFire(), Is.False);

            Assert.That(gun.Tick(ReloadTime * 0.5f), Is.True);
            Assert.That(gun.Tick(ReloadTime), Is.False);
            Assert.That(gun.IsReloading, Is.False);

            gun.Load(1);
            Assert.That(gun.Rounds, Is.EqualTo(1));
            Assert.That(gun.TryFire(), Is.True);
        }

        [Test]
        public void TryReload_FullMagazine_IsRejected()
        {
            Assert.That(Create().TryReload(MagazineSize), Is.False);
        }

        [Test]
        public void TryReload_NoSpareRounds_IsRejected()
        {
            Assert.That(CreateEmpty().TryReload(0), Is.False);
        }

        [Test]
        public void CancelReload_NeverCompletes()
        {
            Firearm gun = CreateEmpty();
            gun.TryReload(MagazineSize);

            gun.CancelReload();

            Assert.That(gun.IsReloading, Is.False);
            Assert.That(gun.Tick(ReloadTime), Is.False);
        }

        [Test]
        public void Load_MoreThanFits_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create().Load(1));
        }
    }
}

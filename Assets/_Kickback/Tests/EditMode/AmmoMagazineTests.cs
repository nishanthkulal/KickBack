using Kickback.Player;
using NUnit.Framework;

namespace Kickback.Tests.EditMode
{
    public class AmmoMagazineTests
    {
        [Test]
        public void FireUsesShell_AndBlocksAtZero()
        {
            var mag = new AmmoMagazine(baseCapacity: 2, assistCapacity: 3, fireCooldown: 0.15f, fireBufferDuration: 0.10f, reloadDelay: 0.05f);
            Assert.AreEqual(2, mag.CurrentShells);

            Assert.IsTrue(mag.TryFireImmediate());
            Assert.AreEqual(1, mag.CurrentShells);

            mag.Tick(0.20f, false);
            Assert.IsTrue(mag.TryFireImmediate());
            Assert.AreEqual(0, mag.CurrentShells);

            mag.Tick(0.20f, false);
            Assert.IsFalse(mag.TryFireImmediate());
            Assert.AreEqual(0, mag.CurrentShells);
        }

        [Test]
        public void CooldownBlocksDoubleFire()
        {
            var mag = new AmmoMagazine(2, 3, 0.15f, 0.10f, 0.05f);
            Assert.IsTrue(mag.TryFireImmediate());
            Assert.IsFalse(mag.TryFireImmediate());
            mag.Tick(0.10f, false);
            Assert.IsFalse(mag.TryFireImmediate());
            mag.Tick(0.06f, false);
            Assert.IsTrue(mag.TryFireImmediate());
        }

        [Test]
        public void RefillOnLand_AndFireBufferFiresOnLanding()
        {
            var mag = new AmmoMagazine(2, 3, 0.15f, 0.10f, 0.05f);
            mag.TryFireImmediate();
            mag.Tick(0.20f, false);
            mag.TryFireImmediate();
            Assert.AreEqual(0, mag.CurrentShells);

            // Wait out cooldown in air, buffer fire just before landing
            mag.Tick(0.20f, false);
            mag.RequestFire();
            Assert.IsFalse(mag.TryConsumeBufferedFire());

            // Land for 0.06s -> refills to 2, then buffered fire immediately consumes 1 -> leaves 1
            mag.Tick(0.06f, true);
            Assert.AreEqual(2, mag.CurrentShells);
            Assert.IsTrue(mag.TryConsumeBufferedFire());
            Assert.AreEqual(1, mag.CurrentShells);
        }

        [Test]
        public void AssistGivesThreeShells()
        {
            var mag = new AmmoMagazine(2, 3, 0.15f, 0.10f, 0.05f, assistExtraShell: false);
            Assert.AreEqual(2, mag.MaxShells);
            mag.SetAssistExtraShell(true);
            mag.RefillAll();
            Assert.AreEqual(3, mag.MaxShells);
            Assert.AreEqual(3, mag.CurrentShells);
        }
    }
}

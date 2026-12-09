using System.Collections;
using Kickback.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kickback.Tests.PlayMode
{
    public class LandingReloadPlayTests
    {
        [UnityTest]
        public IEnumerator LandingOnGroundRefills_LandingOnOilDoesNot()
        {
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            LayerMask mask = 1 << groundLayer;

            // Normal Ground
            var ground = new GameObject("Ground");
            ground.layer = groundLayer;
            ground.transform.position = new Vector3(0f, -1f, 0f);
            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(10f, 1f);

            // Oil Surface (tagged NoReload)
            var oil = new GameObject("Oil");
            oil.layer = groundLayer;
            oil.tag = "NoReload";
            oil.transform.position = new Vector3(20f, -1f, 0f);
            var ocol = oil.AddComponent<BoxCollider2D>();
            ocol.size = new Vector2(10f, 1f);

            var player = new GameObject("TestPlayer");
            player.transform.position = new Vector3(0f, 0.2f, 0f);
            var rb = player.AddComponent<Rigidbody2D>();
            var pcol = player.AddComponent<CapsuleCollider2D>();
            pcol.size = tuning.colliderSize;

            var sensor = player.AddComponent<GroundSensor>();
            sensor.Configure(tuning, mask);
            var ammo = player.AddComponent<PlayerAmmo>();
            ammo.Configure(tuning, null, null);
            var motor = player.AddComponent<RecoilMotor>();
            motor.Configure(tuning, null, null, sensor, ammo, null, mask);

            // Spend both shells
            ammo.RequestFireBuffer();
            ammo.TryConsumeBufferedFire();
            for (int i = 0; i < 12; i++) { ammo.Tick(Time.fixedDeltaTime, false); yield return new WaitForFixedUpdate(); }
            ammo.RequestFireBuffer();
            ammo.TryConsumeBufferedFire();
            Assert.AreEqual(0, ammo.CurrentShells);

            // Wait to settle on normal ground -> should refill to 2
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(2, ammo.CurrentShells, "Landing on normal ground must refill shells.");

            // Move above oil slick, spend 2 shells, land on oil -> must remain 0
            player.transform.position = new Vector3(20f, 0.4f, 0f);
            rb.linearVelocity = Vector2.zero;
            ammo.RequestFireBuffer();
            ammo.TryConsumeBufferedFire();
            for (int i = 0; i < 12; i++) { ammo.Tick(Time.fixedDeltaTime, false); yield return new WaitForFixedUpdate(); }
            ammo.RequestFireBuffer();
            ammo.TryConsumeBufferedFire();
            Assert.AreEqual(0, ammo.CurrentShells);

            for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, ammo.CurrentShells, "Landing on NoReload oil slick must NOT refill shells.");

            Object.Destroy(player);
            Object.Destroy(ground);
            Object.Destroy(oil);
            Object.Destroy(tuning);
        }
    }
}

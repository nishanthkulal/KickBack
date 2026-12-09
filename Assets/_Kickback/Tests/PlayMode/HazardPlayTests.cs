using System.Collections;
using Kickback.Hazards;
using Kickback.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kickback.Tests.PlayMode
{
    public class HazardPlayTests
    {
        [UnityTest]
        public IEnumerator SpikesAndKillLine_RaisePlayerDied_AndRespawnWithinPointSixSeconds()
        {
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            var player = new GameObject("TestPlayer");
            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            var col = player.AddComponent<CapsuleCollider2D>();
            col.size = tuning.colliderSize;

            var motor = player.AddComponent<RecoilMotor>();
            motor.Configure(tuning, null, null, null, null, null, 0);
            var health = player.AddComponent<PlayerHealth>();
            health.Configure(tuning, motor, null, null);
            health.SetSpawnContext(new Vector2(0f, 2f), -10f);

            int deaths = 0;
            int respawns = 0;
            health.PlayerDied += () => deaths++;
            health.PlayerRespawned += () => respawns++;

            var spike = new GameObject("Spike");
            spike.transform.position = new Vector3(0f, 0f, 0f);
            var scol = spike.AddComponent<BoxCollider2D>();
            scol.isTrigger = true;
            scol.size = new Vector2(0.8f, 0.8f);
            spike.AddComponent<KillZone>();

            player.transform.position = Vector3.zero;
            float start = Time.realtimeSinceStartup;
            while (respawns == 0 && Time.realtimeSinceStartup - start < 1.0f)
            {
                yield return null;
            }
            float elapsed = Time.realtimeSinceStartup - start;

            Assert.AreEqual(1, deaths);
            Assert.AreEqual(1, respawns);
            Assert.LessOrEqual(elapsed, 0.65f, $"Respawn took {elapsed:F2}s");

            // Test kill line
            player.transform.position = new Vector3(0f, -15f, 0f);
            yield return null;
            Assert.AreEqual(2, deaths);

            Object.Destroy(player);
            Object.Destroy(spike);
            Object.Destroy(tuning);
        }
    }
}

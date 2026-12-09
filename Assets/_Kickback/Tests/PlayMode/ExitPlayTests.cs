using System.Collections;
using Kickback.Hazards;
using Kickback.Level;
using Kickback.Player;
using NUnit.Framework;
using Portfolio.Core.Events;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kickback.Tests.PlayMode
{
    public class ExitPlayTests
    {
        [UnityTest]
        public IEnumerator TouchingHatch_RaisesLevelCompletedOnce()
        {
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            var def = ScriptableObject.CreateInstance<LevelDefinition>();
            def.id = "L01";
            def.levelNumber = 1;
            def.goldTime = 10f;
            def.silverTime = 16f;

            var ev = ScriptableObject.CreateInstance<LevelResultEventChannel>();
            int count = 0;
            LevelCompletionResult captured = default;
            ev.Raised += r => { count++; captured = r; };

            var rootGo = new GameObject("LevelRoot");
            var root = rootGo.AddComponent<LevelRoot>();
            var spawn = new GameObject("Spawn").transform;
            spawn.position = Vector3.zero;

            var hatchGo = new GameObject("ExitHatch");
            hatchGo.transform.position = new Vector3(0f, 0f, 0f);
            var hcol = hatchGo.AddComponent<CircleCollider2D>();
            hcol.isTrigger = true;
            hcol.radius = 0.8f;
            hatchGo.AddComponent<SpriteRenderer>();
            var hatch = hatchGo.AddComponent<ExitHatch>();
            root.Configure(def, spawn, -20f, hatch);

            var player = new GameObject("TestPlayer");
            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            var pcol = player.AddComponent<CapsuleCollider2D>();
            pcol.size = tuning.colliderSize;
            var motor = player.AddComponent<RecoilMotor>();
            motor.Configure(tuning, null, null, null, null, null, 0);
            var health = player.AddComponent<PlayerHealth>();
            health.Configure(tuning, motor, null, null);

            var sessionGo = new GameObject("LevelSession");
            var session = sessionGo.AddComponent<LevelSession>();
            session.Configure(root, health, motor, null, ev);

            yield return new WaitForSeconds(0.15f);
            player.transform.position = hatchGo.transform.position;
            yield return new WaitForSecondsRealtime(0.6f);

            Assert.AreEqual(1, count);
            Assert.AreEqual("L01", captured.LevelId);
            Assert.Greater(captured.ClearTime, 0f);
            Assert.Less(captured.ClearTime, 0.5f);

            Object.Destroy(player);
            Object.Destroy(hatchGo);
            Object.Destroy(rootGo);
            Object.Destroy(sessionGo);
            Object.Destroy(spawn.gameObject);
            Object.Destroy(tuning);
            Object.Destroy(def);
            Object.Destroy(ev);
        }
    }
}

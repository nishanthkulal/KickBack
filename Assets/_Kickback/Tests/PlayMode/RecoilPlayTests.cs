using System.Collections;
using Kickback.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kickback.Tests.PlayMode
{
    public class RecoilPlayTests
    {
        [UnityTest]
        public IEnumerator DownwardShot_RaisesPlayerThreeToThreePointSixTiles()
        {
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            var player = new GameObject("TestPlayer");
            var rb = player.AddComponent<Rigidbody2D>();
            var col = player.AddComponent<CapsuleCollider2D>();
            col.size = tuning.colliderSize;

            rb.gravityScale = tuning.playerGravityScale;
            rb.linearVelocity = RecoilMath.ComputeRecoilVelocity(Vector2.zero, Vector2.down, tuning.velocityCarryOver, tuning.recoilSpeed, tuning.maxSpeed);

            float startY = player.transform.position.y;
            float maxY = startY;

            float elapsed = 0f;
            while (elapsed < 0.8f)
            {
                elapsed += Time.fixedDeltaTime;
                if (player.transform.position.y > maxY) maxY = player.transform.position.y;
                yield return new WaitForFixedUpdate();
            }

            float rise = maxY - startY;
            Assert.GreaterOrEqual(rise, 3.0f, $"Expected >= 3.0 tiles rise, got {rise:F2}");
            Assert.LessOrEqual(rise, 3.6f, $"Expected <= 3.6 tiles rise, got {rise:F2}");

            Object.Destroy(player);
            Object.Destroy(tuning);
        }
    }
}

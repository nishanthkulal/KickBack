using Kickback.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kickback.Tests.EditMode
{
    public class RecoilMathTests
    {
        [Test]
        public void FormulaOutput_ForEightAimDirections()
        {
            Vector2[] dirs =
            {
                Vector2.right,
                new Vector2(1f, 1f).normalized,
                Vector2.up,
                new Vector2(-1f, 1f).normalized,
                Vector2.left,
                new Vector2(-1f, -1f).normalized,
                Vector2.down,
                new Vector2(1f, -1f).normalized
            };

            Vector2 current = new Vector2(2f, -4f);
            foreach (var dir in dirs)
            {
                Vector2 expected = 0.3f * current + 14f * (-dir);
                Vector2 actual = RecoilMath.ComputeRecoilVelocity(current, dir, 0.3f, 14f, 22f);
                Assert.AreEqual(expected.x, actual.x, 0.001f);
                Assert.AreEqual(expected.y, actual.y, 0.001f);
            }
        }

        [Test]
        public void SpeedClamp_CapsAtMaxSpeed()
        {
            Vector2 current = new Vector2(0f, 40f);
            Vector2 actual = RecoilMath.ComputeRecoilVelocity(current, Vector2.down, 0.3f, 14f, 22f);
            Assert.AreEqual(22f, actual.magnitude, 0.001f);
        }
    }
}

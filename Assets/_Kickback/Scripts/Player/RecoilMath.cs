using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Pure C# recoil vector formula and speed clamp for deterministic EditMode testing.</summary>
    public static class RecoilMath
    {
        /// <summary>
        /// Computes v_new = c * v_current + s * (-aimUnit), clamped to maxSpeed.
        /// </summary>
        public static Vector2 ComputeRecoilVelocity(
            Vector2 currentVelocity,
            Vector2 aimDirection,
            float carryOver,
            float recoilSpeed,
            float maxSpeed)
        {
            Vector2 aimUnit = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : Vector2.right;
            Vector2 result = carryOver * currentVelocity + recoilSpeed * (-aimUnit);
            if (maxSpeed > 0f && result.sqrMagnitude > maxSpeed * maxSpeed)
            {
                result = result.normalized * maxSpeed;
            }
            return result;
        }
    }
}

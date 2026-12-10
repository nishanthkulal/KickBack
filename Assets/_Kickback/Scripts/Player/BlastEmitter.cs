using System;
using Kickback.Hazards;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Emits a 55-degree, 2.5-unit blast cone from the cannon muzzle to push crates, break glass, and reflect bolts.</summary>
    public class BlastEmitter : MonoBehaviour
    {
        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private LayerMask blastableMask;

        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];

        public event Action<IBlastable> BlastableHit;

        public void Configure(PlayerTuning playerTuning, LayerMask mask)
        {
            tuning = playerTuning;
            blastableMask = mask;
        }

        public void Emit(Vector2 origin, Vector2 aimDirection)
        {
            float range = tuning != null ? tuning.blastConeRange : 2.5f;
            float halfAngle = (tuning != null ? tuning.blastConeAngle : 55f) * 0.5f;
            float force = tuning != null ? tuning.crateImpulse : 12f;
            Vector2 dir = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : Vector2.right;

            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = blastableMask,
                useTriggers = true
            };
            // The cone is measured from the cannon pivot (Pip's centre) and reaches `range` beyond the muzzle.
            // Measuring from the muzzle missed point-blank targets: pressed against a thin glass pane, the barrel
            // pokes into or through it, so the pane ended up "behind" the muzzle and outside the cone.
            Vector2 apex = transform.position;
            float reach = Vector2.Distance(apex, origin) + range;
            int count = Physics2D.OverlapCircle(apex, reach, filter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;
                Vector2 closest = col.ClosestPoint(apex);
                Vector2 toTarget = closest - apex;
                // Overlapping the pivot itself is always a hit. Otherwise the object is hit if its nearest point is
                // inside the cone, or if any ray of a fan across the cone touches it (a tall pane can cross the cone
                // even when its nearest point lies just outside the cone's edge).
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    float angle = Vector2.Angle(dir, toTarget.normalized);
                    if (angle > halfAngle && !ConeRaysTouch(col, apex, dir, halfAngle, reach, filter)) continue;
                }

                if (col.TryGetComponent<IBlastable>(out var blastable) ||
                    (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out blastable)))
                {
                    blastable.OnBlast(dir, force);
                    BlastableHit?.Invoke(blastable);
                }
            }
        }

        private const int ConeRayCount = 9;
        private readonly RaycastHit2D[] _rayHits = new RaycastHit2D[8];

        private bool ConeRaysTouch(Collider2D target, Vector2 apex, Vector2 dir, float halfAngle, float reach, ContactFilter2D filter)
        {
            for (int k = 0; k < ConeRayCount; k++)
            {
                float a = Mathf.Lerp(-halfAngle, halfAngle, k / (float)(ConeRayCount - 1));
                Vector2 rayDir = Quaternion.Euler(0f, 0f, a) * dir;
                int n = Physics2D.Raycast(apex, rayDir, filter, _rayHits, reach);
                for (int j = 0; j < n; j++)
                {
                    if (_rayHits[j].collider == target) return true;
                }
            }
            return false;
        }
    }
}

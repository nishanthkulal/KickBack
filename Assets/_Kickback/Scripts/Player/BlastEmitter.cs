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
            int count = Physics2D.OverlapCircle(origin, range, filter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;
                Vector2 closest = col.ClosestPoint(origin);
                Vector2 toTarget = closest - origin;
                if (toTarget.sqrMagnitude < 0.0001f)
                {
                    toTarget = (Vector2)col.transform.position - origin;
                }
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    float angle = Vector2.Angle(dir, toTarget.normalized);
                    if (angle > halfAngle) continue;
                }

                if (col.TryGetComponent<IBlastable>(out var blastable) ||
                    (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out blastable)))
                {
                    blastable.OnBlast(dir, force);
                    BlastableHit?.Invoke(blastable);
                }
            }
        }
    }
}

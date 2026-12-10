using System;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Checks groundedness via 0.55x0.05 box cast, handles coyote reload and NoReload (oil) tag.</summary>
    public class GroundSensor : MonoBehaviour
    {
        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Vector2 footOffset = new Vector2(0f, -0.39f);

        private float _coyoteTimer;
        private bool _wasGrounded;
        private Collider2D _lastSurface;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[4];

        public bool IsGrounded { get; private set; }
        public bool IsReloadEligibleSurface { get; private set; }
        public bool IsWithinCoyoteReload => _coyoteTimer > 0f && IsReloadEligibleSurface;
        public Collider2D CurrentSurface => _lastSurface;

        public event Action<float> Landed;
        public event Action LeftGround;

        public void Configure(PlayerTuning playerTuning, LayerMask mask)
        {
            tuning = playerTuning;
            groundMask = mask;
        }

        public void UpdateGroundState(float deltaTime, Vector2 velocity)
        {
            Vector2 boxSize = tuning != null ? tuning.groundCheckSize : new Vector2(0.55f, 0.05f);
            float dist = tuning != null ? tuning.groundCheckDistance : 0.06f;
            float coyote = tuning != null ? tuning.coyoteReload : 0.06f;

            Vector2 origin = (Vector2)transform.position + footOffset;
            int count = Physics2D.BoxCastNonAlloc(origin, boxSize, 0f, Vector2.down, _hits, dist, groundMask);

            bool foundGround = false;
            bool allowReload = false;
            Collider2D surface = null;

            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.gameObject == gameObject) continue;

                // Ignore one-way platforms while moving upward through them
                if (hit.collider.usedByEffector && velocity.y > 0.25f) continue;

                foundGround = true;
                surface = hit.collider;
                bool isNoReload = hit.collider.CompareTag("NoReload");
                if (!isNoReload)
                {
                    allowReload = true;
                    break;
                }
            }

            IsGrounded = foundGround;
            _lastSurface = surface;

            if (foundGround)
            {
                IsReloadEligibleSurface = allowReload;
                if (allowReload)
                {
                    _coyoteTimer = coyote;
                }
                else
                {
                    _coyoteTimer = 0f;
                }
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - deltaTime);
            }

            if (foundGround && !_wasGrounded && velocity.y <= 0.5f)
            {
                Landed?.Invoke(Mathf.Abs(velocity.y));
            }
            else if (!foundGround && _wasGrounded)
            {
                LeftGround?.Invoke();
            }

            _wasGrounded = foundGround;
        }

        /// <summary>Closes the coyote-reload window, e.g. when a shot launches Pip off the ground.</summary>
        public void CancelCoyote()
        {
            _coyoteTimer = 0f;
        }

        public void ResetSensor()
        {
            IsGrounded = false;
            IsReloadEligibleSurface = false;
            _coyoteTimer = 0f;
            _wasGrounded = false;
            _lastSurface = null;
        }
    }
}

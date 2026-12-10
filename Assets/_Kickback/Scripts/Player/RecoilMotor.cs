using System;
using Kickback.Hazards;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Handles recoil impulse, walking, friction, speed clamping, and corner nudge in FixedUpdate.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RecoilMotor : MonoBehaviour
    {
        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private AimController aimController;
        [SerializeField] private GroundSensor groundSensor;
        [SerializeField] private PlayerAmmo playerAmmo;
        [SerializeField] private BlastEmitter blastEmitter;
        [SerializeField] private LayerMask solidMask;

        private Rigidbody2D _rb;
        private bool _controlsLocked;
        private Vector2 _externalSurfaceVelocity;
        private readonly RaycastHit2D[] _cornerHits = new RaycastHit2D[2];

        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        public bool IsFrozen { get; private set; }

        public event Action<Vector2> Fired;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (aimController == null) aimController = GetComponent<AimController>();
            if (groundSensor == null) groundSensor = GetComponent<GroundSensor>();
            if (playerAmmo == null) playerAmmo = GetComponent<PlayerAmmo>();
            if (blastEmitter == null) blastEmitter = GetComponent<BlastEmitter>();
        }

        public void Configure(
            PlayerTuning playerTuning,
            PlayerInputReader reader,
            AimController aim,
            GroundSensor ground,
            PlayerAmmo ammo,
            BlastEmitter blast,
            LayerMask mask)
        {
            tuning = playerTuning;
            inputReader = reader;
            aimController = aim;
            groundSensor = ground;
            playerAmmo = ammo;
            blastEmitter = blast;
            solidMask = mask;
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = tuning != null ? tuning.playerGravityScale : 3.0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.freezeRotation = true;
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.FirePressed += OnFirePressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.FirePressed -= OnFirePressed;
            }
        }

        private void OnFirePressed()
        {
            if (_controlsLocked || IsFrozen) return;
            playerAmmo?.RequestFireBuffer();
        }

        private void FixedUpdate()
        {
            if (_rb == null || IsFrozen) return;

            float dt = Time.fixedDeltaTime;
            if (groundSensor != null)
            {
                groundSensor.UpdateGroundState(dt, _rb.linearVelocity);
            }

            bool reloadEligible = groundSensor != null && (groundSensor.IsReloadEligibleSurface && (groundSensor.IsGrounded || groundSensor.IsWithinCoyoteReload));
            if (playerAmmo != null)
            {
                playerAmmo.Tick(dt, reloadEligible);
                if (!_controlsLocked && playerAmmo.TryConsumeBufferedFire())
                {
                    ExecuteFire();
                }
            }

            if (groundSensor != null && groundSensor.IsGrounded && !_controlsLocked)
            {
                ApplyGroundWalk(dt);
            }

            ApplyCornerNudge();
            ClampFallSpeed();
            _externalSurfaceVelocity = Vector2.zero;
        }

        private void ExecuteFire()
        {
            Vector2 aimDir = aimController != null ? aimController.AimDirection : Vector2.right;
            float carry = tuning != null ? tuning.velocityCarryOver : 0.3f;
            float recoil = tuning != null ? tuning.recoilSpeed : 14f;
            float maxSpd = tuning != null ? tuning.maxSpeed : 22f;

            _rb.linearVelocity = RecoilMath.ComputeRecoilVelocity(_rb.linearVelocity, aimDir, carry, recoil, maxSpd);
            // A shot that lifts Pip off the ground must not be refilled by the coyote-reload window.
            groundSensor?.CancelCoyote();
            playerAmmo?.ResetGroundedTimer();
            aimController?.TriggerKickback();
            if (blastEmitter != null && aimController != null)
            {
                blastEmitter.Emit(aimController.MuzzleWorldPosition, aimDir);
            }
            Fired?.Invoke(aimDir);
        }

        private void ApplyGroundWalk(float dt)
        {
            float walkInput = inputReader != null ? inputReader.WalkAxis : 0f;
            float walkSpeed = tuning != null ? tuning.groundWalkSpeed : 3.5f;
            float accel = tuning != null ? tuning.groundAcceleration : 40f;
            float stopTime = tuning != null ? tuning.groundStopTime : 0.08f;

            // Respect conveyor belt SurfaceEffector2D if standing on one
            float surfaceX = 0f;
            if (groundSensor.CurrentSurface != null)
            {
                var eff = groundSensor.CurrentSurface.GetComponent<SurfaceEffector2D>();
                if (eff != null && eff.enabled)
                {
                    surfaceX = eff.speed;
                }

                // Ride moving platforms: match the platform's horizontal speed instead of braking to world zero.
                var mover = groundSensor.CurrentSurface.GetComponentInParent<Kickback.Hazards.WaypointMover>();
                if (mover != null)
                {
                    surfaceX += mover.CurrentVelocity.x;
                }
            }

            Vector2 vel = _rb.linearVelocity;
            if (Mathf.Abs(walkInput) > 0.05f)
            {
                float targetX = surfaceX + walkInput * walkSpeed;
                vel.x = Mathf.MoveTowards(vel.x, targetX, accel * dt);
            }
            else
            {
                float decel = walkSpeed / Mathf.Max(0.01f, stopTime);
                vel.x = Mathf.MoveTowards(vel.x, surfaceX, decel * dt);
            }
            _rb.linearVelocity = vel;
        }

        private void ApplyCornerNudge()
        {
            if (tuning == null || tuning.cornerNudge <= 0f) return;
            Vector2 vel = _rb.linearVelocity;
            if (vel.y <= 1.0f) return;

            float halfW = tuning.colliderSize.x * 0.5f;
            float halfH = tuning.colliderSize.y * 0.5f;
            Vector2 pos = _rb.position;
            float nudge = tuning.cornerNudge;

            // Check top-left and top-right corners; if one clips ceiling while center is clear, nudge sideways
            Vector2 up = Vector2.up;
            bool hitLeft = Physics2D.RaycastNonAlloc(pos + new Vector2(-halfW + 0.02f, halfH), up, _cornerHits, 0.12f, solidMask) > 0;
            bool hitCenter = Physics2D.RaycastNonAlloc(pos + new Vector2(0f, halfH), up, _cornerHits, 0.12f, solidMask) > 0;
            bool hitRight = Physics2D.RaycastNonAlloc(pos + new Vector2(halfW - 0.02f, halfH), up, _cornerHits, 0.12f, solidMask) > 0;

            if (!hitCenter)
            {
                if (hitLeft && !hitRight) _rb.position += new Vector2(nudge, 0f);
                else if (hitRight && !hitLeft) _rb.position += new Vector2(-nudge, 0f);
            }
        }

        private void ClampFallSpeed()
        {
            float maxFall = tuning != null ? tuning.maxFallSpeed : 20f;
            Vector2 vel = _rb.linearVelocity;
            if (vel.y < -maxFall)
            {
                vel.y = -maxFall;
                _rb.linearVelocity = vel;
            }
        }

        public void SetVelocity(Vector2 velocity)
        {
            if (_rb != null) _rb.linearVelocity = velocity;
        }

        public void SetFrozen(bool frozen)
        {
            IsFrozen = frozen;
            if (_rb != null)
            {
                _rb.simulated = !frozen;
                if (frozen) _rb.linearVelocity = Vector2.zero;
            }
        }

        public void SetControlsLocked(bool locked)
        {
            _controlsLocked = locked;
        }

        public void TeleportTo(Vector2 worldPos)
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.position = worldPos;
            }
            transform.position = worldPos;
            groundSensor?.ResetSensor();
            playerAmmo?.RefillFull();
        }
    }
}

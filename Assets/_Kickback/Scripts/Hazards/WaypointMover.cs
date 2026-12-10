using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Moves a Kinematic Rigidbody2D smoothly along local/world waypoints.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class WaypointMover : MonoBehaviour
    {
        [SerializeField] private Vector3[] localOffsets = { Vector3.zero, new Vector3(4f, 0f, 0f) };
        [SerializeField] private float speed = 3f;
        [SerializeField] private float pauseAtEnds = 0.25f;

        private Rigidbody2D _rb;
        private Vector3 _origin;
        private int _index;
        private int _dir = 1;
        private float _pauseTimer;

        /// <summary>World velocity this platform moved at during its last physics step (used to carry riders).</summary>
        public Vector2 CurrentVelocity { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _origin = transform.position;
        }

        public void Configure(Vector3[] offsets, float moveSpeed, float pause = 0.25f)
        {
            localOffsets = offsets;
            speed = moveSpeed;
            pauseAtEnds = pause;
        }

        private void FixedUpdate()
        {
            if (localOffsets == null || localOffsets.Length < 2) { CurrentVelocity = Vector2.zero; return; }
            if (_pauseTimer > 0f)
            {
                _pauseTimer -= Time.fixedDeltaTime;
                CurrentVelocity = Vector2.zero;
                return;
            }

            Vector3 target = _origin + localOffsets[_index];
            Vector3 next = Vector3.MoveTowards(_rb.position, target, speed * Time.fixedDeltaTime);
            CurrentVelocity = ((Vector2)next - _rb.position) / Time.fixedDeltaTime;
            _rb.MovePosition(next);

            if ((next - target).sqrMagnitude < 0.0004f)
            {
                _pauseTimer = pauseAtEnds;
                _index += _dir;
                if (_index >= localOffsets.Length)
                {
                    _index = localOffsets.Length - 2;
                    _dir = -1;
                }
                else if (_index < 0)
                {
                    _index = 1;
                    _dir = 1;
                }
            }
        }
    }
}

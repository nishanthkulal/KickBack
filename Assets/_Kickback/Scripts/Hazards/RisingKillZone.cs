using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Rising molten lava kill zone that climbs at a set speed and resets on respawn/restart.</summary>
    public class RisingKillZone : MonoBehaviour, IKillsPlayer
    {
        [SerializeField] private float climbSpeed = 1.6f;
        [SerializeField] private float maxHeightOffset = 40f;

        private Vector3 _startPos;
        private bool _active = true;

        private void Awake()
        {
            _startPos = transform.position;
        }

        public void Configure(float speed, float maxOffset = 40f)
        {
            climbSpeed = speed;
            maxHeightOffset = maxOffset;
        }

        private void Update()
        {
            if (!_active) return;
            if (transform.position.y < _startPos.y + maxHeightOffset)
            {
                transform.position += Vector3.up * (climbSpeed * Time.deltaTime);
            }
        }

        public void ResetToStart()
        {
            transform.position = _startPos;
            _active = true;
        }

        public void ResetBelowPoint(float safeY)
        {
            float targetY = Mathf.Min(_startPos.y, safeY - 4f);
            transform.position = new Vector3(_startPos.x, targetY, _startPos.z);
        }

        public void Stop() => _active = false;
    }
}

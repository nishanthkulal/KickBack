using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Moves parallax far/mid layers smoothly relative to the camera (10% far, 30% mid).</summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float parallaxFactor = 0.1f;
        [SerializeField] private float tileWidth = 16f;

        private Transform _cam;
        private Vector3 _lastCamPos;
        private float _accumulatedX;

        private void Start()
        {
            if (Camera.main != null)
            {
                _cam = Camera.main.transform;
                _lastCamPos = _cam.position;
            }
        }

        public void Configure(float factor, float width = 16f)
        {
            parallaxFactor = factor;
            tileWidth = width;
        }

        private void LateUpdate()
        {
            if (_cam == null)
            {
                if (Camera.main == null) return;
                _cam = Camera.main.transform;
                _lastCamPos = _cam.position;
            }

            Vector3 delta = _cam.position - _lastCamPos;
            _lastCamPos = _cam.position;

            transform.position += new Vector3(delta.x * parallaxFactor, delta.y * parallaxFactor * 0.5f, 0f);
            float relX = _cam.position.x - transform.position.x;
            if (Mathf.Abs(relX) >= tileWidth)
            {
                float shift = Mathf.Round(relX / tileWidth) * tileWidth;
                transform.position += new Vector3(shift, 0f, 0f);
            }
        }
    }
}

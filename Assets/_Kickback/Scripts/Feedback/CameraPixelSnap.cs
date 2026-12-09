using UnityEngine;

namespace Kickback.Feedback
{
    /// <summary>Rounds camera position to 1/128 unit (1 pixel at 128 PPU) in LateUpdate to eliminate tile seams.</summary>
    [DefaultExecutionOrder(1000)]
    public class CameraPixelSnap : MonoBehaviour
    {
        private const float PixelsPerUnit = 128f;

        private void LateUpdate()
        {
            Vector3 p = transform.position;
            p.x = Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit;
            p.y = Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit;
            transform.position = p;
        }
    }
}

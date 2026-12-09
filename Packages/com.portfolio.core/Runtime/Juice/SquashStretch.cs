using System.Collections;
using UnityEngine;

namespace Portfolio.Core.Juice
{
    /// <summary>Applies squash-and-stretch impulse to a visual root transform without allocations.</summary>
    public class SquashStretch : MonoBehaviour
    {
        private Vector3 _baseScale = Vector3.one;
        private Coroutine _routine;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void Trigger(Vector2 scaleMultiplier, float duration)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(PulseRoutine(scaleMultiplier, duration));
        }

        public void ResetImmediate()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            transform.localScale = _baseScale;
        }

        private IEnumerator PulseRoutine(Vector2 mul, float duration)
        {
            Vector3 peak = new Vector3(_baseScale.x * mul.x, _baseScale.y * mul.y, _baseScale.z);
            transform.localScale = peak;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Tween.EaseOutCubic(t / Mathf.Max(0.001f, duration));
                transform.localScale = Vector3.LerpUnclamped(peak, _baseScale, u);
                yield return null;
            }
            transform.localScale = _baseScale;
            _routine = null;
        }
    }
}

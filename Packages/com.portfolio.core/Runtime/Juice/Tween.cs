using System;
using System.Collections;
using UnityEngine;

namespace Portfolio.Core.Juice
{
    /// <summary>Lightweight in-house tween helper with zero external package dependencies.</summary>
    public static class Tween
    {
        public static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        public static IEnumerator ScaleTo(Transform target, Vector3 endScale, float duration, bool unscaled = true, Func<float, float> ease = null)
        {
            if (target == null) yield break;
            Vector3 start = target.localScale;
            if (duration <= 0f)
            {
                target.localScale = endScale;
                yield break;
            }
            ease ??= EaseOutCubic;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                target.localScale = Vector3.LerpUnclamped(start, endScale, ease(elapsed / duration));
                yield return null;
            }
            if (target != null) target.localScale = endScale;
        }

        public static IEnumerator LocalMoveTo(Transform target, Vector3 endPos, float duration, bool unscaled = true, Func<float, float> ease = null)
        {
            if (target == null) yield break;
            Vector3 start = target.localPosition;
            if (duration <= 0f)
            {
                target.localPosition = endPos;
                yield break;
            }
            ease ??= EaseOutCubic;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                target.localPosition = Vector3.LerpUnclamped(start, endPos, ease(elapsed / duration));
                yield return null;
            }
            if (target != null) target.localPosition = endPos;
        }

        public static IEnumerator AnchoredMoveTo(RectTransform target, Vector2 endPos, float duration, bool unscaled = true, Func<float, float> ease = null)
        {
            if (target == null) yield break;
            Vector2 start = target.anchoredPosition;
            if (duration <= 0f)
            {
                target.anchoredPosition = endPos;
                yield break;
            }
            ease ??= EaseOutCubic;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                target.anchoredPosition = Vector2.LerpUnclamped(start, endPos, ease(elapsed / duration));
                yield return null;
            }
            if (target != null) target.anchoredPosition = endPos;
        }

        public static IEnumerator FadeCanvas(CanvasGroup group, float targetAlpha, float duration, bool unscaled = true)
        {
            if (group == null) yield break;
            float start = group.alpha;
            if (duration <= 0f)
            {
                group.alpha = targetAlpha;
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (group == null) yield break;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                group.alpha = Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            if (group != null) group.alpha = targetAlpha;
        }
    }
}

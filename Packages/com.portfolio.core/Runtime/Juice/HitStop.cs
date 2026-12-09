using System.Collections;
using Portfolio.Core.Save;
using UnityEngine;

namespace Portfolio.Core.Juice
{
    /// <summary>Freeze-frame utility scaled by screen shake setting (0 removes all freeze frames).</summary>
    public class HitStop : MonoBehaviour
    {
        private Coroutine _active;
        private float _savedTimeScale = 1f;
        private bool _isFrozen;

        public void Trigger(float durationSeconds, ISettingsService settings, float baseGameplayTimeScale = 1f)
        {
            if (durationSeconds <= 0f) return;
            float shakeSetting = settings != null ? settings.Current.screenShake : 1f;
            if (shakeSetting <= 0.001f) return;

            if (_active != null)
            {
                StopCoroutine(_active);
            }
            else
            {
                _savedTimeScale = baseGameplayTimeScale;
            }

            _active = StartCoroutine(FreezeRoutine(durationSeconds));
        }

        public void CancelIfFrozen(float restoreScale = 1f)
        {
            if (_active != null)
            {
                StopCoroutine(_active);
                _active = null;
            }
            if (_isFrozen)
            {
                _isFrozen = false;
                Time.timeScale = restoreScale;
            }
        }

        private IEnumerator FreezeRoutine(float duration)
        {
            _isFrozen = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            _isFrozen = false;
            if (Mathf.Approximately(Time.timeScale, 0f))
            {
                Time.timeScale = _savedTimeScale;
            }
            _active = null;
        }
    }
}

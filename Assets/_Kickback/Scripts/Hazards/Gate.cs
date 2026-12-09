using System.Collections;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Shutter gate opening/closing on a timer or when triggered by a BoltTarget.</summary>
    public class Gate : MonoBehaviour
    {
        [SerializeField] private bool timedMode = false;
        [SerializeField] private float openDuration = 2.0f;
        [SerializeField] private float closedDuration = 2.0f;
        [SerializeField] private float slideHeight = 2.8f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _closedPos;
        private Vector3 _openPos;
        private Collider2D _col;
        private bool _isOpen;
        private Coroutine _moveRoutine;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _closedPos = transform.position;
            _openPos = _closedPos + Vector3.up * slideHeight;
        }

        private void OnEnable()
        {
            if (timedMode)
            {
                StartCoroutine(TimerRoutine());
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
        }

        public void Configure(bool timed, float openTime = 2f, float closedTime = 2f, float height = 2.8f, float offset = 0f)
        {
            timedMode = timed;
            openDuration = openTime;
            closedDuration = closedTime;
            slideHeight = height;
            phaseOffset = offset;
            _closedPos = transform.position;
            _openPos = _closedPos + Vector3.up * slideHeight;
        }

        public void Open()
        {
            if (_isOpen) return;
            _isOpen = true;
            if (_col != null) _col.enabled = false;
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(SlideRoutine(_openPos));
        }

        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            if (_col != null) _col.enabled = true;
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(SlideRoutine(_closedPos));
        }

        public void ResetGate()
        {
            StopAllCoroutines();
            _isOpen = false;
            transform.position = _closedPos;
            if (_col != null) _col.enabled = true;
            if (timedMode && gameObject.activeInHierarchy) StartCoroutine(TimerRoutine());
        }

        private IEnumerator SlideRoutine(Vector3 target)
        {
            while ((transform.position - target).sqrMagnitude > 0.001f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, 10f * Time.deltaTime);
                yield return null;
            }
            transform.position = target;
        }

        private IEnumerator TimerRoutine()
        {
            if (phaseOffset > 0f) yield return new WaitForSeconds(phaseOffset);
            while (true)
            {
                Close();
                yield return new WaitForSeconds(closedDuration);
                Open();
                yield return new WaitForSeconds(openDuration);
            }
        }
    }
}

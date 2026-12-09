using System.Collections;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Slams down on a timer after a 0.5s telegraph shake, with a kill trigger on its face.</summary>
    public class Crusher : MonoBehaviour, IKillsPlayer
    {
        [SerializeField] private float dropDistance = 3.5f;
        [SerializeField] private float idleTime = 1.6f;
        [SerializeField] private float telegraphTime = 0.5f;
        [SerializeField] private float slamSpeed = 18f;
        [SerializeField] private float returnSpeed = 4f;
        [SerializeField] private float holdBottomTime = 0.6f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _topPos;
        private Vector3 _bottomPos;
        private Coroutine _cycle;

        private void Awake()
        {
            _topPos = transform.position;
            _bottomPos = _topPos + Vector3.down * dropDistance;
        }

        private void OnEnable()
        {
            _cycle = StartCoroutine(CycleRoutine());
        }

        private void OnDisable()
        {
            if (_cycle != null) StopCoroutine(_cycle);
        }

        public void Configure(float distance, float idle, float offset = 0f)
        {
            dropDistance = distance;
            idleTime = idle;
            phaseOffset = offset;
            _topPos = transform.position;
            _bottomPos = _topPos + Vector3.down * dropDistance;
        }

        private IEnumerator CycleRoutine()
        {
            if (phaseOffset > 0f) yield return new WaitForSeconds(phaseOffset);
            while (true)
            {
                transform.position = _topPos;
                yield return new WaitForSeconds(idleTime);

                // Telegraph 0.5s shake
                float t = 0f;
                while (t < telegraphTime)
                {
                    t += Time.deltaTime;
                    transform.position = _topPos + new Vector3(Mathf.Sin(t * 55f) * 0.06f, 0f, 0f);
                    yield return null;
                }
                transform.position = _topPos;

                // Slam down
                while ((transform.position - _bottomPos).sqrMagnitude > 0.001f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, _bottomPos, slamSpeed * Time.deltaTime);
                    yield return null;
                }

                yield return new WaitForSeconds(holdBottomTime);

                // Retract
                while ((transform.position - _topPos).sqrMagnitude > 0.001f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, _topPos, returnSpeed * Time.deltaTime);
                    yield return null;
                }
            }
        }
    }
}

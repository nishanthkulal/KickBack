using System;
using UnityEngine;

namespace Portfolio.Core.Pooling
{
    /// <summary>Returns a pooled VFX object to its pool after lifetime elapses.</summary>
    public class PooledEffect : MonoBehaviour
    {
        [SerializeField] private float defaultLifetime = 0.6f;

        private float _timer;
        private Action<PooledEffect> _returnAction;
        private ParticleSystem _ps;

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
        }

        public void Play(float lifetimeOverride, Action<PooledEffect> onReturn)
        {
            _returnAction = onReturn;
            _timer = lifetimeOverride > 0f ? lifetimeOverride : defaultLifetime;
            if (_ps != null)
            {
                _ps.Clear();
                _ps.Play();
            }
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                if (_returnAction != null)
                {
                    var cb = _returnAction;
                    _returnAction = null;
                    cb(this);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}

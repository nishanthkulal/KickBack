using System;
using System.Collections;
using Portfolio.Core.Audio;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Sentry bolt projectile; lethal to Pip until blasted, then flips teal and accelerates 1.5x.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Bolt : MonoBehaviour, IBlastable, IKillsPlayer
    {
        [SerializeField] private Sprite enemySprite;
        [SerializeField] private Sprite reflectedSprite;
        [SerializeField] private SfxCue sfxDeflect;

        private SpriteRenderer _sr;
        private Rigidbody2D _rb;
        private Vector2 _velocity;
        private float _lifetime;
        private bool _reflected;
        private Action<Bolt> _returnToPool;

        public bool IsReflected => _reflected;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            EnsureBody();
        }

        // Trigger contacts need a Rigidbody2D on one side. Bolt targets and walls are static, so without a
        // kinematic body here a bolt would fly straight through them and never open a gate.
        private void EnsureBody()
        {
            if (_rb != null) return;
            if (!TryGetComponent(out _rb)) _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        public void Launch(Vector2 pos, Vector2 velocity, Sprite enemySpr, Sprite reflectedSpr, SfxCue deflectCue, Action<Bolt> onReturn)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            EnsureBody();
            transform.position = pos;
            _rb.position = pos;
            _velocity = velocity;
            enemySprite = enemySpr;
            reflectedSprite = reflectedSpr;
            sfxDeflect = deflectCue;
            _returnToPool = onReturn;
            _reflected = false;
            _lifetime = 5.0f;
            if (enemySprite != null) _sr.sprite = enemySprite;
            UpdateRotation();
        }

        private void FixedUpdate()
        {
            _rb.MovePosition(_rb.position + _velocity * Time.fixedDeltaTime);
            _lifetime -= Time.fixedDeltaTime;
            if (_lifetime <= 0f)
            {
                ReturnNow();
            }
        }

        public void OnBlast(Vector2 direction, float force)
        {
            if (_reflected) return;
            _reflected = true;
            float speed = _velocity.magnitude * 1.5f;
            _velocity = direction.normalized * Mathf.Max(speed, 10f);
            _lifetime = 4.0f;

            if (_sr != null && reflectedSprite != null)
            {
                _sr.sprite = reflectedSprite;
            }
            UpdateRotation();

            if (sfxDeflect != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxDeflect);
            }
            if (!ServiceLocator.TryGet<ISettingsService>(out var s) || s.Current.screenShake > 0.001f)
            {
                StartCoroutine(DeflectFreeze());
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            if (!_reflected)
            {
                var health = other.GetComponent<Kickback.Player.PlayerHealth>() ?? other.GetComponentInParent<Kickback.Player.PlayerHealth>();
                if (health != null)
                {
                    health.Die();
                    ReturnNow();
                    return;
                }
            }
            else
            {
                if (other.TryGetComponent<BoltTarget>(out var target))
                {
                    target.Activate();
                    ReturnNow();
                    return;
                }
            }

            if (!other.isTrigger && !other.CompareTag("Player"))
            {
                ReturnNow();
            }
        }

        private void UpdateRotation()
        {
            if (_velocity.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
                if (_rb != null) _rb.rotation = angle;
            }
        }

        private void ReturnNow()
        {
            var cb = _returnToPool;
            _returnToPool = null;
            if (cb != null) cb(this);
            else gameObject.SetActive(false);
        }

        private IEnumerator DeflectFreeze()
        {
            float prev = Time.timeScale;
            if (prev <= 0f) yield break;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.05f);
            if (Time.timeScale == 0f) Time.timeScale = prev;
        }
    }
}

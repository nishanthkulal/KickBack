using System.Collections;
using Portfolio.Core.Audio;
using Portfolio.Core.Pooling;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using Unity.Cinemachine;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Pushable physics crate pushed by air-cannon blast (impulse 12).</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Crate : MonoBehaviour, IBlastable
    {
        [SerializeField] private SfxCue sfxCrateHit;
        [SerializeField] private PooledEffect woodDustPrefab;

        private Rigidbody2D _rb;
        private Vector3 _initialPos;
        private Quaternion _initialRot;
        private GameObjectPool<PooledEffect> _dustPool;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _initialPos = transform.position;
            _initialRot = transform.rotation;
            if (woodDustPrefab != null)
            {
                var root = new GameObject("CrateDustPool").transform;
                root.SetParent(transform.parent, false);
                _dustPool = new GameObjectPool<PooledEffect>(woodDustPrefab, root, 4, 8);
            }
        }

        public void Configure(SfxCue cue, PooledEffect dustPrefab)
        {
            sfxCrateHit = cue;
            woodDustPrefab = dustPrefab;
        }

        public void OnBlast(Vector2 direction, float force)
        {
            if (_rb == null) return;
            _rb.AddForce(direction.normalized * force, ForceMode2D.Impulse);
            if (_dustPool != null)
            {
                var fx = _dustPool.Get(transform.position, Quaternion.identity);
                fx.Play(0.3f, item => _dustPool.Release(item));
            }
            if (sfxCrateHit != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxCrateHit);
            }
            if (!ServiceLocator.TryGet<ISettingsService>(out var s) || s.Current.screenShake > 0.001f)
            {
                StartCoroutine(MiniFreezeRoutine(0.04f));
            }
        }

        public void ResetCrate()
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
            transform.SetPositionAndRotation(_initialPos, _initialRot);
        }

        private IEnumerator MiniFreezeRoutine(float dur)
        {
            float prev = Time.timeScale;
            if (prev <= 0f) yield break;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(dur);
            if (Time.timeScale == 0f) Time.timeScale = prev;
        }
    }
}

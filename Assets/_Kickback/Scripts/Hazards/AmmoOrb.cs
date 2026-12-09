using System.Collections;
using Kickback.Player;
using Portfolio.Core.Audio;
using Portfolio.Core.Pooling;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Floating pickup restoring 1 shell in mid-air and respawning after 3s.</summary>
    public class AmmoOrb : MonoBehaviour
    {
        [SerializeField] private float respawnDelay = 3f;
        [SerializeField] private SfxCue sfxOrb;
        [SerializeField] private PooledEffect sparkPrefab;

        private Collider2D _col;
        private SpriteRenderer _sr;
        private Vector3 _basePos;
        private bool _available = true;
        private GameObjectPool<PooledEffect> _sparkPool;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _sr = GetComponent<SpriteRenderer>();
            _basePos = transform.position;
            if (sparkPrefab != null)
            {
                var root = new GameObject("OrbSparkPool").transform;
                root.SetParent(transform.parent, false);
                _sparkPool = new GameObjectPool<PooledEffect>(sparkPrefab, root, 4, 8);
            }
        }

        public void Configure(SfxCue cue, PooledEffect sparks)
        {
            sfxOrb = cue;
            sparkPrefab = sparks;
        }

        private void Update()
        {
            if (_available)
            {
                transform.position = _basePos + new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.08f, 0f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_available) return;
            var ammo = other.GetComponent<PlayerAmmo>() ?? other.GetComponentInParent<PlayerAmmo>();
            if (ammo == null) return;

            ammo.AddOrbShell();
            Consume();
        }

        private void Consume()
        {
            _available = false;
            if (_col != null) _col.enabled = false;
            if (_sr != null) _sr.enabled = false;

            if (_sparkPool != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var fx = _sparkPool.Get(_basePos + (Vector3)Random.insideUnitCircle * 0.25f, Quaternion.identity);
                    fx.Play(0.3f, item => _sparkPool.Release(item));
                }
            }
            if (sfxOrb != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxOrb);
            }
            StartCoroutine(RespawnRoutine());
        }

        public void ResetOrb()
        {
            StopAllCoroutines();
            _available = true;
            transform.position = _basePos;
            if (_col != null) _col.enabled = true;
            if (_sr != null) _sr.enabled = true;
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);
            _available = true;
            if (_col != null) _col.enabled = true;
            if (_sr != null) _sr.enabled = true;
        }
    }
}

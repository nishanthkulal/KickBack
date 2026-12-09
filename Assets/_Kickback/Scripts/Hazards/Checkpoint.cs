using System;
using Kickback.Player;
using Portfolio.Core.Audio;
using Portfolio.Core.Pooling;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Finale checkpoint flag updating respawn point without resetting level timer.</summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Sprite upSprite;
        [SerializeField] private SfxCue sfxCheckpoint;
        [SerializeField] private PooledEffect sparkPrefab;

        private SpriteRenderer _sr;
        private bool _reached;
        private GameObjectPool<PooledEffect> _sparkPool;

        public bool IsReached => _reached;
        public event Action<Checkpoint> Reached;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (sparkPrefab != null)
            {
                var root = new GameObject($"{name}_Sparks").transform;
                root.SetParent(transform.parent, false);
                _sparkPool = new GameObjectPool<PooledEffect>(sparkPrefab, root, 4, 8);
            }
        }

        public void Configure(Sprite downSpr, Sprite upSpr, SfxCue cue, PooledEffect sparks)
        {
            downSprite = downSpr;
            upSprite = upSpr;
            sfxCheckpoint = cue;
            sparkPrefab = sparks;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_reached) return;
            var health = other.GetComponent<PlayerHealth>() ?? other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;

            _reached = true;
            health.SetRespawnPoint(transform.position + Vector3.up * 0.5f);
            if (_sr != null && upSprite != null) _sr.sprite = upSprite;

            if (_sparkPool != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var fx = _sparkPool.Get(transform.position + Vector3.up * 0.8f + (Vector3)UnityEngine.Random.insideUnitCircle * 0.3f, Quaternion.identity);
                    fx.Play(0.35f, item => _sparkPool.Release(item));
                }
            }
            if (sfxCheckpoint != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxCheckpoint);
            }
            Reached?.Invoke(this);
        }

        public void ResetCheckpoint()
        {
            _reached = false;
            if (_sr != null && downSprite != null) _sr.sprite = downSprite;
        }
    }
}

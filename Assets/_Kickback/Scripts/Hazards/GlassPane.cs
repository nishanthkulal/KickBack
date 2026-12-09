using System.Collections;
using Portfolio.Core.Audio;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using Unity.Cinemachine;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Breakable glass pane that shatters into 12 pooled shards when hit by a cannon blast.</summary>
    public class GlassPane : MonoBehaviour, IBlastable
    {
        [SerializeField] private SfxCue sfxGlass;
        [SerializeField] private Sprite shardSprite;
        [SerializeField] private CinemachineImpulseSource impulseSource;

        private Collider2D _col;
        private SpriteRenderer _sr;
        private Rigidbody2D[] _shards;
        private Transform _shardRoot;
        private bool _broken;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _sr = GetComponent<SpriteRenderer>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            BuildShardPool();
        }

        public void Configure(SfxCue cue, Sprite shard)
        {
            sfxGlass = cue;
            shardSprite = shard;
            BuildShardPool();
        }

        private void BuildShardPool()
        {
            if (_shards != null || shardSprite == null) return;
            _shardRoot = new GameObject($"{name}_Shards").transform;
            _shardRoot.SetParent(transform.parent, false);
            _shards = new Rigidbody2D[12];
            for (int i = 0; i < 12; i++)
            {
                var go = new GameObject($"Shard_{i}");
                go.transform.SetParent(_shardRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = shardSprite;
                sr.sortingLayerName = "VFX";
                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.4f;
                go.SetActive(false);
                _shards[i] = rb;
            }
        }

        public void OnBlast(Vector2 direction, float force)
        {
            if (_broken) return;
            _broken = true;
            if (_col != null) _col.enabled = false;
            if (_sr != null) _sr.enabled = false;

            if (_shards != null)
            {
                Vector3 basePos = transform.position;
                for (int i = 0; i < _shards.Length; i++)
                {
                    var rb = _shards[i];
                    rb.gameObject.SetActive(true);
                    rb.transform.position = basePos + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-1.2f, 1.2f), 0f);
                    Vector2 vel = direction.normalized * Random.Range(5f, 10f) + new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 5f));
                    rb.linearVelocity = vel;
                    rb.angularVelocity = Random.Range(-540f, 540f);
                }
            }

            if (sfxGlass != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxGlass);
            }

            float shakeScale = ServiceLocator.TryGet<ISettingsService>(out var s) ? s.Current.screenShake : 1f;
            if (shakeScale > 0.001f)
            {
                if (impulseSource != null) impulseSource.GenerateImpulse(direction.normalized * (0.1f * shakeScale));
                StartCoroutine(FreezeAndHideShards());
            }
            else
            {
                StartCoroutine(HideShardsLater());
            }
        }

        public void ResetGlass()
        {
            _broken = false;
            if (_col != null) _col.enabled = true;
            if (_sr != null) _sr.enabled = true;
            if (_shards != null)
            {
                foreach (var rb in _shards)
                {
                    if (rb != null) rb.gameObject.SetActive(false);
                }
            }
        }

        private IEnumerator FreezeAndHideShards()
        {
            float prev = Time.timeScale;
            if (prev > 0f)
            {
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(0.04f);
                if (Time.timeScale == 0f) Time.timeScale = prev;
            }
            yield return new WaitForSeconds(1.2f);
            HideShards();
        }

        private IEnumerator HideShardsLater()
        {
            yield return new WaitForSeconds(1.2f);
            HideShards();
        }

        private void HideShards()
        {
            if (_shards == null) return;
            foreach (var rb in _shards)
            {
                if (rb != null) rb.gameObject.SetActive(false);
            }
        }
    }
}

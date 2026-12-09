using Portfolio.Core.Pooling;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>World 3 Sentry Turret firing a slow bolt at Pip every 2 seconds using ObjectPool.</summary>
    public class Turret : MonoBehaviour
    {
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform muzzleTransform;
        [SerializeField] private Bolt boltPrefab;
        [SerializeField] private Sprite enemyBoltSprite;
        [SerializeField] private Sprite reflectedBoltSprite;
        [SerializeField] private Portfolio.Core.Audio.SfxCue sfxDeflect;
        [SerializeField] private float fireInterval = 2.0f;
        [SerializeField] private float boltSpeed = 6.5f;
        [SerializeField] private float detectRange = 18.0f;

        private GameObjectPool<Bolt> _boltPool;
        private Transform _player;
        private float _timer;

        public void Configure(Transform head, Transform muzzle, Bolt prefab, Sprite enemySpr, Sprite reflectedSpr, Portfolio.Core.Audio.SfxCue deflectCue)
        {
            headTransform = head;
            muzzleTransform = muzzle;
            boltPrefab = prefab;
            enemyBoltSprite = enemySpr;
            reflectedBoltSprite = reflectedSpr;
            sfxDeflect = deflectCue;
            InitPool();
        }

        private void Awake()
        {
            InitPool();
        }

        private void InitPool()
        {
            if (_boltPool != null || boltPrefab == null) return;
            var root = new GameObject($"{name}_BoltPool").transform;
            _boltPool = new GameObjectPool<Bolt>(boltPrefab, root, 4, 12);
        }

        private void Update()
        {
            if (_player == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null) _player = go.transform;
                else return;
            }

            Vector2 pivot = headTransform != null ? (Vector2)headTransform.position : (Vector2)transform.position;
            Vector2 delta = (Vector2)_player.position - pivot;
            if (delta.sqrMagnitude > detectRange * detectRange) return;

            if (headTransform != null && delta.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                headTransform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            _timer += Time.deltaTime;
            if (_timer >= fireInterval)
            {
                _timer = 0f;
                Fire(delta.normalized);
            }
        }

        private void Fire(Vector2 dir)
        {
            if (_boltPool == null) return;
            Vector2 spawnPos = muzzleTransform != null ? (Vector2)muzzleTransform.position : (Vector2)transform.position;
            var bolt = _boltPool.Get(spawnPos, Quaternion.identity);
            bolt.Launch(spawnPos, dir * boltSpeed, enemyBoltSprite, reflectedBoltSprite, sfxDeflect, b => _boltPool.Release(b));
        }
    }
}

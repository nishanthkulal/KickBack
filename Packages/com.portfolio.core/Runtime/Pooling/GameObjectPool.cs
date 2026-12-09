using System;
using UnityEngine;
using UnityEngine.Pool;

namespace Portfolio.Core.Pooling
{
    /// <summary>Generic zero-allocation runtime wrapper around UnityEngine.Pool.ObjectPool.</summary>
    public class GameObjectPool<T> where T : Component
    {
        private readonly ObjectPool<T> _pool;
        private readonly Transform _parent;

        public GameObjectPool(T prefab, Transform parent, int initialSize = 8, int maxSize = 64)
        {
            _parent = parent;
            _pool = new ObjectPool<T>(
                createFunc: () =>
                {
                    var instance = UnityEngine.Object.Instantiate(prefab, _parent);
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                actionOnGet: item => item.gameObject.SetActive(true),
                actionOnRelease: item =>
                {
                    item.gameObject.SetActive(false);
                    if (_parent != null) item.transform.SetParent(_parent, false);
                },
                actionOnDestroy: item =>
                {
                    if (item != null) UnityEngine.Object.Destroy(item.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: initialSize,
                maxSize: maxSize
            );

            // Prewarm so nothing instantiates during gameplay
            var warmup = new T[initialSize];
            for (int i = 0; i < initialSize; i++) warmup[i] = _pool.Get();
            for (int i = 0; i < initialSize; i++) _pool.Release(warmup[i]);
        }

        public T Get(Vector3 worldPos, Quaternion rotation)
        {
            var item = _pool.Get();
            item.transform.SetPositionAndRotation(worldPos, rotation);
            return item;
        }

        public void Release(T item)
        {
            if (item != null) _pool.Release(item);
        }
    }
}

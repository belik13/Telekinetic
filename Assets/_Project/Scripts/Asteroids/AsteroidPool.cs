using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Telekinetic.Asteroids
{
    /// <summary>
    /// Holds one <see cref="ObjectPool{T}"/> per asteroid size. Spawners use
    /// <see cref="Get"/> to obtain a configured, active asteroid placed at the
    /// requested position with the given velocity.
    /// </summary>
    public class AsteroidPool : MonoBehaviour
    {
        [Serializable]
        public class PoolEntry
        {
            public AsteroidSize size;
            public Asteroid prefab;
            public int defaultCapacity = 20;
            public int maxSize = 200;
        }

        [SerializeField] private List<PoolEntry> entries = new();
        [SerializeField] private Transform poolParent;

        private readonly Dictionary<AsteroidSize, ObjectPool<Asteroid>> pools = new();

        public static AsteroidPool Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            if (poolParent == null) poolParent = transform;
            foreach (var e in entries)
            {
                var entry = e;
                pools[entry.size] = new ObjectPool<Asteroid>(
                    createFunc: () =>
                    {
                        var inst = Instantiate(entry.prefab, poolParent);
                        inst.gameObject.SetActive(false);
                        return inst;
                    },
                    actionOnGet: a => a.gameObject.SetActive(true),
                    actionOnRelease: a => a.gameObject.SetActive(false),
                    actionOnDestroy: a => { if (a != null) Destroy(a.gameObject); },
                    collectionCheck: false,
                    defaultCapacity: entry.defaultCapacity,
                    maxSize: entry.maxSize);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Spawn an asteroid at the given position with the given velocity.</summary>
        public Asteroid Get(AsteroidSize size, Vector3 position, Vector3 velocity)
        {
            if (!pools.TryGetValue(size, out var pool))
            {
                Debug.LogError($"[AsteroidPool] No pool configured for size {size}");
                return null;
            }
            var a = pool.Get();
            a.transform.SetPositionAndRotation(position, UnityEngine.Random.rotation);
            a.Launch(velocity, asteroid => pool.Release(asteroid));
            return a;
        }
    }
}

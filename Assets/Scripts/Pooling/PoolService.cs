using System;
using System.Collections.Generic;
using TTT.Data.Pooling;
using UnityEngine;

namespace TTT.Pooling
{
    [DefaultExecutionOrder(-150), DisallowMultipleComponent]
    public sealed class PoolService : MonoBehaviour
    {
        [SerializeField] private PoolConfig config;
        [SerializeField] private Transform poolRoot;
        private readonly Dictionary<GameObject, PrefabPool> pools = new Dictionary<GameObject, PrefabPool>();
        private bool initialized, disposed;
        private void Awake() => Initialize();
        public void Initialize()
        {
            if (disposed) throw new ObjectDisposedException(nameof(PoolService));
            if (initialized) return;
            if (config == null || poolRoot == null) throw new InvalidOperationException("Pool Config and Pool Root are required.");
            config.Validate();
            if (transform == poolRoot || transform.IsChildOf(poolRoot)) throw new InvalidOperationException("Pool Root cannot contain PoolService.");
            poolRoot.gameObject.SetActive(false);
            foreach (var entry in config.Entries)
            {
                var storage = new GameObject(entry.Prefab.name + "Pool").transform; storage.SetParent(poolRoot, false);
                var pool = new PrefabPool(this, entry.Prefab, storage, entry.MaxInactive); pools.Add(entry.Prefab, pool);
                pool.Prewarm(entry.PrewarmCount);
            }
            initialized = true;
        }
        // Returns an INACTIVE instance. Configure pose/data, then call lease.Activate().
        public PoolLease Rent(GameObject prefab, Transform parent)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) throw new InvalidOperationException("Pools can only rent from an enabled service in Play Mode.");
            Initialize();
            if (prefab == null || !pools.TryGetValue(prefab, out var pool)) throw new InvalidOperationException("Prefab is not registered in PoolConfig.");
            if (parent == null || parent == poolRoot || parent.IsChildOf(poolRoot)) throw new InvalidOperationException("Rent requires a parent outside inactive Pool Root.");
            return pool.Rent(parent);
        }
        public bool Return(PoolLease lease)
        {
            if (disposed || !lease.IsValid || lease.Instance.Owner.Service != this) return false;
            return lease.Instance.Owner.Return(lease);
        }
        public bool IsRegistered(GameObject prefab) => !disposed && prefab != null && pools.ContainsKey(prefab);
        public int GetActiveCount(GameObject prefab) => pools.TryGetValue(prefab, out var pool) ? pool.ActiveCount : 0;
        public int GetInactiveCount(GameObject prefab) => pools.TryGetValue(prefab, out var pool) ? pool.InactiveCount : 0;
        public int GetTotalCreated(GameObject prefab) => pools.TryGetValue(prefab, out var pool) ? pool.TotalCreated : 0;
        private void OnDestroy()
        {
            disposed = true;
            foreach (var pool in pools.Values) pool.Dispose();
            pools.Clear();
        }
    }
}

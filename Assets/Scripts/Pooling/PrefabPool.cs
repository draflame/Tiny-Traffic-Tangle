using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace TTT.Pooling
{
    internal sealed class PrefabPool : IDisposable
    {
        private readonly ObjectPool<PooledInstance> pool;
        private readonly HashSet<PooledInstance> rented = new HashSet<PooledInstance>();
        private readonly GameObject prefab;
        private readonly Transform storage;
        public PoolService Service { get; }
        public bool IsDisposed { get; private set; }
        public int ActiveCount => rented.Count;
        public int InactiveCount => pool.CountInactive;
        public int TotalCreated { get; private set; }

        public PrefabPool(PoolService service, GameObject prefab, Transform storage, int maxInactive)
        {
            Service = service; this.prefab = prefab; this.storage = storage;
            pool = new ObjectPool<PooledInstance>(Create, null, null, DestroyInstance, true, Mathf.Min(16, maxInactive), maxInactive);
        }
        private PooledInstance Create()
        {
            // Storage is inactive: prefab OnEnable cannot run before the caller configures a lease.
            var go = UnityEngine.Object.Instantiate(prefab, storage, false); go.name = prefab.name; go.SetActive(false);
            var instance = go.GetComponent<PooledInstance>(); if (instance == null) instance = go.AddComponent<PooledInstance>();
            instance.Initialize(this); TotalCreated++; return instance;
        }
        public void Prewarm(int count)
        {
            var items = new List<PooledInstance>(count);
            // Hold all items together; repeatedly Get/Release would only warm one object.
            for (var i = 0; i < count; i++) items.Add(pool.Get());
            foreach (var item in items) pool.Release(item);
        }
        public PoolLease Rent(Transform parent)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(PrefabPool));
            var instance = pool.Get();
            instance.BeginLease(parent); rented.Add(instance);
            var lease = new PoolLease(instance);
            if (instance.Notify(true)) return lease;
            Return(lease); pool.Clear();
            throw new InvalidOperationException("Could not initialize a pooled instance.");
        }
        public bool Return(PoolLease lease)
        {
            if (!lease.IsValid || lease.Instance.Owner != this || !rented.Remove(lease.Instance)) return false;
            var instance = lease.Instance;
            instance.Invalidate();
            var healthy = instance.Notify(false);
            instance.gameObject.SetActive(false); instance.transform.SetParent(storage, false);
            pool.Release(instance);
            // A failing reset must never leave a broken instance available for reuse.
            if (!healthy) pool.Clear();
            return true;
        }
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            foreach (var instance in rented)
            {
                if (instance == null) continue;
                instance.Invalidate(); instance.Notify(false); DestroyInstance(instance);
            }
            rented.Clear(); pool.Dispose();
        }
        private static void DestroyInstance(PooledInstance instance)
        {
            if (instance == null) return;
            instance.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(instance.gameObject);
            else UnityEngine.Object.DestroyImmediate(instance.gameObject);
        }
    }
}

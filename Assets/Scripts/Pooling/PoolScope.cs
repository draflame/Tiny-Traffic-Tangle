using System;
using System.Collections.Generic;

namespace TTT.Pooling
{
    /// <summary>Owns leases independently of object parenting, for one effect or generated board.</summary>
    public sealed class PoolScope : IDisposable
    {
        private readonly PoolService service;
        private readonly List<PoolLease> leases = new List<PoolLease>();
        private bool disposed;
        public int ActiveCount { get { var count = 0; foreach (var lease in leases) if (lease.IsValid) count++; return count; } }
        public PoolScope(PoolService service) { this.service = service != null ? service : throw new ArgumentNullException(nameof(service)); }
        public PoolLease Rent(UnityEngine.GameObject prefab, UnityEngine.Transform parent)
        {
            if (disposed) throw new ObjectDisposedException(nameof(PoolScope));
            var lease = service.Rent(prefab, parent); leases.Add(lease); return lease;
        }
        public bool Return(PoolLease lease)
        {
            for (var i = leases.Count - 1; i >= 0; i--)
                if (leases[i].Instance == lease.Instance && leases[i].Version == lease.Version)
                { leases.RemoveAt(i); return service != null && service.Return(lease); }
            return false;
        }
        public void Clear()
        {
            for (var i = leases.Count - 1; i >= 0; i--) if (service != null) service.Return(leases[i]);
            leases.Clear();
        }
        public void Dispose() { if (disposed) return; Clear(); disposed = true; }
    }
}

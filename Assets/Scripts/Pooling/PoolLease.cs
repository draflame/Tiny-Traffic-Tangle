using UnityEngine;

namespace TTT.Pooling
{
    /// <summary>A handle for one use of an instance. Old handles cannot affect its next use.</summary>
    public readonly struct PoolLease
    {
        public PooledInstance Instance { get; }
        public ulong Version { get; }
        internal PoolLease(PooledInstance instance) { Instance = instance; Version = instance.LeaseVersion; }
        public bool IsValid => Instance != null && Instance.IsRented && Instance.LeaseVersion == Version && Instance.Owner != null && !Instance.Owner.IsDisposed;
        public GameObject GameObject => IsValid ? Instance.gameObject : null;
        public Transform Transform => IsValid ? Instance.transform : null;
        public bool Activate()
        {
            if (!IsValid) return false;
            Instance.gameObject.SetActive(true); return true;
        }
    }
}

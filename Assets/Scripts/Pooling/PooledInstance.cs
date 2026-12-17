using System;
using System.Linq;
using UnityEngine;

namespace TTT.Pooling
{
    [DisallowMultipleComponent]
    public sealed class PooledInstance : MonoBehaviour
    {
        public bool IsRented { get; private set; }
        public ulong LeaseVersion { get; private set; }
        public bool IsPoolOwned => Owner != null;
        public PoolLease CurrentLease => IsRented ? new PoolLease(this) : default;
        internal PrefabPool Owner { get; private set; }
        private IPoolable[] callbacks;
        private Vector3 restingScale;
        internal void Initialize(PrefabPool owner)
        {
            Owner = owner; restingScale = transform.localScale;
            callbacks = GetComponentsInChildren<MonoBehaviour>(true).OfType<IPoolable>().ToArray();
        }
        internal void BeginLease(Transform parent)
        {
            LeaseVersion++; IsRented = true;
            transform.SetParent(parent, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = restingScale;
        }
        internal void Invalidate() => IsRented = false;
        internal bool Notify(bool renting)
        {
            var success = true;
            foreach (var callback in callbacks)
                try { if (renting) callback.OnPoolRent(); else callback.OnPoolReturn(); }
                catch (Exception error) { success = false; Debug.LogWarning("Pool lifecycle failed: " + error.Message, this); }
            return success;
        }
    }
}

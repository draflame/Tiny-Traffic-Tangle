using System;
using System.Collections.Generic;
using UnityEngine;

namespace TTT.Data.Pooling
{
    [CreateAssetMenu(fileName = "PoolConfig", menuName = "TTT/Pooling/Pool Config")]
    public sealed class PoolConfig : ScriptableObject
    {
        [SerializeField] private PoolEntry[] entries = Array.Empty<PoolEntry>();
        public IReadOnlyList<PoolEntry> Entries => Array.AsReadOnly(entries ?? Array.Empty<PoolEntry>());
        public void Validate()
        {
            var prefabs = new HashSet<GameObject>();
            foreach (var entry in Entries)
                if (entry == null || entry.Prefab == null || !prefabs.Add(entry.Prefab)
                    || entry.MaxInactive < 1 || entry.PrewarmCount < 0 || entry.PrewarmCount > entry.MaxInactive)
                    throw new InvalidOperationException("Pool entries need unique prefabs and 0 <= Prewarm Count <= Max Inactive (at least 1).");
        }
    }
}

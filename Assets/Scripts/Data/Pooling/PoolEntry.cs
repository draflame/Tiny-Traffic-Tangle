using System;
using UnityEngine;

namespace TTT.Data.Pooling
{
    [Serializable]
    public sealed class PoolEntry
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0)] private int prewarmCount;
        [SerializeField, Min(1)] private int maxInactive = 32;
        public GameObject Prefab => prefab;
        public int PrewarmCount => prewarmCount;
        public int MaxInactive => maxInactive;
    }
}

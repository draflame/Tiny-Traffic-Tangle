using System;
using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "TTT/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private LevelData[] levels = Array.Empty<LevelData>();

        public int Count => levels?.Length ?? 0;

        public bool TryGetLevel(int index, out LevelData level)
        {
            level = null;
            if (index < 0 || index >= Count) return false;
            level = levels[index];
            return level != null;
        }
    }
}

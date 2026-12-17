using System;
using UnityEngine;

namespace TTT.Data.Boosters
{
    [CreateAssetMenu(fileName = "BoosterCatalog", menuName = "TTT/Boosters/Catalog")]
    public sealed class BoosterCatalog : ScriptableObject
    {
        [SerializeField] private BoosterDefinition[] definitions = Array.Empty<BoosterDefinition>();
        public BoosterDefinition Find(BoosterType type) => Array.Find(definitions, d => d != null && d.Type == type);
    }
}

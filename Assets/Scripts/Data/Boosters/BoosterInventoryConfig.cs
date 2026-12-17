using System;
using UnityEngine;

namespace TTT.Data.Boosters
{
    [CreateAssetMenu(fileName = "BoosterInventoryConfig", menuName = "TTT/Boosters/Inventory Config")]
    public sealed class BoosterInventoryConfig : ScriptableObject
    {
        [SerializeField] private BoosterAmount[] startingAmounts = {
            new BoosterAmount(BoosterType.Undo, 3), new BoosterAmount(BoosterType.SuperUndo, 1),
            new BoosterAmount(BoosterType.Shuffle, 3), new BoosterAmount(BoosterType.Magnet, 1) };
        public int GetStartingAmount(BoosterType type)
        {
            foreach (var entry in startingAmounts) if (entry.Type == type) return entry.Amount;
            return 0;
        }
    }
}

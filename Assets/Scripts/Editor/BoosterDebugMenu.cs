using System;
using TTT.Data.Boosters;
using TTT.Gameplay.Boosters;
using UnityEditor;
using UnityEngine;

namespace TTT.Editor
{
    public static class BoosterDebugMenu
    {
        [MenuItem("TTT/Boosters/Grant 5 of each (Play Mode)")]
        private static void Grant()
        {
            var inventory = BoosterInventoryHost.Instance?.Inventory;
            if (!Application.isPlaying || inventory == null) { Debug.LogWarning("Enter Play Mode to edit booster inventory."); return; }
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) inventory.Grant(type, 5);
        }
        [MenuItem("TTT/Boosters/Reset to configured defaults (Play Mode)")]
        private static void Reset()
        {
            var inventory = BoosterInventoryHost.Instance?.Inventory;
            if (!Application.isPlaying || inventory == null) { Debug.LogWarning("Enter Play Mode to edit booster inventory."); return; }
            inventory.ResetToDefaults();
        }
    }
}

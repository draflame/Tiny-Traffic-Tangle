using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Editor.Boosters;
using TTT.Gameplay.Boosters;
using TTT.Persistence;
using UnityEngine;

public static class BoosterInventoryDebugChecks
{
    public static object Run()
    {
        var prefix = "ttt.test.debug." + Guid.NewGuid().ToString("N") + ".";
        var config = ScriptableObject.CreateInstance<BoosterInventoryConfig>();
        var store = new PlayerPrefsBoosterStore(prefix);
        var service = new BoosterInventoryDebugService(config, store, () => null);
        var checks = 0;
        void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
        try
        {
            var before = service.ReadCounts();
            Require(before[BoosterType.Undo] == 3 && !PlayerPrefs.HasKey(prefix + "initialGrantApplied")
                && !PlayerPrefs.HasKey(prefix + "count.0"), "Opening/read initialized PlayerPrefs."); checks++;
            service.Save(new Dictionary<BoosterType, int> { { BoosterType.Undo, 17 } });
            var reloaded = service.ReadCounts();
            Require(reloaded[BoosterType.Undo] == 17 && reloaded[BoosterType.SuperUndo] == 1
                && reloaded[BoosterType.Shuffle] == 3, "Single save overwrote other counts."); checks++;
            service.Save(new Dictionary<BoosterType, int> { { BoosterType.Magnet, 0 }, { BoosterType.Shuffle, 123 } });
            var inventory = new BoosterInventory(config, store);
            Require(inventory.GetCount(BoosterType.Magnet) == 0 && inventory.GetCount(BoosterType.Shuffle) == 123
                && inventory.GetCount(BoosterType.Undo) == 17, "New session did not load saved values exactly."); checks++;
            service.Save(new Dictionary<BoosterType, int> { { BoosterType.Undo, -5 }, { BoosterType.Magnet, int.MaxValue } });
            Require(service.ReadCounts()[BoosterType.Undo] == 0 && service.ReadCounts()[BoosterType.Magnet] == int.MaxValue,
                "Negative/max count handling is wrong."); checks++;
            var live = new BoosterInventory(config, store); var notifications = 0;
            live.Changed += () => notifications++;
            var liveService = new BoosterInventoryDebugService(config, store, () => live);
            liveService.Save(new Dictionary<BoosterType, int> { { BoosterType.Undo, 8 }, { BoosterType.SuperUndo, 9 } });
            Require(notifications == 1 && live.GetCount(BoosterType.Undo) == 8 && live.GetCount(BoosterType.SuperUndo) == 9
                && store.Read()[BoosterType.Undo] == 8 && liveService.HasLiveInventory, "Live save was not a single persistent update."); checks++;
            var rejected = false;
            try { liveService.Save(new Dictionary<BoosterType, int> { { BoosterType.Undo, 200 }, { (BoosterType)99, 1 } }); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected && live.GetCount(BoosterType.Undo) == 8 && notifications == 1
                && store.Read()[BoosterType.Undo] == 8, "Invalid input partially committed."); checks++;
            return new { passed = true, checks, readsDoNotWrite = true, editSavePersists = true, liveUpdatesOnce = true };
        }
        finally
        {
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) PlayerPrefs.DeleteKey(prefix + "count." + (int)type);
            PlayerPrefs.DeleteKey(prefix + "schemaVersion"); PlayerPrefs.DeleteKey(prefix + "initialGrantApplied"); PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(config);
        }
    }
}

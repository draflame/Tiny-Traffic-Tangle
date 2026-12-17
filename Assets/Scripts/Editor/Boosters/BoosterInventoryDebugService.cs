using System;
using System.Collections.Generic;
using TTT.Data.Boosters;
using TTT.Gameplay.Boosters;
using TTT.Persistence;
using UnityEngine;
using TTT.Editor.Economy;

namespace TTT.Editor.Boosters
{
    public sealed class BoosterInventoryDebugService
    {
        private readonly PlayerPrefsBoosterStore store;
        private readonly BoosterInventoryConfig defaults;
        private readonly Func<BoosterInventory> getInventory;
        private readonly bool useProfile;

        public BoosterInventoryDebugService(BoosterInventoryConfig defaults = null,
            PlayerPrefsBoosterStore store = null, Func<BoosterInventory> getInventory = null)
        {
            this.defaults = defaults;
            useProfile = store == null && getInventory == null;
            this.store = store ?? new PlayerPrefsBoosterStore();
            this.getInventory = getInventory ?? (() => Application.isPlaying ? BoosterInventoryHost.Instance?.Inventory : null);
        }
        public bool HasLiveInventory => getInventory() != null;
        public Dictionary<BoosterType, int> ReadCounts()
        {
            var inventory = getInventory();
            if (inventory == null)
            {
                if (useProfile && EconomyEditorAccess.HasSave)
                {
                    var profile = EconomyEditorAccess.Open(); var amounts = new Dictionary<BoosterType, int>();
                    foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) amounts[type] = profile.GetBoosterCount(type);
                    return amounts;
                }
                return store.Read(defaults);
            }
            var result = new Dictionary<BoosterType, int>();
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) result[type] = inventory.GetCount(type);
            return result;
        }
        public void Save(IReadOnlyDictionary<BoosterType, int> amounts)
        {
            if (amounts == null) throw new ArgumentNullException(nameof(amounts));
            if (amounts.Count == 0) return;
            foreach (var pair in amounts)
                if (!Enum.IsDefined(typeof(BoosterType), pair.Key)) throw new ArgumentOutOfRangeException(nameof(amounts));
            var inventory = getInventory();
            if (inventory != null) { inventory.SetCounts(amounts); return; }
            if (useProfile) { EconomyEditorAccess.Open().SetBoosterCounts(amounts); return; }
            var next = ReadCounts();
            foreach (var pair in amounts) next[pair.Key] = Math.Max(0, pair.Value);
            store.Save(next);
        }
    }
}

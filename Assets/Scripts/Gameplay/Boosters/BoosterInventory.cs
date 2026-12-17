using System;
using System.Collections.Generic;
using TTT.Data.Boosters;
using TTT.Persistence;
using TTT.Gameplay.Economy;

namespace TTT.Gameplay.Boosters
{
    public sealed class BoosterInventory
    {
        private readonly IBoosterInventoryStore store;
        private readonly BoosterInventoryConfig config;
        private Dictionary<BoosterType, int> counts;
        private readonly EconomyTransactionService economy;
        private event Action changed;
        public event Action Changed
        {
            add { if (economy != null) economy.Changed += value; else changed += value; }
            remove { if (economy != null) economy.Changed -= value; else changed -= value; }
        }
        public BoosterInventory(BoosterInventoryConfig config, IBoosterInventoryStore store)
        { this.config = config; this.store = store; counts = store.Load(config); }
        public BoosterInventory(BoosterInventoryConfig config, EconomyTransactionService economy)
        { this.config = config; this.economy = economy ?? throw new ArgumentNullException(nameof(economy)); }
        public int GetCount(BoosterType type) => economy != null ? economy.GetBoosterCount(type) : counts.TryGetValue(type, out var count) ? count : 0;
        private Dictionary<BoosterType, int> SnapshotCounts()
        {
            var result = new Dictionary<BoosterType, int>();
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) result[type] = GetCount(type);
            return result;
        }
        public bool TrySpend(BoosterType type, int amount = 1)
        {
            if (amount <= 0 || GetCount(type) < amount) return false;
            var next = SnapshotCounts(); next[type] -= amount;
            Commit(next); return true;
        }
        public void Grant(BoosterType type, int amount)
        {
            if (!Enum.IsDefined(typeof(BoosterType), type) || amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            var next = SnapshotCounts();
            next[type] = (int)Math.Min(int.MaxValue, (long)GetCount(type) + amount);
            Commit(next);
        }
        public void ResetToDefaults()
        {
            var next = new Dictionary<BoosterType, int>();
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) next[type] = config.GetStartingAmount(type);
            Commit(next);
        }
        public void SetCounts(IReadOnlyDictionary<BoosterType, int> amounts)
        {
            if (amounts == null) throw new ArgumentNullException(nameof(amounts));
            if (amounts.Count == 0) return;
            var next = SnapshotCounts();
            foreach (var pair in amounts)
            {
                if (!Enum.IsDefined(typeof(BoosterType), pair.Key)) throw new ArgumentOutOfRangeException(nameof(amounts));
                next[pair.Key] = Math.Max(0, pair.Value);
            }
            Commit(next);
        }
        private void Commit(Dictionary<BoosterType, int> next)
        {
            if (economy != null) { economy.SetBoosterCounts(next); return; }
            store.Save(next); counts = next; changed?.Invoke();
        }
    }
}

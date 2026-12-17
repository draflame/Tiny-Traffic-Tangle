using System;
using System.Collections.Generic;
using TTT.Data.Boosters;
using TTT.Persistence;

namespace TTT.Gameplay.Boosters
{
    public sealed class BoosterInventory
    {
        private readonly IBoosterInventoryStore store;
        private readonly BoosterInventoryConfig config;
        private Dictionary<BoosterType, int> counts;
        public event Action Changed;
        public BoosterInventory(BoosterInventoryConfig config, IBoosterInventoryStore store)
        { this.config = config; this.store = store; counts = store.Load(config); }
        public int GetCount(BoosterType type) => counts.TryGetValue(type, out var count) ? count : 0;
        public bool TrySpend(BoosterType type, int amount = 1)
        {
            if (amount <= 0 || GetCount(type) < amount) return false;
            var next = new Dictionary<BoosterType, int>(counts); next[type] -= amount;
            Commit(next); return true;
        }
        public void Grant(BoosterType type, int amount)
        {
            if (!Enum.IsDefined(typeof(BoosterType), type) || amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            var next = new Dictionary<BoosterType, int>(counts);
            next[type] = (int)Math.Min(int.MaxValue, (long)GetCount(type) + amount);
            Commit(next);
        }
        public void ResetToDefaults()
        {
            var next = new Dictionary<BoosterType, int>();
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType))) next[type] = config.GetStartingAmount(type);
            Commit(next);
        }
        private void Commit(Dictionary<BoosterType, int> next)
        { store.Save(next); counts = next; Changed?.Invoke(); }
    }
}

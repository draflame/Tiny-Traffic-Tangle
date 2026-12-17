using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data;
using TTT.Gameplay.Economy;

namespace TTT.Level
{
    /// <summary>Stable IDs are saved; catalog order only determines the next playable level.</summary>
    public sealed class LevelProgressService
    {
        private readonly EconomyTransactionService transactions;
        public LevelProgressService(EconomyTransactionService transactions)
        { this.transactions = transactions ?? throw new ArgumentNullException(nameof(transactions)); }
        public event Action Changed { add => transactions.Changed += value; remove => transactions.Changed -= value; }
        public bool IsCompleted(string id) => Array.IndexOf(transactions.Snapshot().completedLevelIds, id) >= 0;
        public string[] CompletedIds => transactions.Snapshot().completedLevelIds;

        // When everything is complete, Play replays the final catalog entry.
        public bool TryGetPlayLevel(LevelCatalog catalog, out int index, out bool allCompleted, out string reason)
        {
            index = -1; allCompleted = false;
            if (!ValidateCatalog(catalog, out reason)) return false;
            var completed = new HashSet<string>(CompletedIds, StringComparer.Ordinal);
            for (var i = 0; i < catalog.Count; i++)
            {
                catalog.TryGetLevel(i, out var level);
                if (!completed.Contains(level.LevelId)) { index = i; return true; }
            }
            index = catalog.Count - 1; allCompleted = true; return true;
        }

        public static bool ValidateCatalog(LevelCatalog catalog, out string reason)
        {
            reason = null;
            if (catalog == null || catalog.Count == 0) { reason = "The level catalog is empty."; return false; }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < catalog.Count; i++)
                if (!catalog.TryGetLevel(i, out var level) || string.IsNullOrWhiteSpace(level.LevelId) || !ids.Add(level.LevelId))
                { reason = $"Catalog entry {i + 1} is missing or has an empty/duplicate LevelId."; return false; }
            return true;
        }

        // Editor tools use the same transaction/save path as runtime. Reward claims stay separate.
        public bool TrySetCompleted(string id, bool completed, out string reason)
        {
            if (string.IsNullOrWhiteSpace(id)) { reason = "LevelId is required."; return false; }
            if (IsCompleted(id) == completed) { reason = null; return true; }
            return transactions.TryCommit(transactions.Revision, next => {
                next.completedLevelIds = completed ? next.completedLevelIds.Concat(new[] { id }).ToArray()
                    : next.completedLevelIds.Where(value => value != id).ToArray(); return true;
            }, out reason);
        }
        public bool TryReset(out string reason) => transactions.TryCommit(transactions.Revision, next => {
            next.completedLevelIds = Array.Empty<string>(); return true;
        }, out reason);
    }
}

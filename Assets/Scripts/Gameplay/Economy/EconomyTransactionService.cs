using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Persistence;
using UnityEngine;
namespace TTT.Gameplay.Economy
{
    public sealed class EconomyTransactionService
    {
        private readonly IPlayerSaveRepository repository;
        private PlayerSaveData data;
        private bool committing;
        public event Action Changed;
        public int Coins => data.coins;
        public long Revision => data.revision;
        public EconomyTransactionService(IPlayerSaveRepository repository, int startingCoins,
            BoosterInventoryConfig defaults, PlayerPrefsBoosterStore legacy = null)
        {
            this.repository = repository;
            data = repository.Load();
            if (data != null)
            {
                PlayerSaveValidation.Validate(data);
                if (!data.levelProgressInitialized)
                {
                    var upgraded = data.Clone();
                    upgraded.completedLevelIds = upgraded.rewardedLevelIds.Distinct(StringComparer.Ordinal).ToArray();
                    upgraded.levelProgressInitialized = true;
                    upgraded.revision = checked(upgraded.revision + 1);
                    PlayerSaveValidation.Validate(upgraded);
                    repository.Save(upgraded);
                    data = upgraded;
                }
                return;
            }
            var amounts = (legacy ?? new PlayerPrefsBoosterStore()).Read(defaults);
            data = new PlayerSaveData { coins = Math.Max(0, startingCoins), legacyBoostersImported = true, levelProgressInitialized = true,
                boosters = amounts.Select(p => new BoosterAmount(p.Key, p.Value)).ToArray() };
            repository.Save(data);
        }
        public PlayerSaveData Snapshot() => data.Clone();
        public LivesSaveData LivesSnapshot() => data.lives?.Clone();
        public int GetBoosterCount(BoosterType type) => data.boosters.FirstOrDefault(b => b.Type == type).Amount;
        public bool HasReward(string id) => Array.IndexOf(data.rewardedLevelIds, id) >= 0;
        public bool TryCommit(long expectedRevision, Func<PlayerSaveData, bool> prepare, out string reason,
            Func<bool> guard = null, Action applyGameplay = null)
        {
            reason = null;
            if (committing || expectedRevision != Revision) { reason = "The transaction is no longer current."; return false; }
            committing = true;
            try
            {
                var next = data.Clone();
                if (!prepare(next)) { reason = "Transaction conditions were not met."; return false; }
                next.revision = checked(data.revision + 1);
                PlayerSaveValidation.Validate(next);
                if (guard != null && !guard()) { reason = "The game session changed."; return false; }
                repository.Save(next);
                data = next;
            }
            catch (Exception error) { reason = error.Message; return false; }
            finally { committing = false; }
            // The save is committed; a callback failure must not report a free/retryable transaction.
            try { applyGameplay?.Invoke(); }
            catch (Exception error) { Debug.LogWarning("Committed economy action: " + error.Message); }
            if (Changed != null) foreach (Action listener in Changed.GetInvocationList())
                try { listener(); } catch (Exception error) { Debug.LogWarning("Economy listener: " + error.Message); }
            return true;
        }
        public void SetBoosterCounts(IReadOnlyDictionary<BoosterType, int> amounts)
        {
            if (amounts == null) throw new ArgumentNullException(nameof(amounts));
            if (amounts.Count == 0) return;
            foreach (var pair in amounts)
                if (!Enum.IsDefined(typeof(BoosterType), pair.Key)) throw new ArgumentOutOfRangeException(nameof(amounts));
            if (!TryCommit(Revision, next => { foreach (var pair in amounts) SetBooster(next, pair.Key, Math.Max(0, pair.Value)); return true; }, out var reason))
                throw new InvalidOperationException(reason);
        }
        public static void SetBooster(PlayerSaveData next, BoosterType type, int amount)
        {
            for (var i = 0; i < next.boosters.Length; i++)
                if (next.boosters[i].Type == type) { next.boosters[i] = new BoosterAmount(type, amount); return; }
            throw new ArgumentOutOfRangeException(nameof(type));
        }
    }
}

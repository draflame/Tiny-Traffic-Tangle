using System;
using System.IO;
using System.Linq;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Persistence;
using UnityEditor;
using UnityEngine;

public static class WinRewardChecks
{
    private sealed class Repository : IPlayerSaveRepository
    {
        public PlayerSaveData Data; public bool Fail;
        public PlayerSaveData Load() => Data?.Clone();
        public void Save(PlayerSaveData data) { if (Fail) throw new IOException("Injected reward failure"); PlayerSaveValidation.Validate(data); Data = data.Clone(); }
    }
    public static object Run()
    {
        var defaults = ScriptableObject.CreateInstance<BoosterInventoryConfig>();
        var config = ScriptableObject.CreateInstance<LevelRewardConfig>();
        var level = ScriptableObject.CreateInstance<LevelData>();
        var serialized = new SerializedObject(level); serialized.FindProperty("levelId").stringValue = "replayed-level"; serialized.ApplyModifiedPropertiesWithoutUndo();
        var checks = 0; void Check(bool value, string error) { if (!value) throw new Exception(error); checks++; }
        try
        {
            var repo = new Repository(); var transactions = new EconomyTransactionService(repo, 0, defaults, new PlayerPrefsBoosterStore("ttt.test.win.reward."));
            var service = new LevelRewardService(transactions, config); var reward = config.GetCoins(LevelDifficulty.Normal);
            Check(service.TryClaim(level, "run-one", out var amount, out _) && amount == reward && transactions.Coins == reward, "First win failed");
            Check(service.TryClaim(level, "run-two", out amount, out _) && amount == reward && transactions.Coins == reward * 2, "Replay win did not reward again");
            Check(service.TryClaim(level, "run-two", out amount, out _) && amount == 0 && transactions.Coins == reward * 2, "Duplicate claim paid twice");
            var loaded = new EconomyTransactionService(repo, 999, defaults); service = new LevelRewardService(loaded, config);
            Check(service.TryClaim(level, "run-two", out amount, out _) && amount == 0 && loaded.Coins == reward * 2, "Reload lost reward receipt");
            var events = 0; loaded.Changed += () => events++; var revision = loaded.Revision; repo.Fail = true;
            Check(!service.TryClaim(level, "retry-run", out _, out _) && loaded.Coins == reward * 2 && loaded.Revision == revision
                && events == 0 && !loaded.Snapshot().rewardedRunIds.Contains("retry-run"), "Failed save changed balance/receipt");
            repo.Fail = false;
            Check(service.TryClaim(level, "retry-run", out amount, out _) && amount == reward && events == 1 && loaded.Coins == reward * 3, "Retry failed to grant exactly once");
            Check(service.TryClaim(level, "retry-run", out amount, out _) && amount == 0 && events == 1, "Retry duplicate granted again");
            Check(loaded.Snapshot().rewardedLevelIds.Length == 1 && loaded.Snapshot().completedLevelIds.Length == 1, "Replay duplicated completion IDs");
            Check(!service.TryClaim(level, " ", out _, out _), "Missing run identity accepted");
            var old = repo.Data.Clone(); old.rewardedRunIds = null;
            repo.Data = old; loaded = new EconomyTransactionService(repo, 0, defaults); service = new LevelRewardService(loaded, config);
            Check(service.TryClaim(level, "old-player-new-win", out amount, out _) && amount == reward, "Historical first-clear record blocked a new win");
            var valid = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ScriptableObjects/Levels/LevelCatalog.asset"); valid.TryGetLevel(0, out var playable);
            var session = new GameSession(playable); var clone = session.Clone(); var other = new GameSession(playable);
            Check(session.RewardRunId == clone.RewardRunId && other.RewardRunId != session.RewardRunId, "Booster clone/new game reward identity incorrect");
            var copy = loaded.Snapshot(); copy.rewardedRunIds[0] = "tampered";
            Check(loaded.Snapshot().rewardedRunIds[0] != "tampered", "Receipt snapshot was mutable");
            return new { passed = true, checks, everyWin = true, persistedDeduplication = true, retrySafe = true };
        }
        finally { foreach (var obj in new UnityEngine.Object[] { defaults, config, level }) UnityEngine.Object.DestroyImmediate(obj); }
    }
}

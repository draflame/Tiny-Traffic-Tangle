using System;
using System.IO;
using System.Linq;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Gameplay.Economy;
using TTT.Level;
using TTT.Persistence;
using UnityEditor;
using UnityEngine;

public static class LevelProgressChecks
{
    private sealed class Repository : IPlayerSaveRepository
    {
        public PlayerSaveData Data; public int Saves; public bool Fail;
        public PlayerSaveData Load() => Data?.Clone();
        public void Save(PlayerSaveData data)
        { if (Fail) throw new IOException("Injected progression save failure"); PlayerSaveValidation.Validate(data); Data = data.Clone(); Saves++; }
    }
    public static object Run()
    {
        var defaults = ScriptableObject.CreateInstance<BoosterInventoryConfig>();
        var rewardConfig = ScriptableObject.CreateInstance<LevelRewardConfig>();
        var a = CreateLevel("a"); var b = CreateLevel("b"); var c = CreateLevel("c");
        var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
        var repo = new Repository(); var checks = 0;
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/progress-" + Guid.NewGuid().ToString("N") + ".json"));
        var store = new PlayerPrefsBoosterStore("ttt.test.progress." + Guid.NewGuid().ToString("N") + ".");
        void Check(bool condition, string error) { if (!condition) throw new Exception(error); checks++; }
        try
        {
            var transactions = new EconomyTransactionService(repo, 10, defaults, store);
            var progress = new LevelProgressService(transactions);
            var reward = new LevelRewardService(transactions, rewardConfig);
            SetCatalog(catalog, a, b, c);
            Check(transactions.Snapshot().levelProgressInitialized && progress.CompletedIds.Length == 0, "Fresh progress not empty.");
            Check(progress.TryGetPlayLevel(catalog, out var index, out var all, out _) && index == 0 && !all, "Fresh Play not level one.");
            var events = 0; progress.Changed += () => events++;
            var before = repo.Saves;
            Check(reward.TryClaim(a, "first-run", out var coins, out _) && coins == rewardConfig.GetCoins(a.Difficulty)
                && progress.IsCompleted("a") && transactions.HasReward("a") && repo.Saves == before + 1 && events == 1,
                "Win reward and completion were not one persisted transaction.");
            Check(progress.TryGetPlayLevel(catalog, out index, out all, out _) && index == 1 && !all, "Play did not advance.");
            before = repo.Saves;
            Check(reward.TryClaim(a, "first-run", out coins, out _) && coins == 0 && repo.Saves == before, "Same run granted/saved twice.");
            var snapshot = progress.CompletedIds; snapshot[0] = "mutated";
            Check(progress.IsCompleted("a"), "Snapshot leaked mutable progress state.");
            repo.Fail = true; before = events; var balance = transactions.Coins;
            Check(!reward.TryClaim(b, "failed-run", out _, out _) && !progress.IsCompleted("b") && !transactions.HasReward("b")
                && transactions.Coins == balance && events == before, "Failed save changed completion or Coins.");
            repo.Fail = false;
            SetCatalog(catalog, b, a, c);
            Check(progress.TryGetPlayLevel(catalog, out index, out all, out _) && index == 0, "Catalog reorder treated index as identity.");
            SetCatalog(catalog, b, c);
            Check(progress.IsCompleted("a") && progress.TryGetPlayLevel(catalog, out index, out all, out _) && index == 0,
                "Removing catalog entry deleted its saved identity.");
            SetCatalog(catalog, a, b, c);
            Check(progress.TrySetCompleted("c", true, out _) && progress.TryGetPlayLevel(catalog, out index, out all, out _) && index == 1,
                "Out-of-order completion skipped a gap.");
            Check(progress.TrySetCompleted("b", true, out _) && progress.TryGetPlayLevel(catalog, out index, out all, out _) && index == 2 && all,
                "All-complete replay target incorrect.");
            Check(transactions.Coins == balance && !transactions.HasReward("b"), "Debug completion granted Coins/claims.");
            SetCatalog(catalog, a, b, c, CreateLevel("new-level"));
            catalog.TryGetLevel(3, out var newLevel);
            try { Check(progress.TryGetPlayLevel(catalog, out index, out all, out _) && index == 3 && !all, "New level not playable after catalog expansion."); }
            finally { UnityEngine.Object.DestroyImmediate(newLevel); }
            SetCatalog(catalog, a, b, c);
            Check(progress.TryReset(out _) && progress.CompletedIds.Length == 0 && transactions.HasReward("a") && transactions.Coins == balance,
                "Reset changed reward claims/Coins.");
            before = repo.Saves;
            Check(reward.TryClaim(a, "replay-run", out coins, out _) && coins == rewardConfig.GetCoins(a.Difficulty) && progress.IsCompleted("a") && repo.Saves == before + 1,
                "New winning run after reset did not grant reward and completion.");
            balance += coins;
            repo.Fail = true;
            Check(!progress.TryReset(out _) && progress.IsCompleted("a"), "Failed reset mutated progress."); repo.Fail = false;
            Check(progress.TrySetCompleted("a", false, out _) && !progress.IsCompleted("a") && transactions.HasReward("a"), "Mark incomplete changed rewards.");
            var reloaded = new LevelProgressService(new EconomyTransactionService(repo, 999, defaults, store));
            Check(reloaded.CompletedIds.Length == 0 && transactions.Coins == balance, "Reset did not persist across reload.");

            var old = repo.Data.Clone(); old.levelProgressInitialized = false; old.completedLevelIds = null;
            old.rewardedLevelIds = new[] { "a", "a", "retired-level" };
            var oldRepo = new Repository { Data = old };
            var migrated = new EconomyTransactionService(oldRepo, 999, defaults, store);
            Check(migrated.Snapshot().completedLevelIds.SequenceEqual(new[] { "a", "retired-level" }) && migrated.Coins == balance && oldRepo.Saves == 1,
                "Old reward claims did not migrate exactly once.");
            new EconomyTransactionService(oldRepo, 999, defaults, store);
            Check(oldRepo.Saves == 1, "Progress migration repeated.");
            oldRepo = new Repository { Data = old, Fail = true }; var threw = false;
            try { new EconomyTransactionService(oldRepo, 999, defaults, store); } catch (IOException) { threw = true; }
            Check(threw && !oldRepo.Data.levelProgressInitialized, "Failed migration overwrote old save.");

            var json = new JsonPlayerSaveRepository(path); json.Save(migrated.Snapshot());
            var disk = new LevelProgressService(new EconomyTransactionService(json, 0, defaults, store));
            Check(disk.IsCompleted("a") && disk.IsCompleted("retired-level"), "JSON roundtrip lost stable IDs.");
            SetCatalog(catalog, a, a); Check(!progress.TryGetPlayLevel(catalog, out _, out _, out _), "Duplicate catalog IDs accepted.");
            SetCatalog(catalog, a, null); Check(!progress.TryGetPlayLevel(catalog, out _, out _, out _), "Null catalog entry accepted.");
            SetCatalog(catalog); Check(!progress.TryGetPlayLevel(catalog, out _, out _, out _), "Empty catalog accepted.");
            Check(!progress.TrySetCompleted(" ", true, out _), "Empty completion ID accepted.");
            var invalid = transactions.Snapshot(); invalid.completedLevelIds = new[] { "a", "a" }; threw = false;
            try { PlayerSaveValidation.Validate(invalid); } catch (InvalidDataException) { threw = true; }
            Check(threw, "Duplicate completion IDs accepted in save.");
            var real = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ScriptableObjects/Levels/LevelCatalog.asset");
            Check(LevelProgressService.ValidateCatalog(real, out _), "Project catalog IDs are invalid.");
            return new { passed = true, checks, realCatalogLevels = real.Count, realPlayerSaveUntouched = true };
        }
        finally
        {
            foreach (var file in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(file)) File.Delete(file);
            foreach (var obj in new UnityEngine.Object[] { defaults, rewardConfig, a, b, c, catalog }) UnityEngine.Object.DestroyImmediate(obj);
        }
    }
    private static LevelData CreateLevel(string id)
    {
        var result = ScriptableObject.CreateInstance<LevelData>(); var serialized = new SerializedObject(result);
        serialized.FindProperty("levelId").stringValue = id; serialized.ApplyModifiedPropertiesWithoutUndo(); return result;
    }
    private static void SetCatalog(LevelCatalog catalog, params LevelData[] levels)
    {
        var serialized = new SerializedObject(catalog); var array = serialized.FindProperty("levels"); array.arraySize = levels.Length;
        for (var i = 0; i < levels.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}

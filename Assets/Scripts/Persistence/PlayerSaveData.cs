using System;
using TTT.Data.Boosters;
namespace TTT.Persistence
{
    [Serializable]
    public sealed class PlayerSaveData
    {
        public int schemaVersion = 1;
        public long revision;
        public int coins;
        public bool legacyBoostersImported;
        public LivesSaveData lives;
        public BoosterAmount[] boosters = Array.Empty<BoosterAmount>();
        public string[] rewardedLevelIds = Array.Empty<string>();
        public string[] rewardedRunIds = Array.Empty<string>();
        // Additive save extension: old saves migrate once from first-clear reward claims.
        public bool levelProgressInitialized;
        public string[] completedLevelIds = Array.Empty<string>();
        public string[] purchaseReceipts = Array.Empty<string>();
        public PlayerSaveData Clone() => new PlayerSaveData { schemaVersion = schemaVersion, revision = revision,
            coins = coins, legacyBoostersImported = legacyBoostersImported, lives = lives?.Clone(), boosters = (BoosterAmount[])boosters.Clone(),
            rewardedLevelIds = (string[])rewardedLevelIds.Clone(), purchaseReceipts = (string[])purchaseReceipts.Clone(),
            rewardedRunIds = rewardedRunIds == null ? Array.Empty<string>() : (string[])rewardedRunIds.Clone(),
            levelProgressInitialized = levelProgressInitialized, completedLevelIds = completedLevelIds == null ? Array.Empty<string>() : (string[])completedLevelIds.Clone() };
    }
}

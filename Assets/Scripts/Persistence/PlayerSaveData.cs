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
        public BoosterAmount[] boosters = Array.Empty<BoosterAmount>();
        public string[] rewardedLevelIds = Array.Empty<string>();
        public string[] purchaseReceipts = Array.Empty<string>();
        public PlayerSaveData Clone() => new PlayerSaveData { schemaVersion = schemaVersion, revision = revision,
            coins = coins, legacyBoostersImported = legacyBoostersImported, boosters = (BoosterAmount[])boosters.Clone(),
            rewardedLevelIds = (string[])rewardedLevelIds.Clone(), purchaseReceipts = (string[])purchaseReceipts.Clone() };
    }
}

using System;
using System.IO;
using System.Linq;
using TTT.Data.Boosters;
namespace TTT.Persistence
{
    public static class PlayerSaveValidation
    {
        public const int CurrentVersion = 2;
        private const long MaxUtcSeconds = 253402300799L;
        public static void Validate(PlayerSaveData data)
        {
            if (data == null || data.schemaVersion < 1 || data.schemaVersion > CurrentVersion) throw new InvalidDataException("Unsupported player save version.");
            if (data.schemaVersion >= 2 && (data.lives == null || !data.lives.initialized || data.lives.count < 0
                || data.lives.nextRecoveryUtc < 0 || data.lives.lastObservedUtc < 0 || data.lives.activeLastSeenUtc < 0 || data.lives.activeAttemptId == null
                || data.lives.nextRecoveryUtc > MaxUtcSeconds || data.lives.lastObservedUtc > MaxUtcSeconds || data.lives.activeLastSeenUtc > MaxUtcSeconds
                || data.lives.activeLastSeenUtc > data.lives.lastObservedUtc
                || (data.lives.activeAttemptStarted && string.IsNullOrEmpty(data.lives.activeAttemptId))))
                throw new InvalidDataException("Invalid lives save data.");
            if (data.coins < 0 || data.revision < 0 || data.boosters == null
                || data.boosters.Length != Enum.GetValues(typeof(BoosterType)).Length
                || data.boosters.Any(b => !Enum.IsDefined(typeof(BoosterType), b.Type) || b.Amount < 0)
                || data.boosters.Select(b => b.Type).Distinct().Count() != data.boosters.Length
                || data.rewardedLevelIds == null || data.purchaseReceipts == null
                || data.rewardedLevelIds.Any(string.IsNullOrWhiteSpace) || data.purchaseReceipts.Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("Invalid player save data.");
            if (data.levelProgressInitialized && (data.completedLevelIds == null
                || data.completedLevelIds.Any(string.IsNullOrWhiteSpace)
                || data.completedLevelIds.Distinct(StringComparer.Ordinal).Count() != data.completedLevelIds.Length))
                throw new InvalidDataException("Invalid level completion data.");
            if (data.rewardedRunIds != null && (data.rewardedRunIds.Any(string.IsNullOrWhiteSpace)
                || data.rewardedRunIds.Distinct(StringComparer.Ordinal).Count() != data.rewardedRunIds.Length))
                throw new InvalidDataException("Invalid win reward receipts.");
        }
    }
}

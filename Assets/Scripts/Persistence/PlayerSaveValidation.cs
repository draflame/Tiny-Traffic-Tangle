using System;
using System.IO;
using System.Linq;
using TTT.Data.Boosters;
namespace TTT.Persistence
{
    public static class PlayerSaveValidation
    {
        public static void Validate(PlayerSaveData data)
        {
            if (data == null || data.schemaVersion != 1) throw new InvalidDataException("Unsupported player save version.");
            if (data.coins < 0 || data.revision < 0 || data.boosters == null
                || data.boosters.Length != Enum.GetValues(typeof(BoosterType)).Length
                || data.boosters.Any(b => !Enum.IsDefined(typeof(BoosterType), b.Type) || b.Amount < 0)
                || data.boosters.Select(b => b.Type).Distinct().Count() != data.boosters.Length
                || data.rewardedLevelIds == null || data.purchaseReceipts == null
                || data.rewardedLevelIds.Any(string.IsNullOrWhiteSpace) || data.purchaseReceipts.Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("Invalid player save data.");
        }
    }
}

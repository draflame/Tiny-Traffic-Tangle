using System;
using System.Linq;
using TTT.Data;
using TTT.Data.Economy;
namespace TTT.Gameplay.Economy
{
    public sealed class LevelRewardService
    {
        private readonly EconomyTransactionService transactions;
        private readonly LevelRewardConfig config;
        public LevelRewardService(EconomyTransactionService transactions, LevelRewardConfig config)
        { this.transactions = transactions; this.config = config; }
        public bool TryClaim(LevelData level, out int amount, out string reason)
        {
            amount = 0; reason = null;
            if (level == null || config == null || string.IsNullOrWhiteSpace(level.LevelId)) { reason = "Level reward is not configured."; return false; }
            var alreadyRewarded = transactions.HasReward(level.LevelId);
            if (alreadyRewarded && Array.IndexOf(transactions.Snapshot().completedLevelIds, level.LevelId) >= 0) return true;
            var reward = alreadyRewarded ? 0 : config.GetCoins(level.Difficulty);
            if (reward < 0 || (long)transactions.Coins + reward > int.MaxValue) { reason = "Coin balance limit reached."; return false; }
            if (!transactions.TryCommit(transactions.Revision, next => {
                next.coins = checked(next.coins + reward);
                if (!alreadyRewarded) next.rewardedLevelIds = next.rewardedLevelIds.Concat(new[] { level.LevelId }).ToArray();
                if (Array.IndexOf(next.completedLevelIds, level.LevelId) < 0)
                    next.completedLevelIds = next.completedLevelIds.Concat(new[] { level.LevelId }).ToArray();
                return true;
            }, out reason)) return false;
            amount = reward; return true;
        }
    }
}

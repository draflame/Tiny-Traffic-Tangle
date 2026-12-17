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
            if (transactions.HasReward(level.LevelId)) return true;
            var reward = config.GetCoins(level.Difficulty);
            if (reward < 0 || (long)transactions.Coins + reward > int.MaxValue) { reason = "Coin balance limit reached."; return false; }
            if (!transactions.TryCommit(transactions.Revision, next => {
                if (Array.IndexOf(next.rewardedLevelIds, level.LevelId) >= 0) return false;
                next.coins = checked(next.coins + reward);
                next.rewardedLevelIds = next.rewardedLevelIds.Concat(new[] { level.LevelId }).ToArray(); return true;
            }, out reason)) return false;
            amount = reward; return true;
        }
    }
}

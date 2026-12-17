using System;
namespace TTT.Gameplay.Economy
{
    public sealed class WalletService
    {
        private readonly EconomyTransactionService transactions;
        public WalletService(EconomyTransactionService transactions) { this.transactions = transactions; }
        public int Balance => transactions.Coins;
        public bool CanAfford(int amount) => amount >= 0 && Balance >= amount;
        public void SetBalance(int amount)
        {
            if (!transactions.TryCommit(transactions.Revision, next => { next.coins = Math.Max(0, amount); return true; }, out var reason))
                throw new InvalidOperationException(reason);
        }
    }
}

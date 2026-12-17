using System;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Data.Economy;
namespace TTT.Gameplay.Economy
{
    public sealed class ShopService
    {
        private readonly EconomyTransactionService transactions;
        private readonly ShopCatalog catalog;
        public ShopService(EconomyTransactionService transactions, ShopCatalog catalog) { this.transactions = transactions; this.catalog = catalog; }
        public bool CanPurchase(ShopOfferDefinition offer)
        {
            return offer != null && !string.IsNullOrWhiteSpace(offer.OfferId) && offer.Price > 0 && offer.Items.Count > 0
                && offer.Items.All(i => Enum.IsDefined(typeof(BoosterType), i.Type) && i.Amount > 0)
                && offer.Items.GroupBy(i => i.Type).All(g => (long)transactions.GetBoosterCount(g.Key) + g.Sum(i => (long)i.Amount) <= int.MaxValue)
                && transactions.Coins >= offer.Price;
        }
        public bool TryPurchase(string offerId, string requestId, out string reason)
        {
            reason = null; var offer = catalog != null ? catalog.Find(offerId) : null;
            if (!CanPurchase(offer)) { reason = "Offer unavailable or not enough Coins."; return false; }
            if (string.IsNullOrWhiteSpace(requestId)) { reason = "Missing purchase request."; return false; }
            return transactions.TryCommit(transactions.Revision, next => {
                if (Array.IndexOf(next.purchaseReceipts, requestId) >= 0) return false;
                next.coins -= offer.Price;
                foreach (var group in offer.Items.GroupBy(i => i.Type))
                {
                    var current = next.boosters.Single(b => b.Type == group.Key).Amount;
                    EconomyTransactionService.SetBooster(next, group.Key, checked(current + (int)group.Sum(i => (long)i.Amount)));
                }
                next.purchaseReceipts = next.purchaseReceipts.Concat(new[] { requestId }).ToArray(); return true;
            }, out reason);
        }
    }
}

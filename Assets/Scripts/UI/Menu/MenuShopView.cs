using System;
using TMPro;
using TTT.Data.Economy;
using TTT.Gameplay.Economy;
using TTT.UI.Animation;
using UnityEngine;
namespace TTT.UI.Menu
{
    public sealed class MenuShopView : MonoBehaviour
    {
        [SerializeField] private ShopCatalog catalog;
        [SerializeField] private UnityEngine.UI.Button openButton, closeButton;
        [SerializeField] private UIPanelTween popup;
        [SerializeField] private TMP_Text balanceText, messageText;
        [SerializeField] private TTT.UI.Economy.ShopOfferButtonView[] offers;
        private EconomyTransactionService transactions;
        private ShopService shop;
        private string requestId;
        private bool purchasing;
        private void OnEnable()
        {
            transactions = EconomyHost.Instance?.Transactions;
            if (transactions == null) return;
            shop = new ShopService(transactions, catalog); transactions.Changed += Refresh;
            openButton.onClick.AddListener(Open); closeButton.onClick.AddListener(Close);
            foreach (var offer in offers) offer.Requested += Purchase;
            Refresh();
        }
        private void OnDisable()
        {
            if (transactions != null) transactions.Changed -= Refresh;
            openButton.onClick.RemoveListener(Open); closeButton.onClick.RemoveListener(Close);
            foreach (var offer in offers) offer.Requested -= Purchase;
            if (popup != null) popup.HideInstant();
        }
        public void Open() { if (popup.IsOpen) return; requestId = Guid.NewGuid().ToString("N"); messageText.text = ""; popup.Open(); Refresh(); }
        public void Close() => popup.Close();
        private void Purchase(string id)
        {
            if (purchasing || popup.State != UIPanelState.Shown) return;
            purchasing = true;
            try
            {
                if (shop.TryPurchase(id, requestId, out var reason)) { requestId = Guid.NewGuid().ToString("N"); messageText.text = "Purchased!"; }
                else messageText.text = reason;
            }
            finally { purchasing = false; Refresh(); }
        }
        private void Refresh()
        {
            if (transactions == null) return;
            balanceText.text = transactions.Coins + " COINS";
            foreach (var row in offers)
            {
                var offer = catalog.Find(row.OfferId);
                row.Render(offer != null ? offer.DisplayName + "  /  " + offer.Price + " Coins" : "Unavailable", !purchasing && shop.CanPurchase(offer));
            }
        }
    }
}

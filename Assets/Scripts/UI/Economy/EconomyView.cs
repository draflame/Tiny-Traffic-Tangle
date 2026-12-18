using System;
using TMPro;
using TTT.Data.Economy;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using UnityEngine;
using TTT.UI.Animation;
namespace TTT.UI.Economy
{
    [DisallowMultipleComponent]
    public sealed class EconomyView : MonoBehaviour
    {
        [SerializeField] private BoardInteractionController board;
        [SerializeField] private ReviveController revive;
        [SerializeField] private LevelRewardController rewards;
        [SerializeField] private ShopCatalog shopCatalog;
        [SerializeField] private UnityEngine.UI.Button openShopButton, closeShopButton, reviveButton, retryRewardButton;
        [SerializeField] private UnityEngine.UI.Button nextLevelButton, replayButton;
        [SerializeField] private GameObject shopRoot, lostActions, wonActions;
        [SerializeField] private UIPanelTween shopPopup;
        [SerializeField] private TMP_Text reviveText, rewardText, messageText, shopBalanceText;
        [SerializeField] private TMP_Text reviveHintText;
        [SerializeField] private TTT.UI.LevelResultView resultView;
        [SerializeField] private ShopOfferButtonView[] offers = Array.Empty<ShopOfferButtonView>();
        private EconomyTransactionService transactions;
        private ShopService shop;
        private string purchaseRequest;
        private bool purchasing;
        private void OnEnable()
        {
            transactions = EconomyHost.Instance?.Transactions;
            if (transactions == null) return;
            shop = new ShopService(transactions, shopCatalog);
            transactions.Changed += Refresh; board.StateChanged += Refresh; revive.Changed += Refresh; rewards.Changed += Refresh;
            openShopButton.onClick.AddListener(OpenShop); closeShopButton.onClick.AddListener(CloseShop);
            reviveButton.onClick.AddListener(Revive); retryRewardButton.onClick.AddListener(RetryReward);
            foreach (var offer in offers) offer.Requested += Purchase;
            Refresh();
        }
        private void Start() => Refresh();
        private void OnDisable()
        {
            if (transactions != null) transactions.Changed -= Refresh;
            if (board != null) board.StateChanged -= Refresh;
            if (revive != null) revive.Changed -= Refresh;
            if (rewards != null) rewards.Changed -= Refresh;
            if (openShopButton != null) openShopButton.onClick.RemoveListener(OpenShop);
            if (closeShopButton != null) closeShopButton.onClick.RemoveListener(CloseShop);
            if (reviveButton != null) reviveButton.onClick.RemoveListener(Revive);
            if (retryRewardButton != null) retryRewardButton.onClick.RemoveListener(RetryReward);
            foreach (var offer in offers) if (offer != null) offer.Requested -= Purchase;
            if (shopPopup != null) shopPopup.HideInstant(); else if (shopRoot != null) shopRoot.SetActive(false);
        }
        public void OpenShop()
        {
            if (board.InputLocked || board.RunState == BoardInteractionState.Resolving || board.RunState == BoardInteractionState.Won) return;
            if (shopPopup != null && shopPopup.IsOpen) return;
            purchaseRequest = Guid.NewGuid().ToString("N"); messageText.text = "";
            if (shopPopup != null) shopPopup.Open(); else shopRoot.SetActive(true); Refresh();
        }
        public void CloseShop() { if (shopPopup != null) shopPopup.Close(); else shopRoot.SetActive(false); }
        private void Purchase(string id)
        {
            if (purchasing || !shopRoot.activeSelf || (shopPopup != null && shopPopup.State != UIPanelState.Shown)) return;
            purchasing = true;
            try
            {
                if (shop.TryPurchase(id, purchaseRequest, out var reason)) CloseShop();
                else messageText.text = reason;
            }
            finally { purchasing = false; Refresh(); }
        }
        private void Revive() { revive.TryRevive(); Refresh(); }
        private void RetryReward() { rewards.TryClaim(); Refresh(); }
        public void Refresh()
        {
            if (transactions == null || board == null) return;
            var phase = board.RunState;
            openShopButton.interactable = !board.InputLocked && phase != BoardInteractionState.Resolving && phase != BoardInteractionState.Won;
            if (!openShopButton.interactable && shopRoot.activeSelf) CloseShop();
            lostActions.SetActive(phase == BoardInteractionState.Lost);
            wonActions.SetActive(phase == BoardInteractionState.Won);
            reviveButton.interactable = revive.CanRevive(out var reviveReason);
            reviveText.text = "REVIVE  " + revive.Price + " COINS";
            var reviveHint = !string.IsNullOrEmpty(revive.Message) ? revive.Message : reviveReason ?? "Return " + revive.ReturnCount + " cars to the board";
            if (reviveHintText != null) reviveHintText.text = reviveHint;
            else reviveText.text += "\n" + reviveHint;
            rewardText.text = rewards.RewardSettled
                ? rewards.RewardAmount > 0 ? "+" + rewards.RewardAmount + " Coins!" : "Reward saved."
                : "Could not save the reward. Please retry.";
            if (resultView != null) resultView.SetProgressionAllowed(phase != BoardInteractionState.Won || rewards.RewardSettled);
            else
            {
                if (nextLevelButton != null) nextLevelButton.interactable = phase != BoardInteractionState.Won || rewards.RewardSettled;
                if (replayButton != null) replayButton.interactable = phase != BoardInteractionState.Won || rewards.RewardSettled;
            }
            retryRewardButton.gameObject.SetActive(phase == BoardInteractionState.Won && !rewards.RewardSettled);
            shopBalanceText.text = transactions.Coins + " Coins";
            foreach (var row in offers)
            {
                var offer = shopCatalog.Find(row.OfferId);
                row.Render(offer != null ? offer.DisplayName + "  -  " + offer.Price + " Coins" : "Unavailable", !purchasing && shop.CanPurchase(offer));
            }
        }
    }
}

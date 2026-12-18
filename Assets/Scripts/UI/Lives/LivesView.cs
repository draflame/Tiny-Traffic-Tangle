using System;
using TMPro;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.UI.Animation;
using UnityEngine;
namespace TTT.UI.Lives
{
    public sealed class LivesView : MonoBehaviour
    {
        [SerializeField] private BoardInteractionController board;
        [SerializeField] private LivesGameController controller;
        [SerializeField] private TMP_Text hudText, titleText, timerText, detailText, priceText;
        [SerializeField] private UnityEngine.UI.Button openButton, closeButton, refillButton, retryButton;
        [SerializeField] private GameObject popup;
        [SerializeField] private UIPanelTween popupTween;
        [SerializeField] private UIPunchTween feedback;
        private EconomyTransactionService transactions;
        private LivesService lives;
        private double nextRefresh;
        private int? displayed;
        private bool buying, forced;
        private string message = "";
        private void OnEnable()
        {
            transactions = EconomyHost.Instance?.Transactions; lives = EconomyHost.Instance?.Lives;
            if (lives == null) return;
            lives.Changed += Refresh;
            if (board != null) board.StateChanged += Refresh;
            if (controller != null) controller.Changed += Refresh;
            openButton.onClick.AddListener(Open); closeButton.onClick.AddListener(Close);
            refillButton.onClick.AddListener(Refill); retryButton.onClick.AddListener(Retry);
        }
        private void Start() => Refresh();
        private void OnDisable()
        {
            if (lives != null) lives.Changed -= Refresh;
            if (board != null) board.StateChanged -= Refresh;
            if (controller != null) controller.Changed -= Refresh;
            if (openButton != null) openButton.onClick.RemoveListener(Open);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (refillButton != null) refillButton.onClick.RemoveListener(Refill);
            if (retryButton != null) retryButton.onClick.RemoveListener(Retry);
            if (popupTween != null) popupTween.HideInstant(); else if (popup != null) popup.SetActive(false);
            displayed = null;
        }
        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartupAsDouble + .25; Refresh();
        }
        private static string Duration(long seconds) => (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        private void ShowPopup() { if (popupTween != null) popupTween.Open(); else popup.SetActive(true); }
        private void HidePopup() { if (popupTween != null) popupTween.Close(); else popup.SetActive(false); }
        public void Open() { message = ""; ShowPopup(); Refresh(); }
        public void Close() { if (board == null || !board.InputLocked) HidePopup(); }
        private void Retry() { controller?.Retry(); Refresh(); }
        public void Refill()
        {
            if (buying || !popup.activeSelf) return;
            buying = true;
            try
            {
                if (lives.TryRefill(out var reason)) { message = "Lives refilled!"; controller?.Retry(); HidePopup(); }
                else message = reason;
            }
            finally { buying = false; Refresh(); }
        }
        public void Refresh()
        {
            if (lives == null || transactions == null) return;
            var count = lives.Current; var time = lives.IsFull ? "FULL" : Duration(lives.SecondsUntilNext);
            hudText.text = lives.IsFull ? "Full" : count + "/" + lives.MaxLives;
            if (displayed.HasValue && displayed.Value != count) feedback?.Play(); displayed = count;
            var blocked = board != null && board.InputLocked;
            if (blocked) { forced = true; ShowPopup(); }
            else if (forced) { forced = false; HidePopup(); }
            titleText.text = blocked ? count == 0 ? "NO LIVES" : "LIVES" : "LIVES";
            timerText.text = lives.IsFull ? "Your lives are full." : "Next life in " + time;
            detailText.text = !string.IsNullOrEmpty(message) ? message : blocked && controller != null && !string.IsNullOrEmpty(controller.Message)
                ? controller.Message : "One life every " + lives.RecoverySeconds / 60 + " minutes.\nA played attempt costs one life only when you leave or restart. Winning keeps your lives.";
            priceText.text = "REFILL TO " + lives.MaxLives + " - " + lives.RefillPrice + " Coins\nYou have " + transactions.Coins + " Coins";
            refillButton.interactable = !buying && !lives.IsFull && transactions.Coins >= lives.RefillPrice;
            closeButton.gameObject.SetActive(!blocked);
            retryButton.gameObject.SetActive(blocked && count > 0);
        }
    }
}

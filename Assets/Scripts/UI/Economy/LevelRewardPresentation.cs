using TTT.Gameplay;
using TTT.Gameplay.Economy;
using UnityEngine;

namespace TTT.UI.Economy
{
    [DisallowMultipleComponent]
    public sealed class LevelRewardPresentation : MonoBehaviour
    {
        [SerializeField] private LevelRewardController rewards;
        [SerializeField] private BoardInteractionController board;
        [SerializeField] private CoinsView coins;
        [SerializeField] private CoinFlightView flight;
        private bool pending;
        private void OnEnable()
        {
            if (rewards != null) { rewards.ClaimStarting += Begin; rewards.RewardGranted += Play; rewards.ClaimFailed += Cancel; }
            if (board != null) board.SessionReset += Cancel;
            if (flight != null) flight.Interrupted += Finish;
        }
        private void Begin(int amount)
        {
            Cancel();
            if (amount <= 0 || coins == null || flight == null || !coins.isActiveAndEnabled || !flight.isActiveAndEnabled) return;
            pending = true; coins.BeginRewardPresentation(amount);
        }
        private void Play(int amount)
        {
            if (!pending || amount <= 0 || flight == null || !flight.Play(amount, coins.SetRewardDelivered, Finish)) Cancel();
        }
        private void Finish() { pending = false; if (coins != null) coins.FinishRewardPresentation(); }
        public void Cancel() { if (flight != null) flight.Stop(); if (pending) Finish(); }
        private void OnDisable()
        {
            if (rewards != null) { rewards.ClaimStarting -= Begin; rewards.RewardGranted -= Play; rewards.ClaimFailed -= Cancel; }
            if (board != null) board.SessionReset -= Cancel;
            if (flight != null) flight.Interrupted -= Finish;
            Cancel();
        }
    }
}

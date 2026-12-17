using System;
using TTT.Data.Economy;
using TTT.Level;
using UnityEngine;
namespace TTT.Gameplay.Economy
{
    [DisallowMultipleComponent]
    public sealed class LevelRewardController : MonoBehaviour
    {
        [Header("Config"), SerializeField] private LevelRewardConfig config;
        [Header("Dependencies"), SerializeField] private BoardInteractionController board;
        private GameSession observed;
        public bool RewardSettled { get; private set; }
        public int RewardAmount { get; private set; }
        public string Message { get; private set; } = "";
        public event Action Changed;
        public event Action<int> ClaimStarting;
        public event Action<int> RewardGranted;
        public event Action ClaimFailed;
        private bool claiming;
        private void OnEnable() { if (board != null) board.StateChanged += Refresh; }
        private void Start() => Refresh();
        private void OnDisable() { if (board != null) board.StateChanged -= Refresh; }
        private void Refresh()
        {
            if (observed != board.Session)
            { observed = board.Session; RewardSettled = false; RewardAmount = 0; Message = ""; }
            if (board.RunState == BoardInteractionState.Won && !RewardSettled) TryClaim();
            else Notify(Changed);
        }
        public void TryClaim()
        {
            if (board.RunState != BoardInteractionState.Won || RewardSettled || claiming || EconomyHost.Instance == null) return;
            claiming = true;
            var source = board.Session;
            try
            {
                Notify(ClaimStarting, config != null ? config.GetCoins(board.Setup.Level.Difficulty) : 0);
                var service = new LevelRewardService(EconomyHost.Instance.Transactions, config);
                var settled = service.TryClaim(board.Setup.Level, source.RewardRunId, out var amount, out var reason);
                if (board.Session != source) { Notify(ClaimFailed); return; }
                RewardSettled = settled;
                RewardAmount = amount; Message = reason ?? ""; Notify(Changed);
                if (settled) Notify(RewardGranted, amount); else Notify(ClaimFailed);
            }
            finally { claiming = false; }
        }
        private static void Notify(Action<int> callbacks, int amount)
        {
            if (callbacks == null) return;
            foreach (Action<int> callback in callbacks.GetInvocationList())
                try { callback(amount); } catch (Exception error) { Debug.LogWarning("Reward presentation: " + error.Message); }
        }
        private static void Notify(Action callbacks)
        {
            if (callbacks == null) return;
            foreach (Action callback in callbacks.GetInvocationList())
                try { callback(); } catch (Exception error) { Debug.LogWarning("Reward presentation: " + error.Message); }
        }
    }
}

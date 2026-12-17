using System;
using TTT.Data.Economy;
using TTT.Level;
using UnityEngine;
namespace TTT.Gameplay.Economy
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoardInteractionController))]
    public sealed class LevelRewardController : MonoBehaviour
    {
        [SerializeField] private LevelRewardConfig config;
        private BoardInteractionController board;
        private GameSession observed;
        public bool RewardSettled { get; private set; }
        public int RewardAmount { get; private set; }
        public string Message { get; private set; } = "";
        public event Action Changed;
        private void OnEnable() { board = GetComponent<BoardInteractionController>(); board.StateChanged += Refresh; }
        private void Start() => Refresh();
        private void OnDisable() { if (board != null) board.StateChanged -= Refresh; }
        private void Refresh()
        {
            if (observed != board.Session)
            { observed = board.Session; RewardSettled = false; RewardAmount = 0; Message = ""; }
            if (board.RunState == BoardInteractionState.Won && !RewardSettled) TryClaim();
            else Changed?.Invoke();
        }
        public void TryClaim()
        {
            if (board.RunState != BoardInteractionState.Won || RewardSettled || EconomyHost.Instance == null) return;
            var source = board.Session;
            var service = new LevelRewardService(EconomyHost.Instance.Transactions, config);
            var settled = service.TryClaim(GetComponent<LevelSetup>().Level, out var amount, out var reason);
            if (board.Session != source) return;
            RewardSettled = settled;
            RewardAmount = amount; Message = reason ?? ""; Changed?.Invoke();
        }
    }
}

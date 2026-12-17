using System;
using System.Collections;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Gameplay.Boosters;
using TTT.Presentation.Boosters;
using UnityEngine;
namespace TTT.Gameplay.Economy
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoardInteractionController), typeof(CarReturnAnimator))]
    public sealed class ReviveController : MonoBehaviour
    {
        [SerializeField] private ReviveConfig config;
        private BoardInteractionController board;
        private CarReturnAnimator animator;
        private GameSession observed, operation;
        public int UsesThisAttempt { get; private set; }
        public int Price => config != null ? config.GetPrice(UsesThisAttempt) : 0;
        public int ReturnCount => config != null ? config.ReturnCount : 0;
        public string Message { get; private set; } = "";
        public event Action Changed;
        private void OnEnable()
        {
            board = GetComponent<BoardInteractionController>(); animator = GetComponent<CarReturnAnimator>();
            board.SessionReset += ResetOperation; board.StateChanged += Refresh;
        }
        private void OnDisable()
        {
            var source = operation;
            if (board != null) { board.SessionReset -= ResetOperation; board.StateChanged -= Refresh; }
            ResetOperation();
            if (source != null && board != null && board.isActiveAndEnabled && board.Session == source)
            { board.RebuildViewsFromSession(); board.CompleteBooster(source); }
        }
        private void Refresh()
        {
            if (observed != board.Session) { observed = board.Session; UsesThisAttempt = 0; Message = ""; }
            Changed?.Invoke();
        }
        private void ResetOperation()
        {
            StopAllCoroutines();
            if (operation != null) animator.Cancel();
            operation = null; observed = null; UsesThisAttempt = 0; Message = "";
        }
        public bool CanRevive(out string reason)
        {
            reason = null;
            if (!isActiveAndEnabled || config == null || EconomyHost.Instance?.Transactions == null || board.Session == null)
                reason = "Revive is not configured.";
            else if (board.ActionsBlocked || board.RunState != BoardInteractionState.Lost) reason = "Revive is available when the queue is full.";
            else if (config.MaxUsesPerAttempt > 0 && UsesThisAttempt >= config.MaxUsesPerAttempt) reason = "Revive limit reached.";
            else if (Price <= 0 || EconomyHost.Instance.Transactions.Coins < Price) reason = "Not enough Coins.";
            else if (board.Session.History.ReturnOrder.Length < Mathf.Min(config.ReturnCount, board.Queue.Count)) reason = "Return history is incomplete.";
            return reason == null;
        }
        public bool TryRevive()
        {
            if (!CanRevive(out var reason)) { Message = reason; Changed?.Invoke(); return false; }
            var source = board.Session;
            var records = source.History.ReturnOrder.Take(Mathf.Min(config.ReturnCount, board.Queue.Count)).ToArray();
            if (!ReturnBoosterPlanner.TryPlan(BoosterType.SuperUndo, source, records, out var plan, out reason))
            { Message = reason; Changed?.Invoke(); return false; }
            var economy = EconomyHost.Instance.Transactions; var revision = economy.Revision; var price = Price;
            if (!board.TryBeginBooster(source, plan.Revision)) return false;
            operation = source;
            if (!economy.TryCommit(revision, next => { if (next.coins < price) return false; next.coins -= price; return true; }, out reason,
                () => board.Session == source && source.Revision == plan.Revision && source.Phase == BoardInteractionState.Resolving,
                () => { source.Commit(plan); UsesThisAttempt++; }))
            {
                operation = null; board.CompleteBooster(source); Message = reason; Changed?.Invoke(); return false;
            }
            if (board.Session != source) { operation = null; return true; }
            Message = ""; Changed?.Invoke();
            StartCoroutine(RoutineGuard.Run(Play(plan), error => Recover(source, error)));
            return true;
        }
        private IEnumerator Play(BoosterActionPlan plan)
        {
            yield return animator.Play(plan, board);
            operation = null; Message = "";
            if (board.Session == plan.Source) board.CompleteBooster(plan.Source);
            Changed?.Invoke();
        }
        private void Recover(GameSession source, Exception error)
        {
            animator.Cancel(); operation = null;
            if (board.Session == source) { board.RebuildViewsFromSession(); board.CompleteBooster(source); }
            Message = "Revive completed; visuals were restored."; Debug.LogWarning(error.Message, this); Changed?.Invoke();
        }
    }
}

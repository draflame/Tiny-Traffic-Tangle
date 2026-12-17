using System;
using TTT.Gameplay.Economy;
using UnityEngine;
namespace TTT.Gameplay.Lives
{
    [DisallowMultipleComponent]
    public sealed class LivesGameController : MonoBehaviour
    {
        [SerializeField] private BoardInteractionController board;
        public BoardInteractionController Board => board;
        private LivesService lives;
        private GameSession observed;
        private string attemptId = "", pendingClose = "";
        private bool pendingWon, busy, closing, actionSaveFailed;
        public string Message { get; private set; } = "";
        public event Action Changed;
        private void OnEnable()
        {
            closing = false;
            if (board == null) return;
            lives = EconomyHost.Instance?.Lives;
            board.SessionReset += CloseCurrent; board.StateChanged += Refresh; board.RunStateChanged += OnPhase;
            board.PlayerActionRequested += Authorize;
            if (lives != null) lives.Changed += Refresh;
        }
        private void Start() => Refresh();
        private void OnDisable()
        {
            closing = true;
            if (board != null) { board.SessionReset -= CloseCurrent; board.StateChanged -= Refresh; board.RunStateChanged -= OnPhase; board.PlayerActionRequested -= Authorize; }
            if (lives != null) lives.Changed -= Refresh;
            CloseCurrent();
        }
        private void OnApplicationQuit() { closing = true; CloseCurrent(); }
        private void OnPhase(BoardInteractionState phase) { if (phase == BoardInteractionState.Won) Refresh(); }
        private bool Authorize()
        {
            Refresh();
            if (board.InputLocked || lives == null || string.IsNullOrEmpty(attemptId)) return false;
            var source = board.Session;
            if (!lives.TryMarkStarted(attemptId, out var reason))
            { actionSaveFailed = true; Message = reason; board.SetInputLocked(true); Changed?.Invoke(); return false; }
            return board.Session == source && !board.InputLocked;
        }
        public void Retry() { actionSaveFailed = false; Refresh(); }
        public bool TryLeave(out string reason)
        {
            CloseCurrent();
            if (!string.IsNullOrEmpty(pendingClose)) { reason = Message; return false; }
            closing = true; reason = null; return true;
        }
        public void ResumeAfterFailedLeave() { closing = false; Refresh(); }
        private void Refresh()
        {
            if (busy || closing || board == null) return;
            busy = true;
            try
            {
                lives = lives ?? EconomyHost.Instance?.Lives;
                if (lives == null) { Message = "Lives are not configured."; board.SetInputLocked(true); return; }
                if (actionSaveFailed) { board.SetInputLocked(true); return; }
                if (!FinishPending()) { board.SetInputLocked(true); return; }
                if (board.Session == null) return;
                if (observed != board.Session) { observed = board.Session; attemptId = ""; }
                if (board.RunState == BoardInteractionState.Won)
                {
                    if (!string.IsNullOrEmpty(attemptId))
                    {
                        if (!lives.TryFinishAttempt(attemptId, true, out var error)) { Message = error; return; }
                        attemptId = "";
                    }
                    Message = ""; board.SetInputLocked(false); return;
                }
                if (!lives.IsAttemptActive(attemptId))
                {
                    var id = Guid.NewGuid().ToString("N");
                    if (!lives.TryOpenAttempt(id, out var reason)) { attemptId = ""; Message = reason; board.SetInputLocked(true); return; }
                    attemptId = id;
                    if (board.Session.Revision > 0 && !lives.TryMarkStarted(attemptId, out reason))
                    { Message = reason; board.SetInputLocked(true); return; }
                }
                Message = ""; board.SetInputLocked(false);
            }
            finally { busy = false; Changed?.Invoke(); }
        }
        private bool FinishPending()
        {
            if (string.IsNullOrEmpty(pendingClose)) return true;
            string reason = null;
            if (lives == null || !lives.TryFinishAttempt(pendingClose, pendingWon, out reason))
            { Message = lives == null ? "Lives are not configured." : reason; return false; }
            pendingClose = ""; return true;
        }
        private void CloseCurrent()
        {
            var wasBusy = busy; busy = true;
            try
            {
                if (!string.IsNullOrEmpty(attemptId))
                { pendingClose = attemptId; pendingWon = observed?.Phase == BoardInteractionState.Won; }
                attemptId = ""; observed = null; actionSaveFailed = false;
                FinishPending();
            }
            finally { busy = wasBusy; }
        }
    }
}

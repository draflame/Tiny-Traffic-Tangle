using System;
using TTT.Data.Lives;
using TTT.Gameplay.Economy;
using TTT.Persistence;
namespace TTT.Gameplay.Lives
{
    public sealed class LivesService
    {
        private readonly EconomyTransactionService transactions;
        private readonly LivesConfig config;
        private readonly IUtcClock clock;
        public event Action Changed { add => transactions.Changed += value; remove => transactions.Changed -= value; }
        public int MaxLives => config.MaxLives;
        public int RefillPrice => config.FullRefillPrice;
        public long RecoverySeconds => config.RecoverySeconds;
        public int Current => Math.Min(MaxLives, transactions.LivesSnapshot()?.count ?? MaxLives);
        public bool IsFull => Current >= MaxLives;
        private long Now(LivesSaveData state) => Math.Max(Math.Max(0, clock.UtcNowSeconds), state?.lastObservedUtc ?? 0);
        public long SecondsUntilNext
        {
            get { var state = transactions.LivesSnapshot(); return IsFull ? 0 : Math.Max(0, (state?.nextRecoveryUtc ?? 0) - Now(state)); }
        }
        public LivesService(EconomyTransactionService transactions, LivesConfig config, IUtcClock clock)
        { this.transactions = transactions; this.config = config ?? throw new ArgumentNullException(nameof(config)); this.clock = clock ?? throw new ArgumentNullException(nameof(clock)); }
        public bool EnsureInitialized(out string reason)
        {
            var snapshot = transactions.Snapshot();
            if (snapshot.schemaVersion >= 2) { reason = null; return true; }
            var now = Now(null);
            return transactions.TryCommit(transactions.Revision, next => {
                next.schemaVersion = PlayerSaveValidation.CurrentVersion;
                next.lives = new LivesSaveData { initialized = true, count = MaxLives, lastObservedUtc = now }; return true;
            }, out reason);
        }
        public bool Synchronize(out string reason)
        {
            if (!EnsureInitialized(out reason)) return false;
            var state = transactions.LivesSnapshot(); var now = Now(state); var count = Math.Min(MaxLives, state.count);
            var due = state.nextRecoveryUtc;
            if (count >= MaxLives) due = 0;
            else if (due == 0) due = checked(now + RecoverySeconds);
            else if (now >= due)
            {
                var restored = Math.Min((long)MaxLives - count, (now - due) / RecoverySeconds + 1);
                count += (int)restored;
                due = count >= MaxLives ? 0 : checked(due + restored * RecoverySeconds);
            }
            if (state.count == count && state.nextRecoveryUtc == due) return true;
            return transactions.TryCommit(transactions.Revision, next => {
                next.lives.count = count; next.lives.nextRecoveryUtc = due; next.lives.lastObservedUtc = now; return true;
            }, out reason);
        }
        public bool IsAttemptActive(string id) => !string.IsNullOrEmpty(id) && transactions.LivesSnapshot()?.activeAttemptId == id;
        public bool TryOpenAttempt(string id, out string reason)
        {
            if (!Synchronize(out reason)) return false;
            var state = transactions.LivesSnapshot();
            if (string.IsNullOrWhiteSpace(id)) { reason = "Missing attempt ID."; return false; }
            if (state.activeAttemptId == id) return true;
            if (!string.IsNullOrEmpty(state.activeAttemptId)) { reason = "A previous attempt must be settled first."; return false; }
            if (Current <= 0) { reason = "No lives. Wait for recovery or refill with Coins."; return false; }
            return transactions.TryCommit(transactions.Revision, next => {
                next.lives.activeAttemptId = id; next.lives.activeAttemptStarted = false; next.lives.activeLastSeenUtc = 0;
                next.lives.lastObservedUtc = Now(next.lives); return true;
            }, out reason);
        }
        public bool TryMarkStarted(string id, out string reason)
        {
            reason = null; var state = transactions.LivesSnapshot();
            if (!IsAttemptActive(id)) { reason = "This attempt is no longer active."; return false; }
            if (state.activeAttemptStarted) return true;
            return transactions.TryCommit(transactions.Revision, next => {
                next.lives.activeAttemptStarted = true; next.lives.lastObservedUtc = Now(next.lives);
                next.lives.activeLastSeenUtc = next.lives.lastObservedUtc; return true;
            }, out reason);
        }
        public bool TryFinishAttempt(string id, bool won, out string reason)
            => FinishAttempt(id, won, null, out reason);
        private bool FinishAttempt(string id, bool won, long? interruptedAt, out string reason)
        {
            if (interruptedAt.HasValue) { if (!EnsureInitialized(out reason)) return false; }
            else if (!Synchronize(out reason)) return false;
            var state = transactions.LivesSnapshot();
            if (string.IsNullOrEmpty(state.activeAttemptId)) return true;
            if (!IsAttemptActive(id)) { reason = "This attempt is no longer active."; return false; }
            return transactions.TryCommit(transactions.Revision, next => {
                var lives = next.lives; var now = Now(lives);
                lives.count = Math.Min(MaxLives, lives.count);
                if (!won && lives.activeAttemptStarted && lives.count > 0)
                {
                    lives.count--;
                    if (lives.nextRecoveryUtc == 0) lives.nextRecoveryUtc = checked((interruptedAt.HasValue ? Math.Min(now, interruptedAt.Value) : now) + RecoverySeconds);
                }
                lives.activeAttemptId = ""; lives.activeAttemptStarted = false; lives.activeLastSeenUtc = 0; lives.lastObservedUtc = now; return true;
            }, out reason);
        }
        public bool RecoverAbandonedAttempt(out string reason)
        {
            if (!EnsureInitialized(out reason)) return false;
            var state = transactions.LivesSnapshot(); var id = state.activeAttemptId;
            if (string.IsNullOrEmpty(id)) return true;
            var interruptedAt = state.activeLastSeenUtc > 0 ? state.activeLastSeenUtc : Now(state);
            if (!FinishAttempt(id, false, interruptedAt, out reason)) return false;
            return Synchronize(out reason);
        }
        public bool RecordPause(out string reason)
        {
            if (!EnsureInitialized(out reason)) return false;
            var state = transactions.LivesSnapshot(); var now = Now(state);
            if (!state.activeAttemptStarted || state.activeLastSeenUtc == now) return true;
            return transactions.TryCommit(transactions.Revision, next => {
                next.lives.activeLastSeenUtc = now; next.lives.lastObservedUtc = now; return true;
            }, out reason);
        }
        public bool TryRefill(out string reason)
        {
            if (!Synchronize(out reason)) return false;
            if (IsFull) { reason = "Lives are already full."; return false; }
            if (transactions.Coins < RefillPrice) { reason = "Not enough Coins."; return false; }
            return transactions.TryCommit(transactions.Revision, next => {
                if (next.lives.count >= MaxLives || next.coins < RefillPrice) return false;
                next.coins -= RefillPrice; next.lives.count = MaxLives; next.lives.nextRecoveryUtc = 0;
                next.lives.lastObservedUtc = Now(next.lives); return true;
            }, out reason);
        }
        public bool SetCountForDebug(int count, out string reason)
        {
            if (!EnsureInitialized(out reason)) return false;
            return transactions.TryCommit(transactions.Revision, next => {
                var lives = next.lives; var now = Now(lives); lives.count = Math.Max(0, Math.Min(MaxLives, count));
                lives.nextRecoveryUtc = lives.count >= MaxLives ? 0 : checked(now + RecoverySeconds);
                lives.lastObservedUtc = now; lives.activeAttemptId = ""; lives.activeAttemptStarted = false; lives.activeLastSeenUtc = 0; return true;
            }, out reason);
        }
        public bool AdvanceRecoveryForDebug(long seconds, out string reason)
        {
            if (!Synchronize(out reason)) return false;
            if (seconds <= 0 || IsFull) return true;
            if (!transactions.TryCommit(transactions.Revision, next => { next.lives.nextRecoveryUtc = Math.Max(1, next.lives.nextRecoveryUtc - seconds); return true; }, out reason)) return false;
            return Synchronize(out reason);
        }
    }
}

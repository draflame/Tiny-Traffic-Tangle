using System;
namespace TTT.Persistence
{
    [Serializable]
    public sealed class LivesSaveData
    {
        public bool initialized;
        public int count;
        public long nextRecoveryUtc;
        public long lastObservedUtc;
        public string activeAttemptId = "";
        public bool activeAttemptStarted;
        public long activeLastSeenUtc;
        public LivesSaveData Clone() => new LivesSaveData { initialized = initialized, count = count,
            nextRecoveryUtc = nextRecoveryUtc, lastObservedUtc = lastObservedUtc,
            activeAttemptId = activeAttemptId, activeAttemptStarted = activeAttemptStarted, activeLastSeenUtc = activeLastSeenUtc };
    }
}

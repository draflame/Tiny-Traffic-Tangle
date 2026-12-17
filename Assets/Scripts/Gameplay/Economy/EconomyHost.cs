using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Persistence;
using UnityEngine;
using TTT.Data.Lives;
using TTT.Gameplay.Lives;
namespace TTT.Gameplay.Economy
{
    [DefaultExecutionOrder(-300), DisallowMultipleComponent]
    public sealed class EconomyHost : MonoBehaviour
    {
        [SerializeField] private EconomyConfig config;
        [SerializeField] private BoosterInventoryConfig boosterConfig;
        [SerializeField] private LivesConfig livesConfig;
        public static EconomyHost Instance { get; private set; }
        public EconomyTransactionService Transactions { get; private set; }
        public WalletService Wallet { get; private set; }
        public LivesService Lives { get; private set; }
        public TTT.Level.LevelProgressService Progress { get; private set; }
        public string LivesError { get; private set; }
        private double nextLivesTick;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            if (config == null || boosterConfig == null) throw new System.InvalidOperationException("Economy configs are missing.");
            Transactions = new EconomyTransactionService(new JsonPlayerSaveRepository(), config.StartingCoins, boosterConfig);
            Wallet = new WalletService(Transactions);
            Progress = new TTT.Level.LevelProgressService(Transactions);
            Lives = new LivesService(Transactions, livesConfig, new SystemUtcClock());
            if (!Lives.EnsureInitialized(out var reason) || !Lives.RecoverAbandonedAttempt(out reason) || !Lives.Synchronize(out reason))
                throw new System.InvalidOperationException(reason);
        }
        private void Update()
        {
            if (Lives == null || Time.realtimeSinceStartupAsDouble < nextLivesTick) return;
            nextLivesTick = Time.realtimeSinceStartupAsDouble + 1;
            Lives.Synchronize(out var reason); LivesError = reason;
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused && Lives != null) { Lives.RecordPause(out var reason); LivesError = reason; }
            else if (!paused) RefreshLives();
        }
        private void OnApplicationFocus(bool focused) { if (focused) RefreshLives(); }
        private void RefreshLives() { if (Lives != null) { Lives.Synchronize(out var reason); LivesError = reason; } }
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

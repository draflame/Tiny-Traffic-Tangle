using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Persistence;
using UnityEngine;
namespace TTT.Gameplay.Economy
{
    [DefaultExecutionOrder(-300), DisallowMultipleComponent]
    public sealed class EconomyHost : MonoBehaviour
    {
        [SerializeField] private EconomyConfig config;
        [SerializeField] private BoosterInventoryConfig boosterConfig;
        public static EconomyHost Instance { get; private set; }
        public EconomyTransactionService Transactions { get; private set; }
        public WalletService Wallet { get; private set; }
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            if (config == null || boosterConfig == null) throw new System.InvalidOperationException("Economy configs are missing.");
            Transactions = new EconomyTransactionService(new JsonPlayerSaveRepository(), config.StartingCoins, boosterConfig);
            Wallet = new WalletService(Transactions);
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

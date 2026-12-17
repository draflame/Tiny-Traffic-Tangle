using TTT.Data.Boosters;
using TTT.Persistence;
using UnityEngine;

namespace TTT.Gameplay.Boosters
{
    [DefaultExecutionOrder(-200), DisallowMultipleComponent]
    public sealed class BoosterInventoryHost : MonoBehaviour
    {
        [SerializeField] private BoosterInventoryConfig config;
        public static BoosterInventoryHost Instance { get; private set; }
        public BoosterInventory Inventory { get; private set; }
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (config != null) Inventory = new BoosterInventory(config, new PlayerPrefsBoosterStore());
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

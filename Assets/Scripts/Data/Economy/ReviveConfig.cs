using UnityEngine;
namespace TTT.Data.Economy
{
    [CreateAssetMenu(fileName = "ReviveConfig", menuName = "TTT/Economy/Revive")]
    public sealed class ReviveConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int basePrice = 150;
        [SerializeField, Min(0)] private int priceIncrease = 100;
        [SerializeField, Range(1, 7)] private int returnCount = 3;
        [SerializeField, Min(0), Tooltip("0 means unlimited per attempt.")] private int maxUsesPerAttempt;
        public int ReturnCount => returnCount;
        public int MaxUsesPerAttempt => maxUsesPerAttempt;
        public int GetPrice(int previousUses) => (int)System.Math.Min(int.MaxValue, (long)basePrice + (long)priceIncrease * System.Math.Max(0, previousUses));
    }
}

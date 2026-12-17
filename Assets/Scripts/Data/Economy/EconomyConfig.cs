using UnityEngine;
namespace TTT.Data.Economy
{
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "TTT/Economy/Config")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [SerializeField, Min(0)] private int startingCoins = 200;
        public int StartingCoins => startingCoins;
    }
}

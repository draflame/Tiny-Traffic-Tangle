using UnityEngine;
namespace TTT.Data.Economy
{
    [CreateAssetMenu(fileName = "LevelRewardConfig", menuName = "TTT/Economy/Level Rewards")]
    public sealed class LevelRewardConfig : ScriptableObject
    {
        [SerializeField] private LevelRewardAmount[] rewards = {
            new LevelRewardAmount(LevelDifficulty.Normal, 100), new LevelRewardAmount(LevelDifficulty.Hard, 150),
            new LevelRewardAmount(LevelDifficulty.SuperHard, 200) };
        public int GetCoins(LevelDifficulty difficulty)
        { foreach (var reward in rewards) if (reward.Difficulty == difficulty) return reward.Coins; return 0; }
    }
}

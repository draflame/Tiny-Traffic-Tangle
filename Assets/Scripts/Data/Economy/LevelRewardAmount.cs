using System;
using UnityEngine;
namespace TTT.Data.Economy
{
    [Serializable]
    public struct LevelRewardAmount
    {
        [SerializeField] private LevelDifficulty difficulty;
        [SerializeField, Min(0)] private int coins;
        public LevelDifficulty Difficulty => difficulty;
        public int Coins => coins;
        public LevelRewardAmount(LevelDifficulty difficulty, int coins) { this.difficulty = difficulty; this.coins = coins; }
    }
}

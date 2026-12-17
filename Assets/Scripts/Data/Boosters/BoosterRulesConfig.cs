using UnityEngine;

namespace TTT.Data.Boosters
{
    [CreateAssetMenu(fileName = "BoosterRulesConfig", menuName = "TTT/Boosters/Rules Config")]
    public sealed class BoosterRulesConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int shuffleAttempts = 24;
        [SerializeField, Min(1)] private int shuffleSearchLimit = 30000;
        [SerializeField, Min(10)] private int shuffleTimeBudgetMs = 150;
        public int ShuffleAttempts => Mathf.Max(1, shuffleAttempts);
        public int ShuffleSearchLimit => Mathf.Max(1, shuffleSearchLimit);
        public int ShuffleTimeBudgetMs => Mathf.Max(10, shuffleTimeBudgetMs);
    }
}

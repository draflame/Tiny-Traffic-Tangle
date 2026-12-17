using UnityEngine;
namespace TTT.Data.Lives
{
    [CreateAssetMenu(fileName = "LivesConfig", menuName = "TTT/Lives/Config")]
    public sealed class LivesConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int maxLives = 5;
        [SerializeField, Min(1)] private int recoveryMinutes = 30;
        [SerializeField, Min(1)] private int fullRefillPrice = 200;
        public int MaxLives => Mathf.Max(1, maxLives);
        public long RecoverySeconds => (long)Mathf.Max(1, recoveryMinutes) * 60;
        public int FullRefillPrice => Mathf.Max(1, fullRefillPrice);
    }
}

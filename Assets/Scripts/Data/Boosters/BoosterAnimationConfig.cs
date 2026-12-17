using UnityEngine;

namespace TTT.Data.Boosters
{
    [CreateAssetMenu(fileName = "BoosterAnimationConfig", menuName = "TTT/Boosters/Animation Config")]
    public sealed class BoosterAnimationConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float returnSpeedMultiplier = 1.5f;
        [SerializeField, Min(0.05f)] private float shuffleDuration = 0.3f;
        [SerializeField, Min(0.05f)] private float magnetDuration = 0.5f;
        [SerializeField, Min(0f)] private float magnetHeight = 1.2f;
        public float ReturnSpeedMultiplier => Mathf.Max(0.1f, returnSpeedMultiplier);
        public float ShuffleDuration => Mathf.Max(0.05f, shuffleDuration);
        public float MagnetDuration => Mathf.Max(0.05f, magnetDuration);
        public float MagnetHeight => Mathf.Max(0f, magnetHeight);
    }
}

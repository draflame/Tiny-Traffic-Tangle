using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarSelectionFeedbackConfig", menuName = "TTT/Car Selection Feedback Config")]
    public sealed class CarSelectionFeedbackConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float duration = 0.26f;
        [SerializeField, Range(0f, 0.1f)] private float shakeDistance = 0.035f;
        [SerializeField, Range(1, 8)] private int oscillations = 3;
        [SerializeField] private bool ignoreTimeScale = true;

        public float Duration => Mathf.Max(0.01f, duration);
        public float ShakeDistance => Mathf.Clamp(shakeDistance, 0f, 0.1f);
        public int Oscillations => Mathf.Clamp(oscillations, 1, 8);
        public bool IgnoreTimeScale => ignoreTimeScale;
    }
}

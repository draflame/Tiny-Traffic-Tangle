using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "BoardLayoutConfig", menuName = "TTT/Board Layout Config")]
    public sealed class BoardLayoutConfig : ScriptableObject
    {
        [Tooltip("Minimum open space between the bottom edge of the board and the front of the queue, in board units. Increased automatically if the car needs more turning space.")]
        [SerializeField, Min(0f)] private float minimumQueueGap = 2f;
        [Tooltip("Extra space beyond the car's turning envelope and the end of the border, in board units.")]
        [SerializeField, Min(0.01f)] private float safetyMargin = 0.15f;

        public float MinimumQueueGap => Mathf.Max(0f, minimumQueueGap);
        public float SafetyMargin => Mathf.Max(0.01f, safetyMargin);
    }
}

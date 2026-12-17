using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "QueueVisualConfig", menuName = "TTT/Queue Visual Config")]
    public sealed class QueueVisualConfig : ScriptableObject
    {
        [SerializeField] private GameObject slotPrefab;
        [SerializeField, Min(0.1f)] private float slotSpacing = 0.95f;
        public GameObject SlotPrefab => slotPrefab;
        public float SlotSpacing => slotSpacing;
    }
}

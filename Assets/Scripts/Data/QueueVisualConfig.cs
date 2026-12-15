using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "QueueVisualConfig", menuName = "TTT/Queue Visual Config")]
    public sealed class QueueVisualConfig : ScriptableObject
    {
        [SerializeField] private GameObject slotPrefab;
        [SerializeField, Min(0.1f)] private float slotSpacing = 0.95f;
        [SerializeField, Min(0.01f)] private float arrangeDuration = 0.18f;
        [SerializeField, Min(0.01f)] private float matchDuration = 0.22f;
        [SerializeField, Min(0.1f)] private float entryLaneOffset = 1.1f;
        public GameObject SlotPrefab => slotPrefab;
        public float SlotSpacing => slotSpacing;
        public float ArrangeDuration => arrangeDuration;
        public float MatchDuration => matchDuration;
        public float EntryLaneOffset => entryLaneOffset;
    }
}

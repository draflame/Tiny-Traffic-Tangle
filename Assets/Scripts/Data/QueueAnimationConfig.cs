using DG.Tweening;
using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "QueueAnimationConfig", menuName = "TTT/Queue Animation Config")]
    public sealed class QueueAnimationConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float arrangeDuration = 0.18f;
        [SerializeField] private Ease arrangeEase = Ease.OutCubic;

        public float ArrangeDuration => Mathf.Max(0.01f, arrangeDuration);
        public Ease ArrangeEase => arrangeEase;
    }
}

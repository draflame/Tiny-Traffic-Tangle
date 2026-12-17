using DG.Tweening;
using UnityEngine;

namespace TTT.Data.UI
{
    [CreateAssetMenu(fileName = "UIButtonTweenConfig", menuName = "TTT/UI/Button Tween Config")]
    public sealed class UIButtonTweenConfig : ScriptableObject
    {
        [SerializeField, Range(1f, 1.2f)] private float hoverScale = 1.035f;
        [SerializeField, Range(0.7f, 1f)] private float pressedScale = 0.92f;
        [SerializeField, Min(0.01f)] private float pressDuration = 0.07f;
        [SerializeField, Min(0.01f)] private float releaseDuration = 0.15f;
        [SerializeField] private Ease releaseEase = Ease.OutBack;
        public float HoverScale => hoverScale;
        public float PressedScale => pressedScale;
        public float PressDuration => pressDuration;
        public float ReleaseDuration => releaseDuration;
        public Ease ReleaseEase => releaseEase;
    }
}

using DG.Tweening;
using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarConsumeConfig", menuName = "TTT/Car Consume Config")]
    public sealed class CarConsumeConfig : ScriptableObject
    {
        [SerializeField, Min(1f)] private float pulseScale = 1.08f;
        [SerializeField, Min(0.01f)] private float pulseDuration = 0.1f;
        [SerializeField, Min(0f)] private float holdDuration = 0.05f;
        [SerializeField, Min(0.01f)] private float shrinkDuration = 0.22f;
        [SerializeField, Min(0f)] private float liftHeight = 0.12f;
        [SerializeField] private Ease pulseEase = Ease.OutQuad;
        [SerializeField] private Ease shrinkEase = Ease.InCubic;
        [SerializeField] private ParticleSystem burstPrefab;
        [SerializeField, Min(0f)] private float burstHeightOffset = 0.05f;

        public float PulseScale => Mathf.Max(1f, pulseScale);
        public float PulseDuration => Mathf.Max(0.01f, pulseDuration);
        public float HoldDuration => Mathf.Max(0f, holdDuration);
        public float ShrinkDuration => Mathf.Max(0.01f, shrinkDuration);
        public float LiftHeight => Mathf.Max(0f, liftHeight);
        public Ease PulseEase => pulseEase;
        public Ease ShrinkEase => shrinkEase;
        public ParticleSystem BurstPrefab => burstPrefab;
        public float BurstHeightOffset => Mathf.Max(0f, burstHeightOffset);
    }
}

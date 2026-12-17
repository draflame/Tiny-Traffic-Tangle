using DG.Tweening;
using TTT.Data.UI;
using UnityEngine;

namespace TTT.UI.Animation
{
    [DisallowMultipleComponent]
    public sealed class UIPunchTween : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private UIPunchTweenConfig config;
        private Tween tween;
        private Vector3 restingScale;
        private bool initialized;

        private void Awake() => Initialize();
        private void Initialize()
        {
            if (initialized) return;
            if (target == null) target = transform;
            restingScale = target.localScale;
            initialized = true;
        }
        public void Play()
        {
            if (!isActiveAndEnabled || config == null) return;
            Initialize(); Stop();
            tween = target.DOPunchScale(Vector3.Scale(restingScale, config.Strength), config.Duration,
                config.Vibrato, config.Elasticity).SetUpdate(true).SetTarget(this);
        }
        public void Stop()
        {
            tween?.Kill(); tween = null;
            if (initialized && target != null) target.localScale = restingScale;
        }
        private void OnDisable() => Stop();
        private void OnDestroy() => Stop();
    }
}

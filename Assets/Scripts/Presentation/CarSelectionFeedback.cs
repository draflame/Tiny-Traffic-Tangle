using DG.Tweening;
using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarView))]
    public sealed class CarSelectionFeedback : MonoBehaviour
    {
        [SerializeField] private CarSelectionFeedbackConfig config;
        private Tween activeTween;
        private CarVisualPose pose;
        private bool hasPose;

        public bool IsPlaying => activeTween != null && activeTween.IsActive();

        public void ShowBlocked()
        {
            ResetFeedback();
            if (!isActiveAndEnabled) return;
            var visual = GetComponent<CarView>().VisualRoot;
            if (config == null || visual == null) return;
            pose = new CarVisualPose(visual);
            hasPose = true;
            var progress = 0f;
            var tween = DOTween.To(() => progress, value =>
            {
                progress = value;
                var offset = Mathf.Sin(value * Mathf.PI * 2f * config.Oscillations)
                    * config.ShakeDistance * (1f - value);
                if (pose.Target != null) pose.Target.localPosition = pose.Position + Vector3.right * offset;
            }, 1f, config.Duration).SetEase(Ease.Linear).SetUpdate(config.IgnoreTimeScale)
                .SetTarget(this).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            activeTween = tween;
            tween.OnComplete(() =>
            {
                if (activeTween != tween) return;
                activeTween = null;
                Restore();
            });
            tween.OnKill(() => { if (activeTween == tween) ResetFeedback(); });
        }

        public void ResetFeedback()
        {
            var tween = activeTween;
            activeTween = null;
            if (tween != null && tween.IsActive()) tween.Kill();
            Restore();
        }

        private void Restore()
        {
            if (hasPose) pose.Restore();
            hasPose = false;
        }

        private void OnDisable() => ResetFeedback();
    }
}

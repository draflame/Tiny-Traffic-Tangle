using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using UnityEngine;

namespace TTT.Presentation.Boosters
{
    [DisallowMultipleComponent]
    public sealed class ShuffleAnimator : MonoBehaviour, IBoosterAnimation
    {
        [SerializeField] private BoosterAnimationConfig config;
        private Sequence sequence;
        private readonly List<CarVisualPose> poses = new List<CarVisualPose>();
        public IEnumerator Play(BoosterActionPlan plan, BoardInteractionController controller)
        {
            Cancel();
            var half = (config != null ? config.ShuffleDuration : 0.3f) * 0.5f;
            var tween = DOTween.Sequence().SetTarget(this).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            sequence = tween;
            foreach (var spawn in plan.AffectedCars)
            {
                var car = controller.GetCarView(spawn.Cell);
                if (car == null) throw new System.InvalidOperationException("Missing shuffle car view.");
                var pose = new CarVisualPose(car.VisualRoot); poses.Add(pose);
                var handle = new CarViewHandle(car);
                tween.Insert(0f, pose.Target.DOScale(pose.Scale * 0.92f, half).SetEase(Ease.OutQuad));
                tween.InsertCallback(half, () => { if (handle.IsValid && controller.Session == plan.Source) car.SetColor(spawn.Color); });
                tween.Insert(half, pose.Target.DOScale(pose.Scale, half).SetEase(Ease.OutQuad));
            }
            yield return tween.WaitForCompletion();
            Cancel();
        }
        public void Cancel()
        {
            var tween = sequence; sequence = null;
            if (tween != null && tween.IsActive()) tween.Kill();
            foreach (var pose in poses) pose.Restore(); poses.Clear();
        }
        private void OnDisable() => Cancel();
    }
}

using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Level;
using UnityEngine;

namespace TTT.Presentation.Boosters
{
    [DisallowMultipleComponent]
    public sealed class MagnetAnimator : MonoBehaviour, IBoosterAnimation
    {
        [SerializeField] private BoosterAnimationConfig config;
        [SerializeField] private Transform magnetTarget;
        private Sequence flight;
        private CarConsumeAnimator consume;
        public IEnumerator Play(BoosterActionPlan plan, BoardInteractionController controller)
        {
            Cancel();
            var setup = controller.Setup;
            var layout = controller.Layout;
            if (magnetTarget == null)
            {
                magnetTarget = new GameObject("MagnetTarget").transform;
                magnetTarget.SetParent(setup.BoardRoot, false);
            }
            magnetTarget.localPosition = new Vector3(0f, 0.65f, (layout.TransitLaneZ + layout.QueueCenterZ) * 0.5f);
            var views = new List<CarView>();
            var tween = DOTween.Sequence().SetTarget(this).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            flight = tween;
            for (var i = 0; i < plan.AffectedCars.Length; i++)
            {
                var car = controller.GetCarView(plan.AffectedCars[i].Cell);
                if (car == null) throw new System.InvalidOperationException("Missing magnet car view.");
                var handle = new CarViewHandle(car);
                views.Add(car); controller.QueueView.UnregisterCar(car.Cell);
                if (car.TryGetComponent<CarExhaustView>(out var exhaust)) exhaust.Clear();
                var start = car.transform.position; var startRotation = car.transform.rotation;
                var destination = magnetTarget.position + setup.BoardRoot.right * ((i - 1) * setup.VisualConfig.CellSize.x);
                var progress = 0f;
                tween.Join(DOTween.To(() => progress, value =>
                {
                    progress = value;
                    if (!handle.IsValid || controller.Session != plan.Source) return;
                    car.transform.position = Vector3.Lerp(start, destination, value)
                        + setup.BoardRoot.up * (Mathf.Sin(value * Mathf.PI) * (config != null ? config.MagnetHeight : 1.2f));
                    car.transform.rotation = Quaternion.Slerp(startRotation, setup.BoardRoot.rotation, value);
                }, 1f, config != null ? config.MagnetDuration : 0.5f).SetEase(Ease.InOutQuad));
            }
            yield return tween.WaitForCompletion();
            flight = null;
            if (controller.Session != plan.Source) yield break;
            consume = controller.QueueView.GetComponent<CarConsumeAnimator>();
            yield return consume.Consume(views);
            if (!consume.LastPlaybackCompleted) throw new System.InvalidOperationException("Magnet consume was interrupted.");
            consume = null;
            if (controller.Session != plan.Source) yield break;
            foreach (var car in plan.AffectedCars) controller.DeleteCarView(car.Cell);
            yield return controller.QueueView.Arrange(controller.Queue.Cars);
        }
        public void Cancel()
        {
            var tween = flight; flight = null;
            if (tween != null && tween.IsActive()) tween.Kill();
            if (consume != null) consume.Cancel(); consume = null;
        }
        private void OnDisable() => Cancel();
    }
}

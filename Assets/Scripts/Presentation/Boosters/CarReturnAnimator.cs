using System.Collections;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Level;
using UnityEngine;

namespace TTT.Presentation.Boosters
{
    [DisallowMultipleComponent]
    public sealed class CarReturnAnimator : MonoBehaviour, IBoosterAnimation
    {
        [SerializeField] private BoosterAnimationConfig config;
        public IEnumerator Play(BoosterActionPlan plan, BoardInteractionController controller)
        {
            var generator = controller.Generator;
            var layout = controller.Layout;
            foreach (var record in plan.Returns)
            {
                if (controller.Session != plan.Source) yield break;
                var car = controller.GetCarView(record.Car.Cell);
                if (car == null) throw new System.InvalidOperationException("Missing return car view.");
                var handle = new CarViewHandle(car);
                controller.QueueView.UnregisterCar(car.Cell);
                if (car.TryGetComponent<CarExhaustView>(out var exhaust)) exhaust.Clear();
                var points = new CarRouteBuilder().Build(layout.Geometry, generator.GeneratedRoot,
                    record.Path, layout.TransitLaneZ, car.transform.position);
                points.Reverse();
                yield return controller.MoveAnimator.Move(car, points,
                    generator.GeneratedRoot.rotation, playEffects: false,
                    timeMultiplier: config != null ? config.ReturnSpeedMultiplier : 1f,
                    alignBeforeMove: true, reverseFacing: true);
                if (!handle.IsValid || controller.Session != plan.Source) yield break;
                car.transform.SetParent(generator.GeneratedRoot.Find("Cars"), true);
                car.SetColor(record.Car.Color);
            }
            yield return controller.QueueView.Arrange(controller.Queue.Cars);
        }
        public void Cancel() => GetComponent<CarMoveAnimator>()?.ClearEffects();
        private void OnDisable() => Cancel();
    }
}

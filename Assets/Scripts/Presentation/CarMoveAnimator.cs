using System.Collections;
using System.Collections.Generic;
using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class CarMoveAnimator : MonoBehaviour
    {
        [SerializeField] private CarMotionConfig config;
        private CarExhaustView activeExhaust;
        public bool IsConfigured => config != null;

        public IEnumerator Move(CarView car, IReadOnlyList<Vector3> points, Quaternion finalRotation)
        {
            if (config == null) throw new System.InvalidOperationException("Car motion config is missing.");
            car.TryGetComponent<CarExhaustView>(out var exhaust);
            activeExhaust = exhaust;
            if (exhaust != null) exhaust.BeginDrive();
            try
            {
                foreach (var point in points)
                {
                    while (Vector3.Distance(car.transform.position, point) > 0.001f)
                    {
                        var direction = Vector3.ProjectOnPlane(point - car.transform.position, transform.up);
                        if (direction.sqrMagnitude > 0.000001f)
                        {
                            var rotation = Quaternion.LookRotation(-direction, transform.up);
                            car.transform.rotation = Quaternion.RotateTowards(car.transform.rotation, rotation,
                                Mathf.Max(1f, config.TurnSpeed) * Time.deltaTime);
                        }
                        var previousPosition = car.transform.position;
                        car.transform.position = Vector3.MoveTowards(previousPosition, point,
                            Mathf.Max(0.1f, config.MoveSpeed) * Time.deltaTime);
                        if (exhaust != null) exhaust.EmitMovement(previousPosition, car.transform.position);
                        yield return null;
                    }
                    car.transform.position = point;
                }
                car.transform.rotation = finalRotation;
            }
            finally
            {
                if (exhaust != null) exhaust.EndDrive();
                if (activeExhaust == exhaust) activeExhaust = null;
            }
        }

        public void ClearEffects()
        {
            if (activeExhaust != null) activeExhaust.Clear();
            activeExhaust = null;
        }

        private void OnDisable() => ClearEffects();
    }
}

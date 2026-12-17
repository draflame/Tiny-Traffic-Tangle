using System.Collections;
using System.Collections.Generic;
using TTT.Data;
using TTT.Level;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class CarMoveAnimator : MonoBehaviour
    {
        [Header("Config"), SerializeField] private CarMotionConfig config;
        [Header("Dependencies"), SerializeField] private LevelSetup setup;
        private CarExhaustView activeExhaust;
        private CarMotionFeedback activeFeedback;
        private int operationVersion;
        public bool IsConfigured => config != null;
        public float CurrentSpeed { get; private set; }

        public IEnumerator Move(CarView car, IReadOnlyList<Vector3> points, Quaternion finalRotation,
            bool playEffects = true, float timeMultiplier = 1f, bool alignBeforeMove = false, bool reverseFacing = false)
        {
            if (config == null) throw new System.InvalidOperationException("Car motion config is missing.");
            var handle = new CarViewHandle(car); var version = ++operationVersion;
            if (!handle.IsValid) yield break;
            car.TryGetComponent<CarExhaustView>(out var exhaust);
            car.TryGetComponent<CarMotionFeedback>(out var feedback);
            if (!playEffects) { exhaust = null; feedback = null; }
            timeMultiplier = Mathf.Max(0.1f, timeMultiplier);
            activeExhaust = exhaust;
            activeFeedback = feedback;
            CurrentSpeed = 0f;
            var path = new CarMotionPath(car.transform.position, points);
            var travelled = 0f;
            var boardFrame = setup != null ? setup.BoardRoot : null;
            var up = boardFrame != null ? boardFrame.up : transform.up;
            var edgeZ = setup != null ? new BoardGeometry(setup.Level, setup.VisualConfig.CellSize).BottomEdgeZ
                - setup.VisualConfig.BorderWidth * 0.5f : 0f;
            if (exhaust != null) exhaust.BeginDrive();
            if (feedback != null) feedback.BeginDrive();
            try
            {
                for (var i = 1; i < path.Count; i++)
                {
                    if (!handle.IsValid || version != operationVersion) yield break;
                    var point = path[i];
                    if (alignBeforeMove)
                    {
                        var heading = Vector3.ProjectOnPlane(point - car.transform.position, up);
                        if (heading.sqrMagnitude > 0.000001f)
                        {
                            var targetRotation = Quaternion.LookRotation(reverseFacing ? heading : -heading, up);
                            while (Quaternion.Angle(car.transform.rotation, targetRotation) > 0.05f)
                            {
                                if (!handle.IsValid || version != operationVersion) yield break;
                                CurrentSpeed = 0f;
                                car.transform.rotation = Quaternion.RotateTowards(car.transform.rotation, targetRotation,
                                    config.TurnSpeed * Time.deltaTime * timeMultiplier);
                                yield return null;
                            }
                            if (!handle.IsValid || version != operationVersion) yield break;
                            car.transform.rotation = targetRotation;
                        }
                    }
                    while (Vector3.Distance(car.transform.position, point) > 0.001f)
                    {
                        if (!handle.IsValid || version != operationVersion) yield break;
                        var deltaTime = Time.deltaTime * timeMultiplier;
                        var targetSpeed = CarSpeedProfile.TargetSpeed(config, path.TotalLength - travelled,
                            path.DistanceToNextCorner(i, travelled));
                        CurrentSpeed = CarSpeedProfile.Step(CurrentSpeed, targetSpeed, deltaTime, config);
                        var previousRotation = car.transform.rotation;
                        var direction = Vector3.ProjectOnPlane(point - car.transform.position, up);
                        if (direction.sqrMagnitude > 0.000001f)
                        {
                            var rotation = Quaternion.LookRotation(reverseFacing ? direction : -direction, up);
                            car.transform.rotation = Quaternion.RotateTowards(car.transform.rotation, rotation,
                                config.TurnSpeed * deltaTime);
                        }
                        var previousPosition = car.transform.position;
                        car.transform.position = Vector3.MoveTowards(previousPosition, point,
                            CurrentSpeed * deltaTime);
                        travelled += Vector3.Distance(previousPosition, car.transform.position);
                        if (feedback != null)
                        {
                            var angle = Vector3.SignedAngle(previousRotation * Vector3.back,
                                car.transform.rotation * Vector3.back, up);
                            feedback.UpdateTurn(angle, CurrentSpeed / config.MoveSpeed, deltaTime, boardFrame, edgeZ);
                        }
                        if (exhaust != null) exhaust.EmitMovement(previousPosition, car.transform.position);
                        yield return null;
                    }
                    if (!handle.IsValid || version != operationVersion) yield break;
                    travelled += Vector3.Distance(car.transform.position, point);
                    car.transform.position = point;
                }
                CurrentSpeed = 0f;
                if (exhaust != null) exhaust.EndDrive();
                while (Quaternion.Angle(car.transform.rotation, finalRotation) > 0.05f)
                {
                    if (!handle.IsValid || version != operationVersion) yield break;
                    car.transform.rotation = Quaternion.RotateTowards(car.transform.rotation, finalRotation,
                        config.TurnSpeed * Time.deltaTime * timeMultiplier);
                    if (feedback != null) feedback.UpdateTurn(0f, 0f, Time.deltaTime, boardFrame, edgeZ);
                    yield return null;
                }
                if (!handle.IsValid || version != operationVersion) yield break;
                car.transform.rotation = finalRotation;
                if (feedback != null) yield return feedback.PlayArrival();
            }
            finally
            {
                if (version == operationVersion)
                {
                    if (handle.IsValid) { if (exhaust != null) exhaust.EndDrive(); if (feedback != null) feedback.Cancel(); }
                    if (activeExhaust == exhaust) activeExhaust = null;
                    if (activeFeedback == feedback) activeFeedback = null;
                    CurrentSpeed = 0f;
                }
            }
        }

        public void ClearEffects()
        {
            operationVersion++;
            if (activeExhaust != null) activeExhaust.Clear();
            if (activeFeedback != null) activeFeedback.Cancel();
            activeExhaust = null;
            activeFeedback = null;
            CurrentSpeed = 0f;
        }

        private void OnDisable() => ClearEffects();
    }
}

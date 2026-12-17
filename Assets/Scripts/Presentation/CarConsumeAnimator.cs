using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class CarConsumeAnimator : MonoBehaviour
    {
        [SerializeField] private CarConsumeConfig config;
        private Sequence activeSequence;
        private readonly List<CarVisualPose> poses = new List<CarVisualPose>();
        private readonly List<ParticleSystem> bursts = new List<ParticleSystem>();

        public bool IsConfigured => config != null;
        public bool IsPlaying => activeSequence != null && activeSequence.IsActive();
        public bool LastPlaybackCompleted { get; private set; }
        public event Action ConsumeStarted;

        public IEnumerator Consume(IReadOnlyList<CarView> cars)
        {
            Cancel();
            if (!IsConfigured) throw new InvalidOperationException("Car consume config is missing.");
            foreach (var car in cars)
                if (car == null || car.VisualRoot == null || car.VisualRoot == car.transform)
                    throw new InvalidOperationException("Consume requires a separate VisualRoot on every car.");
            if (cars.Count == 0) yield break;
            ConsumeStarted?.Invoke();
            var sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            activeSequence = sequence;
            var shrinkTime = config.PulseDuration + config.HoldDuration;
            foreach (var car in cars)
            {
                var pose = new CarVisualPose(car.VisualRoot);
                poses.Add(pose);
                sequence.Insert(0f, pose.Target.DOScale(pose.Scale * config.PulseScale, config.PulseDuration)
                    .SetEase(config.PulseEase));
                sequence.Insert(0f, pose.Target.DOLocalMove(pose.Position + Vector3.up * config.LiftHeight,
                    shrinkTime).SetEase(Ease.OutQuad));
                sequence.Insert(shrinkTime, pose.Target.DOScale(Vector3.zero, config.ShrinkDuration)
                    .SetEase(config.ShrinkEase));
            }
            sequence.InsertCallback(shrinkTime, () => PlayBursts(cars));
            sequence.OnComplete(() =>
            {
                if (activeSequence != sequence) return;
                LastPlaybackCompleted = true;
                activeSequence = null;
                poses.Clear();
            });
            sequence.OnKill(() =>
            {
                if (activeSequence == sequence) Cancel();
            });
            yield return sequence.WaitForCompletion();
        }

        private void PlayBursts(IReadOnlyList<CarView> cars)
        {
            if (config.BurstPrefab == null) return;
            for (var i = 0; i < cars.Count; i++)
            {
                if (cars[i] == null) continue;
                if (i >= bursts.Count) bursts.Add(Instantiate(config.BurstPrefab, transform, false));
                var burst = bursts[i];
                burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                burst.transform.position = GetBurstPosition(cars[i]);
                var main = burst.main;
                main.startColor = cars[i].ColorDefinition.DisplayColor;
                burst.Play(true);
            }
        }

        private Vector3 GetBurstPosition(CarView car)
        {
            var origin = car.VisualRoot.position;
            var up = car.transform.up;
            var top = 0f;
            foreach (var renderer in car.VisualRoot.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer) continue;
                var bounds = renderer.bounds;
                var extent = Vector3.Dot(new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)), bounds.extents);
                top = Mathf.Max(top, Vector3.Dot(bounds.center - origin, up) + extent);
            }
            return origin + up * (top + config.BurstHeightOffset);
        }

        public void Cancel()
        {
            LastPlaybackCompleted = false;
            var sequence = activeSequence;
            activeSequence = null;
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            foreach (var pose in poses) pose.Restore();
            poses.Clear();
            foreach (var burst in bursts)
                if (burst != null) burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnDisable() => Cancel();
    }
}

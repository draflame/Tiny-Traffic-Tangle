using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class QueueAnimator : MonoBehaviour
    {
        [SerializeField] private QueueAnimationConfig config;
        private Sequence activeSequence;
        private readonly List<Transform> targets = new List<Transform>();
        private readonly List<Vector3> starts = new List<Vector3>();
        private readonly List<CarViewHandle> handles = new List<CarViewHandle>();

        public bool IsConfigured => config != null;
        public bool IsPlaying => activeSequence != null && activeSequence.IsActive();

        public IEnumerator Arrange(IReadOnlyList<CarView> cars, IReadOnlyList<Vector3> positions)
        {
            Cancel();
            if (!IsConfigured) throw new InvalidOperationException("Queue animation config is missing.");
            if (cars.Count != positions.Count) throw new ArgumentException("Each queue car needs a target position.");
            Sequence sequence = null;
            for (var i = 0; i < cars.Count; i++)
            {
                var target = cars[i].transform;
                if ((target.position - positions[i]).sqrMagnitude < 0.000001f) continue;
                if (sequence == null)
                    sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject, LinkBehaviour.KillOnDisable);
                targets.Add(target);
                var handle = new CarViewHandle(cars[i]); handles.Add(handle);
                starts.Add(target.position);
                var start = target.position; var end = positions[i];
                sequence.Join(DOVirtual.Float(0, 1, config.ArrangeDuration, t => { if (handle.IsValid) target.position = Vector3.LerpUnclamped(start, end, t); }).SetEase(config.ArrangeEase));
            }
            if (sequence == null) yield break;
            activeSequence = sequence;
            sequence.OnComplete(() =>
            {
                if (activeSequence != sequence) return;
                activeSequence = null;
                targets.Clear();
                starts.Clear();
                handles.Clear();
            });
            sequence.OnKill(() =>
            {
                if (activeSequence == sequence) Cancel();
            });
            yield return sequence.WaitForCompletion();
        }

        public void Cancel()
        {
            var sequence = activeSequence;
            activeSequence = null;
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            for (var i = 0; i < targets.Count; i++)
                if (handles[i].IsValid && targets[i] != null) targets[i].position = starts[i];
            targets.Clear();
            starts.Clear();
            handles.Clear();
        }

        private void OnDisable() => Cancel();
    }
}

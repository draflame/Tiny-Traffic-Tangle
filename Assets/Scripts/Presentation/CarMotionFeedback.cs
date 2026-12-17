using System.Collections;
using DG.Tweening;
using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarView))]
    public sealed class CarMotionFeedback : MonoBehaviour
    {
        [SerializeField] private CarFeedbackConfig config;
        private CarVisualPose pose;
        private bool hasPose;
        private float lean;
        private Renderer[] renderers;
        private Sequence arrival;

        public bool IsDriving { get; private set; }
        public bool IsArriving => arrival != null && arrival.IsActive();
        public float CurrentLean => lean;

        public void BeginDrive()
        {
            Cancel();
            var visual = GetComponent<CarView>().VisualRoot;
            if (config == null || visual == null) return;
            pose = new CarVisualPose(visual);
            hasPose = true;
            renderers = visual.GetComponentsInChildren<Renderer>();
            IsDriving = true;
        }

        public void UpdateTurn(float signedAngle, float speedRatio, float deltaTime,
            Transform boardFrame, float exitEdgeZ)
        {
            if (!IsDriving || !hasPose || deltaTime <= 0f) return;
            var target = -Mathf.Clamp(signedAngle / deltaTime / config.ReferenceYawSpeed, -1f, 1f)
                * config.MaxLeanAngle * Mathf.Clamp01(speedRatio);
            lean = Mathf.Lerp(lean, target, 1f - Mathf.Exp(-config.LeanResponse * deltaTime));
            pose.Target.localRotation = pose.Rotation * Quaternion.Euler(0f, 0f, lean);
            // Lean only after the complete visual has cleared the board and border caps.
            if (boardFrame != null && !FitsBeyondExit(boardFrame, exitEdgeZ))
            {
                lean = 0f;
                pose.Target.localRotation = pose.Rotation;
            }
        }

        private bool FitsBeyondExit(Transform frame, float edge)
        {
            var matrix = frame.worldToLocalMatrix;
            foreach (var renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || renderer is ParticleSystemRenderer) continue;
                var bounds = renderer.bounds;
                var center = matrix.MultiplyPoint3x4(bounds.center);
                var depth = Mathf.Abs(matrix.m20) * bounds.extents.x + Mathf.Abs(matrix.m21) * bounds.extents.y
                    + Mathf.Abs(matrix.m22) * bounds.extents.z;
                if (center.z + depth > edge) return false;
            }
            return true;
        }

        public IEnumerator PlayArrival()
        {
            IsDriving = false;
            if (!hasPose || pose.Target == null) yield break;
            lean = 0f;
            var visual = pose.Target;
            var width = 1f + (1f - config.ArrivalCompression) * 0.4f;
            var compressed = Vector3.Scale(pose.Scale, new Vector3(width, config.ArrivalCompression, width));
            var sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            arrival = sequence;
            sequence.Append(visual.DOScale(compressed, config.CompressDuration).SetEase(Ease.OutQuad));
            sequence.Join(visual.DOLocalMove(pose.Position + Vector3.up * config.ArrivalHopHeight,
                config.CompressDuration).SetEase(Ease.OutQuad));
            sequence.Join(visual.DOLocalRotateQuaternion(pose.Rotation, config.CompressDuration).SetEase(Ease.OutQuad));
            sequence.Append(visual.DOScale(pose.Scale, config.RecoverDuration).SetEase(Ease.OutBack));
            sequence.Join(visual.DOLocalMove(pose.Position, config.RecoverDuration).SetEase(Ease.OutQuad));
            sequence.OnComplete(() =>
            {
                if (arrival != sequence) return;
                arrival = null;
                pose.Restore();
                hasPose = false;
            });
            sequence.OnKill(() => { if (arrival == sequence) Cancel(); });
            yield return sequence.WaitForCompletion();
        }

        public void Cancel()
        {
            var sequence = arrival;
            arrival = null;
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            if (hasPose) pose.Restore();
            hasPose = false;
            IsDriving = false;
            lean = 0f;
        }

        private void OnDisable() => Cancel();
    }
}

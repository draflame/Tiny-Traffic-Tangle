using UnityEngine;

namespace TTT.Presentation
{
    public readonly struct CarVisualPose
    {
        public Transform Target { get; }
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Vector3 Scale { get; }

        public CarVisualPose(Transform target)
        {
            Target = target;
            Position = target.localPosition;
            Rotation = target.localRotation;
            Scale = target.localScale;
        }

        public void Restore()
        {
            if (Target == null) return;
            Target.SetLocalPositionAndRotation(Position, Rotation);
            Target.localScale = Scale;
        }
    }
}

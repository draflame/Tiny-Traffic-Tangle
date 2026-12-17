using UnityEngine;

namespace TTT.Presentation
{
    public readonly struct CarVisualPose
    {
        public Transform Target { get; }
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Vector3 Scale { get; }
        private readonly CarViewHandle car;
        private readonly bool tracked;
        public bool IsValid => Target != null && (!tracked || car.IsValid);

        public CarVisualPose(Transform target)
        {
            Target = target;
            Position = target.localPosition;
            Rotation = target.localRotation;
            Scale = target.localScale;
            var view = target.GetComponentInParent<CarView>();
            tracked = view != null; car = new CarViewHandle(view);
        }

        public void Restore()
        {
            if (!IsValid) return;
            Target.SetLocalPositionAndRotation(Position, Rotation);
            Target.localScale = Scale;
        }
    }
}

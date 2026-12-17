using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarMotionConfig", menuName = "TTT/Car Motion Config")]
    public sealed class CarMotionConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float moveSpeed = 6f;
        [SerializeField, Min(1f)] private float turnSpeed = 720f;
        [SerializeField, Min(0.1f)] private float acceleration = 18f;
        [SerializeField, Min(0.1f)] private float deceleration = 24f;
        [SerializeField, Min(0.1f)] private float cornerSpeed = 3f;
        public float MoveSpeed => Mathf.Max(0.1f, moveSpeed);
        public float TurnSpeed => Mathf.Max(1f, turnSpeed);
        public float Acceleration => Mathf.Max(0.1f, acceleration);
        public float Deceleration => Mathf.Max(0.1f, deceleration);
        public float CornerSpeed => Mathf.Clamp(cornerSpeed, 0.1f, MoveSpeed);
    }
}

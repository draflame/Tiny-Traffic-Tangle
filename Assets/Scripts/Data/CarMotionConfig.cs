using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarMotionConfig", menuName = "TTT/Car Motion Config")]
    public sealed class CarMotionConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float moveSpeed = 6f;
        [SerializeField, Min(1f)] private float turnSpeed = 720f;
        public float MoveSpeed => moveSpeed;
        public float TurnSpeed => turnSpeed;
    }
}

using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    public static class CarSpeedProfile
    {
        public static float TargetSpeed(CarMotionConfig config, float remaining, float cornerDistance)
        {
            if (remaining <= 0f) return 0f;
            var stopSpeed = Mathf.Sqrt(2f * config.Deceleration * remaining);
            var cornerSpeed = Mathf.Sqrt(config.CornerSpeed * config.CornerSpeed
                + 2f * config.Deceleration * Mathf.Max(0f, cornerDistance));
            return Mathf.Max(0.1f, Mathf.Min(config.MoveSpeed, stopSpeed, cornerSpeed));
        }

        public static float Step(float speed, float target, float deltaTime, CarMotionConfig config)
        {
            return Mathf.MoveTowards(speed, target,
                (target >= speed ? config.Acceleration : config.Deceleration) * deltaTime);
        }
    }
}

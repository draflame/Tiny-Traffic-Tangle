using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarFeedbackConfig", menuName = "TTT/Car Feedback Config")]
    public sealed class CarFeedbackConfig : ScriptableObject
    {
        [SerializeField, Range(0f, 10f)] private float maxLeanAngle = 5f;
        [SerializeField, Min(1f)] private float referenceYawSpeed = 360f;
        [SerializeField, Min(1f)] private float leanResponse = 14f;
        [SerializeField, Range(0.8f, 1f)] private float arrivalCompression = 0.96f;
        [SerializeField, Min(0f)] private float arrivalHopHeight = 0.025f;
        [SerializeField, Min(0.01f)] private float compressDuration = 0.06f;
        [SerializeField, Min(0.01f)] private float recoverDuration = 0.16f;

        public float MaxLeanAngle => Mathf.Clamp(maxLeanAngle, 0f, 10f);
        public float ReferenceYawSpeed => Mathf.Max(1f, referenceYawSpeed);
        public float LeanResponse => Mathf.Max(1f, leanResponse);
        public float ArrivalCompression => Mathf.Clamp(arrivalCompression, 0.8f, 1f);
        public float ArrivalHopHeight => Mathf.Max(0f, arrivalHopHeight);
        public float CompressDuration => Mathf.Max(0.01f, compressDuration);
        public float RecoverDuration => Mathf.Max(0.01f, recoverDuration);
    }
}

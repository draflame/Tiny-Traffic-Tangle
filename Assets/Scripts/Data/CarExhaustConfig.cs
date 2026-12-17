using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarExhaustConfig", menuName = "TTT/Car Exhaust Config")]
    public sealed class CarExhaustConfig : ScriptableObject
    {
        [SerializeField] private ParticleSystem smokePrefab;
        [SerializeField] private Color smokeColor = new Color(0.88f, 0.9f, 0.94f, 0.5f);
        [SerializeField, Min(0f)] private float particlesPerUnit = 8f;
        [SerializeField, Range(0, 24)] private int startPuffCount = 7;
        [SerializeField, Min(1f)] private float puffSizeMultiplier = 1.5f;
        [SerializeField] private Vector2 particleSize = new Vector2(0.08f, 0.14f);
        [SerializeField] private Vector2 particleLifetime = new Vector2(0.25f, 0.4f);
        [SerializeField, Min(0f)] private float backwardSpeed = 0.25f;
        [SerializeField, Min(0f)] private float upwardSpeed = 0.3f;
        [SerializeField, Range(1, 64)] private int maxParticlesPerStep = 16;

        public ParticleSystem SmokePrefab => smokePrefab;
        public Color SmokeColor => smokeColor;
        public float ParticlesPerUnit => Mathf.Max(0f, particlesPerUnit);
        public int StartPuffCount => Mathf.Clamp(startPuffCount, 0, 24);
        public float PuffSizeMultiplier => Mathf.Max(1f, puffSizeMultiplier);
        public Vector2 ParticleSize => new Vector2(Mathf.Max(0.01f, particleSize.x), Mathf.Max(0.01f, Mathf.Max(particleSize.x, particleSize.y)));
        public Vector2 ParticleLifetime => new Vector2(Mathf.Max(0.01f, particleLifetime.x), Mathf.Max(0.01f, Mathf.Max(particleLifetime.x, particleLifetime.y)));
        public float BackwardSpeed => Mathf.Max(0f, backwardSpeed);
        public float UpwardSpeed => Mathf.Max(0f, upwardSpeed);
        public int MaxParticlesPerStep => Mathf.Clamp(maxParticlesPerStep, 1, 64);
    }
}

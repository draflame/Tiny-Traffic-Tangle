using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class CarExhaustView : MonoBehaviour
    {
        [SerializeField] private CarExhaustConfig config;
        [SerializeField] private Transform exhaustPoint;
        private ParticleSystem smoke;
        private Vector3 previousEmitterPosition;
        private float pendingParticles;

        public bool IsDriving { get; private set; }
        public int LiveParticleCount => smoke != null ? smoke.particleCount : 0;
        public bool IsConfigured => config != null && config.SmokePrefab != null && exhaustPoint != null;

        public void BeginDrive()
        {
            Clear();
            if (!IsConfigured) return;
            if (smoke == null)
            {
                smoke = Instantiate(config.SmokePrefab, exhaustPoint, false);
                smoke.name = "ExhaustSmoke";
                smoke.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var main = smoke.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var emission = smoke.emission;
                emission.enabled = false;
            }
            IsDriving = true;
            previousEmitterPosition = exhaustPoint.position;
            smoke.Play(true);
            for (var i = 0; i < config.StartPuffCount; i++) Emit(previousEmitterPosition, config.PuffSizeMultiplier);
        }

        // Called only by the driving animator, never by queue arrangement.
        public void EmitMovement(Vector3 previousCarPosition, Vector3 carPosition)
        {
            if (!IsDriving || smoke == null) return;
            var emitterPosition = exhaustPoint.position;
            var amount = Vector3.Distance(previousCarPosition, carPosition) * config.ParticlesPerUnit;
            var total = pendingParticles + amount;
            var wholeParticles = Mathf.FloorToInt(total);
            var count = Mathf.Min(wholeParticles, config.MaxParticlesPerStep);
            for (var i = 0; i < count; i++)
            {
                var fraction = amount > 0f ? Mathf.Clamp01((i + 1f - pendingParticles) / amount) : 1f;
                Emit(Vector3.Lerp(previousEmitterPosition, emitterPosition, fraction), 1f);
            }
            // Drop excess after a long frame rather than releasing a delayed cloud.
            pendingParticles = total - wholeParticles;
            previousEmitterPosition = emitterPosition;
        }

        public void EndDrive()
        {
            IsDriving = false;
            pendingParticles = 0f;
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        public void Clear()
        {
            IsDriving = false;
            pendingParticles = 0f;
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Emit(Vector3 position, float sizeMultiplier)
        {
            var size = config.ParticleSize;
            var lifetime = config.ParticleLifetime;
            var parameters = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = exhaustPoint.forward * config.BackwardSpeed + transform.up * config.UpwardSpeed
                    + transform.right * Random.Range(-0.08f, 0.08f),
                startSize = Random.Range(size.x, size.y) * sizeMultiplier,
                startLifetime = Random.Range(lifetime.x, lifetime.y),
                startColor = config.SmokeColor,
                rotation = Random.Range(0f, 360f)
            };
            smoke.Emit(parameters, 1);
        }

        private void OnDisable() => Clear();
    }
}

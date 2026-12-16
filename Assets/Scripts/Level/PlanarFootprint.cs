using System;
using UnityEngine;

namespace TTT.Level
{
    public readonly struct PlanarFootprint
    {
        public float HalfWidth { get; }
        public float HalfLength { get; }
        public float TurnRadius => Mathf.Sqrt(HalfWidth * HalfWidth + HalfLength * HalfLength);

        private PlanarFootprint(float halfWidth, float halfLength)
        {
            HalfWidth = halfWidth;
            HalfLength = halfLength;
        }

        // Include child transforms, pivot offsets and the prefab's root scale.
        public static PlanarFootprint Measure(GameObject prefab)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            var halfWidth = 0f;
            var halfLength = 0f;
            var root = prefab.transform;
            var rootScale = Matrix4x4.Scale(root.localScale);
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer || renderer is TrailRenderer
                    || renderer is LineRenderer) continue;
                var bounds = renderer.localBounds;
                var matrix = rootScale * root.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (var corner = 0; corner < 8; corner++)
                {
                    var offset = Vector3.Scale(bounds.extents, new Vector3(
                        (corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));
                    var point = matrix.MultiplyPoint3x4(bounds.center + offset);
                    halfWidth = Mathf.Max(halfWidth, Mathf.Abs(point.x));
                    halfLength = Mathf.Max(halfLength, Mathf.Abs(point.z));
                }
            }
            if (halfWidth <= 0f || halfLength <= 0f)
                throw new InvalidOperationException($"{prefab.name} requires a visible mesh to measure its footprint.");
            return new PlanarFootprint(halfWidth, halfLength);
        }
    }
}

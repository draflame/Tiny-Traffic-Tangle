using DG.Tweening;
using TTT.Pooling;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarView))]
    public sealed class CarPoolLifecycle : MonoBehaviour, IPoolable
    {
        private CarView car;
        private CarSelectionFeedback selection;
        private CarMotionFeedback motion;
        private CarExhaustView exhaust;
        private Transform[] nodes;
        private Vector3[] positions, scales;
        private Quaternion[] rotations;
        private Renderer[] renderers;
        private bool[] rendererEnabled;
        private Collider[] colliders;
        private bool[] colliderEnabled;
        private TrailRenderer[] trails;
        public void OnPoolRent() => ResetVisual();
        public void OnPoolReturn() => ResetVisual();
        private void Initialize()
        {
            if (nodes != null) return;
            car = GetComponent<CarView>(); selection = GetComponent<CarSelectionFeedback>();
            motion = GetComponent<CarMotionFeedback>(); exhaust = GetComponent<CarExhaustView>();
            car.CacheOriginalMaterials();
            nodes = GetComponentsInChildren<Transform>(true);
            positions = new Vector3[nodes.Length]; rotations = new Quaternion[nodes.Length]; scales = new Vector3[nodes.Length];
            for (var i = 0; i < nodes.Length; i++)
            { positions[i] = nodes[i].localPosition; rotations[i] = nodes[i].localRotation; scales[i] = nodes[i].localScale; }
            renderers = GetComponentsInChildren<Renderer>(true); rendererEnabled = new bool[renderers.Length];
            for (var i = 0; i < renderers.Length; i++) rendererEnabled[i] = renderers[i].enabled;
            colliders = GetComponentsInChildren<Collider>(true); colliderEnabled = new bool[colliders.Length];
            for (var i = 0; i < colliders.Length; i++) colliderEnabled[i] = colliders[i].enabled;
            trails = GetComponentsInChildren<TrailRenderer>(true);
        }
        private void ResetVisual()
        {
            Initialize();
            selection?.ResetFeedback(); motion?.Cancel(); exhaust?.Clear();
            foreach (var node in nodes) if (node != null) node.DOKill(false);
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null) continue;
                nodes[i].SetLocalPositionAndRotation(positions[i], rotations[i]); nodes[i].localScale = scales[i];
            }
            car.ResetForPool();
            for (var i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) { renderers[i].enabled = rendererEnabled[i]; renderers[i].SetPropertyBlock(null); }
            for (var i = 0; i < colliders.Length; i++) if (colliders[i] != null) colliders[i].enabled = colliderEnabled[i];
            foreach (var trail in trails) if (trail != null) trail.Clear();
        }
    }
}

using DG.Tweening;
using TTT.Pooling;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class TerrainPoolLifecycle : MonoBehaviour, IPoolable
    {
        private Transform[] nodes;
        private Vector3[] positions, scales;
        private Quaternion[] rotations;
        private Renderer[] renderers;
        private Material[][] materials;
        private bool[] rendererEnabled;
        private Collider[] colliders;
        private bool[] colliderEnabled;
        public void OnPoolRent() => ResetVisual();
        public void OnPoolReturn() => ResetVisual();
        private void Initialize()
        {
            if (nodes != null) return;
            nodes = GetComponentsInChildren<Transform>(true);
            positions = new Vector3[nodes.Length]; rotations = new Quaternion[nodes.Length]; scales = new Vector3[nodes.Length];
            for (var i = 0; i < nodes.Length; i++)
            { positions[i] = nodes[i].localPosition; rotations[i] = nodes[i].localRotation; scales[i] = nodes[i].localScale; }
            renderers = GetComponentsInChildren<Renderer>(true);
            materials = new Material[renderers.Length][]; rendererEnabled = new bool[renderers.Length];
            for (var i = 0; i < renderers.Length; i++) { materials[i] = renderers[i].sharedMaterials; rendererEnabled[i] = renderers[i].enabled; }
            colliders = GetComponentsInChildren<Collider>(true); colliderEnabled = new bool[colliders.Length];
            for (var i = 0; i < colliders.Length; i++) colliderEnabled[i] = colliders[i].enabled;
        }
        private void ResetVisual()
        {
            Initialize();
            foreach (var node in nodes) if (node != null) node.DOKill(false);
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null) continue;
                nodes[i].SetLocalPositionAndRotation(positions[i], rotations[i]); nodes[i].localScale = scales[i];
            }
            for (var i = 0; i < renderers.Length; i++)
                if (renderers[i] != null)
                { renderers[i].sharedMaterials = materials[i]; renderers[i].enabled = rendererEnabled[i]; renderers[i].SetPropertyBlock(null); }
            for (var i = 0; i < colliders.Length; i++) if (colliders[i] != null) colliders[i].enabled = colliderEnabled[i];
        }
    }
}

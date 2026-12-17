using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class CarView : MonoBehaviour
    {
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Vector2Int cell;
        [SerializeField] private CarColorDefinition colorDefinition;
        [SerializeField, Range(0f, 1f)] private float blockedBrightness = 0.55f;

        private Material[] originalMaterials;
        private MaterialPropertyBlock propertyBlock;
        private bool pathAvailable = true;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int GltfBaseColorId = Shader.PropertyToID("baseColorFactor");

        public Vector2Int Cell => cell;
        public CarColorDefinition ColorDefinition => colorDefinition;
        public bool IsPathAvailable => pathAvailable;
        public Transform VisualRoot => visualRoot;

        private void OnEnable()
        {
            if (colorDefinition != null) SetColor(colorDefinition);
        }

        public void Initialize(CarSpawnData spawn)
        {
            cell = spawn.Cell;
            pathAvailable = true;
            SetColor(spawn.Color);
        }

        public void SetColor(CarColorDefinition color)
        {
            if (color == null) throw new System.ArgumentNullException(nameof(color));
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                throw new System.InvalidOperationException("CarView requires body renderers.");

            CacheOriginalMaterials();

            for (var i = 0; i < bodyRenderers.Length; i++)
            {
                var renderer = bodyRenderers[i];
                renderer.sharedMaterial = color.BodyMaterial != null ? color.BodyMaterial : originalMaterials[i];
            }

            colorDefinition = color;
            ApplyTint();
        }

        public void CacheOriginalMaterials()
        {
            if (originalMaterials == null)
            {
                originalMaterials = new Material[bodyRenderers.Length];
                for (var i = 0; i < bodyRenderers.Length; i++)
                {
                    if (bodyRenderers[i] == null)
                        throw new System.InvalidOperationException("CarView contains a missing body renderer.");
                    originalMaterials[i] = bodyRenderers[i].sharedMaterial;
                }
            }

        }

        public void ResetForPool()
        {
            CacheOriginalMaterials();
            cell = default; colorDefinition = null; pathAvailable = true;
            for (var i = 0; i < bodyRenderers.Length; i++)
                if (bodyRenderers[i] != null) { bodyRenderers[i].sharedMaterial = originalMaterials[i]; bodyRenderers[i].SetPropertyBlock(null); }
            propertyBlock?.Clear();
        }

        public void SetPathAvailable(bool available)
        {
            pathAvailable = available;
            ApplyTint();
        }

        private void ApplyTint()
        {
            if (colorDefinition == null || bodyRenderers == null) return;
            var tint = colorDefinition.BodyMaterial != null ? Color.white : colorDefinition.DisplayColor;
            var brightness = pathAvailable ? 1f : blockedBrightness;
            tint = new Color(tint.r * brightness, tint.g * brightness, tint.b * brightness, tint.a);
            propertyBlock ??= new MaterialPropertyBlock();
            foreach (var renderer in bodyRenderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, tint);
                propertyBlock.SetColor(ColorId, tint);
                propertyBlock.SetColor(GltfBaseColorId, tint);
                renderer.SetPropertyBlock(propertyBlock);
                propertyBlock.Clear();
            }
        }
    }
}

using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class CarView : MonoBehaviour
    {
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private Vector2Int cell;
        [SerializeField] private CarColorDefinition colorDefinition;

        private Material[] originalMaterials;
        private MaterialPropertyBlock propertyBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int GltfBaseColorId = Shader.PropertyToID("baseColorFactor");

        public Vector2Int Cell => cell;
        public CarColorDefinition ColorDefinition => colorDefinition;

        private void OnEnable()
        {
            if (colorDefinition != null) SetColor(colorDefinition);
        }

        public void Initialize(CarSpawnData spawn)
        {
            cell = spawn.Cell;
            SetColor(spawn.Color);
        }

        public void SetColor(CarColorDefinition color)
        {
            if (color == null) throw new System.ArgumentNullException(nameof(color));
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                throw new System.InvalidOperationException("CarView requires body renderers.");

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

            propertyBlock ??= new MaterialPropertyBlock();
            for (var i = 0; i < bodyRenderers.Length; i++)
            {
                var renderer = bodyRenderers[i];
                renderer.sharedMaterial = color.BodyMaterial != null ? color.BodyMaterial : originalMaterials[i];
                renderer.GetPropertyBlock(propertyBlock);
                var tint = color.BodyMaterial != null ? Color.white : color.DisplayColor;
                propertyBlock.SetColor(BaseColorId, tint);
                propertyBlock.SetColor(ColorId, tint);
                propertyBlock.SetColor(GltfBaseColorId, tint);
                renderer.SetPropertyBlock(propertyBlock);
                propertyBlock.Clear();
            }

            colorDefinition = color;
        }

        public void SetFeedbackTint(Color tint)
        {
            propertyBlock ??= new MaterialPropertyBlock();
            foreach (var renderer in bodyRenderers)
            {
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

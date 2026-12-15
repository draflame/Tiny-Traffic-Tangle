using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "CarColor", menuName = "TTT/Car Color")]
    public sealed class CarColorDefinition : ScriptableObject
    {
        [SerializeField] private Color displayColor = Color.white;
        [SerializeField] private Material bodyMaterial;

        public Color DisplayColor => displayColor;
        public Material BodyMaterial => bodyMaterial;
    }
}

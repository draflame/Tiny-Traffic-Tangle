using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "EnvironmentConfig", menuName = "TTT/Environment Config")]
    public sealed class EnvironmentConfig : ScriptableObject
    {
        [SerializeField] private Material roadMaterial;
        [SerializeField] private Material surroundMaterial;
        [Tooltip("Surface height relative to the board. Keep below the floor tiles at Y = 0.")]
        [SerializeField] private float roadHeight = -0.04f;
        [SerializeField] private float surroundHeight = -0.02f;
        [Tooltip("Extra coverage beyond the camera and queue, in board units.")]
        [SerializeField, Min(0.1f)] private float coveragePadding = 1f;

        public Material RoadMaterial => roadMaterial;
        public Material SurroundMaterial => surroundMaterial;
        public float RoadHeight => Mathf.Min(-0.002f, roadHeight);
        public float SurroundHeight => Mathf.Clamp(surroundHeight, RoadHeight + 0.001f, -0.001f);
        public float CoveragePadding => Mathf.Max(0.1f, coveragePadding);
    }
}

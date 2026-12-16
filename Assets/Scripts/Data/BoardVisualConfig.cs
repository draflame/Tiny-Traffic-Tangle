using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "BoardVisualConfig", menuName = "TTT/Board Visual Config")]
    public sealed class BoardVisualConfig : ScriptableObject
    {
        [Tooltip("World spacing along X and Z for one parking cell.")]
        [SerializeField] private Vector2 cellSize = new Vector2(1f, 1.5f);
        [SerializeField] private GameObject floorPrefab;
        [SerializeField] private GameObject wallPrefab;
        [SerializeField] private GameObject carPrefab;
        [Tooltip("Unit cube mesh, centered at its origin. Generator scales it into each border edge.")]
        [SerializeField] private GameObject borderPrefab;
        [SerializeField, Min(0.001f)] private float borderWidth = 0.1f;
        [SerializeField, Min(0.001f)] private float borderHeight = 0.12f;
        [Tooltip("Decorative wall cells above and beside the grid. The bottom always ends at the exit row.")]
        [SerializeField, Min(0)] private int wallPadding = 1;

        public Vector2 CellSize => cellSize;
        public GameObject FloorPrefab => floorPrefab;
        public GameObject WallPrefab => wallPrefab;
        public GameObject CarPrefab => carPrefab;
        public GameObject BorderPrefab => borderPrefab;
        public float BorderWidth => borderWidth;
        public float BorderHeight => borderHeight;
        public int WallPadding => wallPadding;
    }
}

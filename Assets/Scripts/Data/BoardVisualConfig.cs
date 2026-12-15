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

        public Vector2 CellSize => cellSize;
        public GameObject FloorPrefab => floorPrefab;
        public GameObject WallPrefab => wallPrefab;
        public GameObject CarPrefab => carPrefab;
    }
}

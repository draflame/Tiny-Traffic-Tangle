using TTT.Data;
using UnityEngine;

namespace TTT.Level
{
    public readonly struct BoardGeometry
    {
        public int Width { get; }
        public int Height { get; }
        public Vector2 CellSize { get; }
        public float BottomEdgeZ => -Height * CellSize.y * 0.5f;

        public BoardGeometry(LevelData level, Vector2 cellSize)
        {
            Width = level.Width;
            Height = level.Height;
            CellSize = cellSize;
        }

        public Vector3 CellToLocal(Vector2Int cell) => new Vector3(
            (cell.x - (Width - 1) * 0.5f) * CellSize.x,
            0f, (cell.y - (Height - 1) * 0.5f) * CellSize.y);
    }
}

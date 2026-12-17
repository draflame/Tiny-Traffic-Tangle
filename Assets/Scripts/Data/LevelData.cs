using System;
using System.Collections.Generic;
using UnityEngine;

namespace TTT.Data
{
    [CreateAssetMenu(fileName = "Level_01", menuName = "TTT/Level Data")]
    public sealed class LevelData : ScriptableObject
    {
        [SerializeField] private string levelId;
        [SerializeField] private LevelDifficulty difficulty = LevelDifficulty.Normal;
        [SerializeField, Min(1)] private int width = 5;
        [SerializeField, Min(1)] private int height = 5;
        [Tooltip("Row-major order. Index = x + y * width. Origin is bottom-left.")]
        [SerializeField] private CellType[] cells = new CellType[25];
        [SerializeField] private CarSpawnData[] cars = Array.Empty<CarSpawnData>();
        [Tooltip("Floor cells on the bottom row (y = 0) connecting to the queue road.")]
        [SerializeField] private Vector2Int[] exitCells = Array.Empty<Vector2Int>();

        public string LevelId => levelId;
        public LevelDifficulty Difficulty => difficulty;
        public int Width => width;
        public int Height => height;
        public IReadOnlyList<CarSpawnData> Cars => Array.AsReadOnly(cars ?? Array.Empty<CarSpawnData>());
        public IReadOnlyList<Vector2Int> ExitCells => Array.AsReadOnly(exitCells ?? Array.Empty<Vector2Int>());
        public int StoredCellCount => cells?.Length ?? 0;

        public bool Contains(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
        }

        public CellType GetCell(Vector2Int cell)
        {
            if (!Contains(cell))
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "Cell is outside the level.");

            if (cells == null || cells.LongLength != (long)width * height)
                throw new InvalidOperationException("Terrain length must equal width * height.");

            return cells[cell.x + cell.y * width];
        }

        // Authoring tools replace the layout. Runtime state must use its own copy.
        public void SetLayout(int newWidth, int newHeight, CellType[] terrain,
            CarSpawnData[] carSpawns, Vector2Int[] exits)
        {
            if (newWidth < 1 || newHeight < 1)
                throw new ArgumentOutOfRangeException(nameof(newWidth), "Grid dimensions must be positive.");
            if (terrain == null || terrain.LongLength != (long)newWidth * newHeight)
                throw new ArgumentException("Terrain length must equal width * height.", nameof(terrain));
            if (carSpawns == null) throw new ArgumentNullException(nameof(carSpawns));
            if (exits == null) throw new ArgumentNullException(nameof(exits));

            var terrainCopy = (CellType[])terrain.Clone();
            var carsCopy = (CarSpawnData[])carSpawns.Clone();
            var exitsCopy = (Vector2Int[])exits.Clone();
            width = newWidth;
            height = newHeight;
            cells = terrainCopy;
            cars = carsCopy;
            exitCells = exitsCopy;
        }
    }
}

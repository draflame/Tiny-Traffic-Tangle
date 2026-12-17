using System;
using System.Collections.Generic;
using TTT.Data;
using UnityEngine;

namespace TTT.Editor.LevelPainting
{
    public sealed class LevelDraft : ScriptableObject
    {
        [SerializeField] private string levelId = "level-new";
        [SerializeField] private LevelDifficulty difficulty = LevelDifficulty.Normal;
        [SerializeField] private int width = 7;
        [SerializeField] private int height = 7;
        [SerializeField] private CellType[] terrain = new CellType[49];
        [SerializeField] private CarColorDefinition[] colors = new CarColorDefinition[49];
        [SerializeField] private bool[] exits = new bool[49];

        public string LevelId => levelId;
        public LevelDifficulty Difficulty => difficulty;
        public int Width => width;
        public int Height => height;
        public CellType GetTerrain(Vector2Int cell) => terrain[Index(cell)];
        public CarColorDefinition GetColor(Vector2Int cell) => colors[Index(cell)];
        public bool IsExit(Vector2Int cell) => exits[Index(cell)];
        public bool Contains(Vector2Int cell) => cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;

        private int Index(Vector2Int cell)
        {
            if (!Contains(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
            return cell.x + cell.y * width;
        }

        public void SetMetadata(string id)
        {
            levelId = id;
        }

        public void SetDifficulty(LevelDifficulty value)
        {
            if (!Enum.IsDefined(typeof(LevelDifficulty), value)) throw new ArgumentOutOfRangeException(nameof(value));
            difficulty = value;
        }

        public void Load(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (level.Width < 1 || level.Height < 1 || level.StoredCellCount != (long)level.Width * level.Height)
                throw new ArgumentException("Level terrain length does not match its dimensions.", nameof(level));
            width = level.Width;
            height = level.Height;
            levelId = level.LevelId;
            difficulty = level.Difficulty;
            terrain = new CellType[width * height];
            colors = new CarColorDefinition[terrain.Length];
            exits = new bool[terrain.Length];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    terrain[x + y * width] = level.GetCell(new Vector2Int(x, y));
            var occupied = new HashSet<Vector2Int>();
            foreach (var car in level.Cars)
            {
                if (!Contains(car.Cell) || !occupied.Add(car.Cell) || car.Color == null)
                    throw new ArgumentException("Cars need a color, a unique position, and a cell inside the grid.", nameof(level));
                colors[Index(car.Cell)] = car.Color;
            }
            foreach (var exit in level.ExitCells)
            {
                if (!Contains(exit)) throw new ArgumentException("Level contains an out-of-bounds exit.", nameof(level));
                exits[Index(exit)] = true;
            }
        }

        public bool WouldCropContent(int newWidth, int newHeight)
        {
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    if ((x >= newWidth || y >= newHeight)
                        && (terrain[x + y * width] != CellType.Wall || colors[x + y * width] != null || exits[x + y * width]))
                        return true;
            return false;
        }

        public void Resize(int newWidth, int newHeight)
        {
            if (newWidth < 1 || newHeight < 1) throw new ArgumentOutOfRangeException(nameof(newWidth));
            var count = checked(newWidth * newHeight);
            var newTerrain = new CellType[count];
            var newColors = new CarColorDefinition[count];
            var newExits = new bool[count];
            for (var y = 0; y < Mathf.Min(height, newHeight); y++)
            {
                for (var x = 0; x < Mathf.Min(width, newWidth); x++)
                {
                    var oldIndex = x + y * width;
                    var next = x + y * newWidth;
                    newTerrain[next] = terrain[oldIndex];
                    newColors[next] = colors[oldIndex];
                    newExits[next] = exits[oldIndex];
                }
            }
            width = newWidth;
            height = newHeight;
            terrain = newTerrain;
            colors = newColors;
            exits = newExits;
        }

        public bool Paint(Vector2Int cell, LevelPaintBrush brush, CarColorDefinition color, bool erase = false)
        {
            if (!Contains(cell) || (brush == LevelPaintBrush.Car && color == null && !erase)
                || (brush == LevelPaintBrush.Exit && cell.y != 0 && !erase)) return false;
            var i = Index(cell);
            var oldTerrain = terrain[i];
            var oldColor = colors[i];
            var oldExit = exits[i];
            if (erase)
            {
                colors[i] = null;
                exits[i] = false;
            }
            else
            {
                switch (brush)
                {
                    case LevelPaintBrush.Wall:
                        terrain[i] = CellType.Wall;
                        colors[i] = null;
                        exits[i] = false;
                        break;
                    case LevelPaintBrush.Floor:
                        terrain[i] = CellType.Floor;
                        break;
                    case LevelPaintBrush.Car:
                        terrain[i] = CellType.Floor;
                        colors[i] = color;
                        break;
                    case LevelPaintBrush.EraseCar:
                        colors[i] = null;
                        break;
                    case LevelPaintBrush.Exit:
                        terrain[i] = CellType.Floor;
                        exits[i] = true;
                        break;
                }
            }
            return terrain[i] != oldTerrain || colors[i] != oldColor || exits[i] != oldExit;
        }

        public void WriteTo(LevelData level)
        {
            var cars = new List<CarSpawnData>();
            var exitCells = new List<Vector2Int>();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (colors[Index(cell)] != null) cars.Add(new CarSpawnData(cell, colors[Index(cell)]));
                    if (exits[Index(cell)]) exitCells.Add(cell);
                }
            }
            level.SetLayout(width, height, terrain, cars.ToArray(), exitCells.ToArray());
            var serialized = new UnityEditor.SerializedObject(level);
            serialized.FindProperty("levelId").stringValue = levelId;
            serialized.FindProperty("difficulty").intValue = (int)difficulty;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

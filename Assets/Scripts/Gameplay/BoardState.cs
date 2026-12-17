using System;
using System.Collections.Generic;
using TTT.Data;
using TTT.Validation;
using UnityEngine;

namespace TTT.Gameplay
{
    public sealed class BoardState
    {
        private readonly CellType[] terrain;
        private readonly HashSet<Vector2Int> exits;
        private readonly Dictionary<Vector2Int, CarSpawnData> cars = new Dictionary<Vector2Int, CarSpawnData>();

        public int Width { get; }
        public int Height { get; }
        public int RemainingCarCount => cars.Count;
        public IEnumerable<CarSpawnData> Cars => cars.Values;

        public BoardState(LevelData level)
        {
            var errors = LevelDataValidator.Validate(level);
            if (errors.Count > 0) throw new ArgumentException(string.Join("\n", errors), nameof(level));
            Width = level.Width;
            Height = level.Height;
            terrain = new CellType[Width * Height];
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    terrain[x + y * Width] = level.GetCell(new Vector2Int(x, y));
            exits = new HashSet<Vector2Int>(level.ExitCells);
            foreach (var spawn in level.Cars) cars.Add(spawn.Cell, spawn);
        }

        public bool IsFloor(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height
                && terrain[cell.x + cell.y * Width] == CellType.Floor;
        }

        public bool IsOccupied(Vector2Int cell) => cars.ContainsKey(cell);
        public bool IsExit(Vector2Int cell) => exits.Contains(cell);
        public bool TryGetCar(Vector2Int cell, out CarSpawnData car) => cars.TryGetValue(cell, out car);

        // Call after a future move has been accepted by both board and queue logic.
        public bool RemoveCar(Vector2Int cell) => cars.Remove(cell);

        public bool TryRestoreCar(CarSpawnData car)
        {
            if (car.Color == null || !IsFloor(car.Cell) || IsOccupied(car.Cell)) return false;
            cars.Add(car.Cell, car); return true;
        }

        public bool TrySetColor(Vector2Int cell, CarColorDefinition color)
        {
            if (color == null || !cars.ContainsKey(cell)) return false;
            cars[cell] = new CarSpawnData(cell, color); return true;
        }

        private BoardState(BoardState source)
        {
            Width = source.Width;
            Height = source.Height;
            // Terrain and exits are immutable after construction.
            terrain = source.terrain;
            exits = source.exits;
            foreach (var entry in source.cars) cars.Add(entry.Key, entry.Value);
        }

        public BoardState Clone() => new BoardState(this);
    }
}

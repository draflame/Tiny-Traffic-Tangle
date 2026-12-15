using System.Collections.Generic;
using TTT.Data;
using UnityEngine;

namespace TTT.Validation
{
    public static class LevelDataValidator
    {
        public static List<string> Validate(LevelData level)
        {
            var errors = new List<string>();
            if (level == null)
            {
                errors.Add("Level data is missing.");
                return errors;
            }

            if (string.IsNullOrWhiteSpace(level.LevelId)) errors.Add("Level ID is required.");
            if (level.QueueCapacity < 3) errors.Add("Queue capacity must be at least 3.");
            if (level.Width < 1 || level.Height < 1
                || level.StoredCellCount != (long)level.Width * level.Height)
            {
                errors.Add("Grid dimensions must be positive and terrain length must equal width * height.");
                return errors;
            }

            for (var y = 0; y < level.Height; y++)
            {
                for (var x = 0; x < level.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var type = level.GetCell(cell);
                    if (type != CellType.Floor && type != CellType.Wall)
                        errors.Add($"Unknown terrain type at {cell}.");
                }
            }

            var occupied = new HashSet<Vector2Int>();
            var colorCounts = new Dictionary<CarColorDefinition, int>();
            var cars = level.Cars;
            if (cars.Count == 0) errors.Add("Level requires at least one car.");
            foreach (var car in cars)
            {
                if (!occupied.Add(car.Cell)) errors.Add($"Cars overlap at {car.Cell}.");
                if (!level.Contains(car.Cell) || level.GetCell(car.Cell) != CellType.Floor)
                    errors.Add($"Car at {car.Cell} must be on a floor cell.");
                if (car.Color == null)
                {
                    errors.Add($"Car at {car.Cell} requires a color definition.");
                    continue;
                }

                colorCounts.TryGetValue(car.Color, out var count);
                colorCounts[car.Color] = count + 1;
            }

            foreach (var entry in colorCounts)
            {
                if (entry.Value % 3 != 0)
                    errors.Add($"Color '{entry.Key.name}' has {entry.Value} cars. Expected a multiple of 3.");
            }

            var exits = new HashSet<Vector2Int>();
            if (level.ExitCells.Count == 0) errors.Add("Level requires at least one exit.");
            foreach (var exit in level.ExitCells)
            {
                if (!exits.Add(exit)) errors.Add($"Duplicate exit at {exit}.");
                if (!level.Contains(exit) || exit.y != 0 || level.GetCell(exit) != CellType.Floor)
                    errors.Add($"Exit at {exit} must be a floor cell on the bottom row (y = 0).");
            }

            return errors;
        }
    }
}

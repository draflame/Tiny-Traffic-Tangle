using System;
using System.Collections.Generic;
using TTT.Data;
using UnityEngine;

namespace TTT.Gameplay
{
    public sealed class QueueState
    {
        private readonly List<CarSpawnData> cars = new List<CarSpawnData>();
        public int Capacity { get; }
        public int Count => cars.Count;
        public bool IsFull => Count == Capacity;
        public IReadOnlyList<CarSpawnData> Cars { get; }

        public QueueState(int capacity)
        {
            if (capacity < 3) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
            Cars = cars.AsReadOnly();
        }

        public QueueState Clone()
        {
            var copy = new QueueState(Capacity);
            copy.cars.AddRange(cars);
            return copy;
        }

        public bool TryGetCar(Vector2Int cell, out CarSpawnData car)
        {
            var index = cars.FindIndex(c => c.Cell == cell);
            car = index >= 0 ? cars[index] : default; return index >= 0;
        }

        public bool RemoveCar(Vector2Int cell)
        {
            var index = cars.FindIndex(c => c.Cell == cell);
            if (index < 0) return false;
            cars.RemoveAt(index); return true;
        }

        public bool TryInsert(CarSpawnData car, out QueueInsertResult result)
        {
            result = null;
            if (car.Color == null || IsFull || cars.Exists(item => item.Cell == car.Cell)) return false;
            var lastSameColor = cars.FindLastIndex(item => item.Color == car.Color);
            var index = lastSameColor >= 0 ? lastSameColor + 1 : cars.Count;
            cars.Insert(index, car);
            var beforeMatch = cars.ToArray();
            var matching = cars.FindAll(item => item.Color == car.Color);
            var matched = Array.Empty<CarSpawnData>();
            if (matching.Count == 3)
            {
                matched = matching.ToArray();
                cars.RemoveAll(item => item.Color == car.Color);
            }
            result = new QueueInsertResult(index, beforeMatch, matched, cars.ToArray());
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using TTT.Data;
using UnityEngine;

namespace TTT.Gameplay.Boosters
{
    public sealed class CarTransitRecord
    {
        public CarSpawnData Car { get; }
        public long Order { get; }
        public IReadOnlyList<Vector2Int> Path { get; }
        public CarTransitRecord(CarSpawnData car, long order, IReadOnlyList<Vector2Int> path)
        {
            Car = car; Order = order;
            var copy = new Vector2Int[path.Count]; for (var i = 0; i < path.Count; i++) copy[i] = path[i];
            Path = Array.AsReadOnly(copy);
        }
    }
}

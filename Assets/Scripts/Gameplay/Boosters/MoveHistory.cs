using System.Collections.Generic;
using System.Linq;
using TTT.Data;
using UnityEngine;

namespace TTT.Gameplay.Boosters
{
    public sealed class MoveHistory
    {
        private readonly Dictionary<Vector2Int, CarTransitRecord> transit = new Dictionary<Vector2Int, CarTransitRecord>();
        private readonly List<Vector2Int> undo = new List<Vector2Int>();
        private long order;
        public CarTransitRecord LastUndo => undo.Count > 0 && transit.TryGetValue(undo[undo.Count - 1], out var record) ? record : null;
        public CarTransitRecord[] ReturnOrder => transit.Values.OrderByDescending(r => r.Order).ToArray();
        public void Record(CarSpawnData car, IReadOnlyList<Vector2Int> path, QueueInsertResult result)
        {
            transit[car.Cell] = new CarTransitRecord(car, ++order, path);
            undo.Add(car.Cell);
            if (result.MatchedCars.Count == 0) return;
            foreach (var matched in result.MatchedCars) transit.Remove(matched.Cell);
            undo.Clear();
        }
        public void Remove(Vector2Int cell) { transit.Remove(cell); undo.Remove(cell); }
        public void ClearUndo() => undo.Clear();
        public MoveHistory Clone()
        {
            var copy = new MoveHistory { order = order };
            foreach (var pair in transit) copy.transit.Add(pair.Key, pair.Value);
            copy.undo.AddRange(undo); return copy;
        }
    }
}

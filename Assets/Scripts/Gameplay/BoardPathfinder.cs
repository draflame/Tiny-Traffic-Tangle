using System;
using System.Collections.Generic;
using UnityEngine;

namespace TTT.Gameplay
{
    public sealed class BoardPathfinder
    {
        // Prefer a direct route down when several shortest routes exist.
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up
        };

        public bool TryFindPath(BoardState board, Vector2Int start, out List<Vector2Int> path)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            path = new List<Vector2Int>();
            if (!board.TryGetCar(start, out _)) return false;

            var frontier = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            frontier.Enqueue(start);
            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();
                if (board.IsExit(current))
                {
                    for (var cell = current; cell != start; cell = previous[cell]) path.Add(cell);
                    path.Add(start);
                    path.Reverse();
                    return true;
                }

                foreach (var direction in Directions)
                {
                    var next = current + direction;
                    if (!board.IsFloor(next) || board.IsOccupied(next) || previous.ContainsKey(next)) continue;
                    previous.Add(next, current);
                    frontier.Enqueue(next);
                }
            }

            return false;
        }
    }
}

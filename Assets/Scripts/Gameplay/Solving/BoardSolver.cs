using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TTT.Gameplay.Solving
{
    public sealed class BoardSolver
    {
        public const int DefaultSearchLimit = 200000;
        public BoardSolveResult Solve(BoardState initialBoard, QueueState initialQueue, int maxStates = DefaultSearchLimit,
            Func<int, bool> shouldCancel = null)
        {
            if (maxStates < 1) throw new ArgumentOutOfRangeException(nameof(maxStates));
            if (initialBoard.RemainingCarCount == 0 && initialQueue.Count == 0)
                return new BoardSolveResult(BoardSolveStatus.Solvable, 1);
            if (initialQueue.IsFull) return new BoardSolveResult(BoardSolveStatus.Unsolvable, 1);
            var cars = initialBoard.Cars.OrderBy(c => c.Cell.y).ThenBy(c => c.Cell.x).ToArray();
            var start = new BoardSearchFrame(initialBoard.Clone(), initialQueue.Clone(), new string('1', cars.Length));
            var stack = new Stack<BoardSearchFrame>(); stack.Push(start);
            // With this fixed initial queue, a removed-car set determines all color counts modulo 3.
            var visited = new HashSet<string> { start.Remaining };
            var pathfinder = new BoardPathfinder();
            var iterations = 0;
            while (stack.Count > 0)
            {
                if (iterations++ % 64 == 0 && shouldCancel != null && shouldCancel(visited.Count))
                    return new BoardSolveResult(BoardSolveStatus.Cancelled, visited.Count);
                if (visited.Count >= maxStates) return new BoardSolveResult(BoardSolveStatus.SearchLimitReached, visited.Count);
                var frame = stack.Peek();
                if (frame.NextCar == cars.Length) { stack.Pop(); continue; }
                var index = frame.NextCar++;
                if (frame.Remaining[index] == '0') continue;
                var remaining = frame.Remaining.ToCharArray(); remaining[index] = '0';
                var key = new string(remaining);
                if (visited.Contains(key) || !pathfinder.TryFindPath(frame.Board, cars[index].Cell, out _)) continue;
                var queue = frame.Queue.Clone();
                if (!queue.TryInsert(cars[index], out _) || queue.IsFull) continue;
                var board = frame.Board.Clone(); board.RemoveCar(cars[index].Cell);
                var next = new BoardSearchFrame(board, queue, key, frame, cars[index].Cell);
                visited.Add(key);
                if (board.RemainingCarCount == 0 && queue.Count == 0)
                {
                    var moves = new List<Vector2Int>();
                    for (var current = next; current.Parent != null; current = current.Parent) moves.Add(current.Move);
                    moves.Reverse();
                    return new BoardSolveResult(BoardSolveStatus.Solvable, visited.Count, moves.ToArray());
                }
                stack.Push(next);
            }
            return new BoardSolveResult(BoardSolveStatus.Unsolvable, visited.Count);
        }
    }
}

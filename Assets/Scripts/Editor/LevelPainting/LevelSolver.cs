using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data;
using TTT.Gameplay;
using TTT.Validation;
using UnityEngine;

namespace TTT.Editor.LevelPainting
{
    public sealed class LevelSolver
    {
        public const int DefaultSearchLimit = 200000;

        private sealed class SearchFrame
        {
            public readonly BoardState Board;
            public readonly QueueState Queue;
            public readonly string Remaining;
            public readonly SearchFrame Parent;
            public readonly Vector2Int Move;
            public int NextCar;

            public SearchFrame(BoardState board, QueueState queue, string remaining,
                SearchFrame parent = null, Vector2Int move = default)
            {
                Board = board;
                Queue = queue;
                Remaining = remaining;
                Parent = parent;
                Move = move;
            }
        }

        public LevelSolvabilityResult Solve(LevelData level, int maxStates = DefaultSearchLimit,
            Func<int, bool> shouldCancel = null)
        {
            if (maxStates < 1) throw new ArgumentOutOfRangeException(nameof(maxStates));
            var errors = LevelDataValidator.Validate(level);
            if (errors.Count > 0)
                return new LevelSolvabilityResult(LevelSolvabilityStatus.Invalid, string.Join("\n", errors), 0);

            var cars = level.Cars.ToArray();
            var start = new SearchFrame(new BoardState(level), new QueueState(GameRules.QueueCapacity), new string('1', cars.Length));
            var stack = new Stack<SearchFrame>();
            stack.Push(start);
            // For a fixed removed-car set, queue color counts are fixed modulo 3.
            // Queue group order changes slot positions but never future legal matches or capacity.
            var visited = new HashSet<string> { start.Remaining };
            var pathfinder = new BoardPathfinder();
            var iterations = 0;
            while (stack.Count > 0)
            {
                if (iterations++ % 64 == 0 && shouldCancel != null && shouldCancel(visited.Count))
                    return new LevelSolvabilityResult(LevelSolvabilityStatus.Cancelled,
                        "Check cancelled. Save requires a confirmed winning sequence.", visited.Count);
                if (visited.Count >= maxStates)
                    return new LevelSolvabilityResult(LevelSolvabilityStatus.SearchLimitReached,
                        $"No result within {maxStates:N0} states. Increase the search limit and check again.", visited.Count);

                var frame = stack.Peek();
                if (frame.NextCar == cars.Length)
                {
                    stack.Pop();
                    continue;
                }
                var index = frame.NextCar++;
                if (frame.Remaining[index] == '0') continue;
                var remaining = frame.Remaining.ToCharArray();
                remaining[index] = '0';
                var key = new string(remaining);
                if (visited.Contains(key) || !pathfinder.TryFindPath(frame.Board, cars[index].Cell, out _)) continue;
                var queue = frame.Queue.Clone();
                if (!queue.TryInsert(cars[index], out _) || queue.IsFull) continue;
                var board = frame.Board.Clone();
                board.RemoveCar(cars[index].Cell);
                var next = new SearchFrame(board, queue, key, frame, cars[index].Cell);
                visited.Add(key);
                if (board.RemainingCarCount == 0 && queue.Count == 0)
                {
                    var moves = new List<Vector2Int>();
                    for (var current = next; current.Parent != null; current = current.Parent) moves.Add(current.Move);
                    moves.Reverse();
                    return new LevelSolvabilityResult(LevelSolvabilityStatus.Solvable,
                        $"Solvable in {moves.Count} moves. Explored {visited.Count:N0} states.", visited.Count, moves.ToArray());
                }
                stack.Push(next);
            }
            return new LevelSolvabilityResult(LevelSolvabilityStatus.Unsolvable,
                "No winning sequence exists with the current paths, colors and queue capacity.", visited.Count);
        }
    }
}

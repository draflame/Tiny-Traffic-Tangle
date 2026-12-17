using System;
using System.Linq;
using TTT.Data;
using TTT.Gameplay;
using TTT.Gameplay.Solving;
using TTT.Validation;

namespace TTT.Editor.LevelPainting
{
    public sealed class LevelSolver
    {
        public const int DefaultSearchLimit = BoardSolver.DefaultSearchLimit;
        public LevelSolvabilityResult Solve(LevelData level, int maxStates = DefaultSearchLimit,
            Func<int, bool> shouldCancel = null)
        {
            var errors = LevelDataValidator.Validate(level);
            if (errors.Count > 0) return new LevelSolvabilityResult(LevelSolvabilityStatus.Invalid, string.Join("\n", errors), 0);
            var result = new BoardSolver().Solve(new BoardState(level), new QueueState(GameRules.QueueCapacity), maxStates, shouldCancel);
            var status = (LevelSolvabilityStatus)Enum.Parse(typeof(LevelSolvabilityStatus), result.Status.ToString());
            var message = result.IsSolvable ? $"Solvable in {result.Solution.Count} moves. Explored {result.ExploredStates:N0} states."
                : status == LevelSolvabilityStatus.Unsolvable ? "No winning sequence exists with the current paths, colors and queue capacity."
                : status == LevelSolvabilityStatus.Cancelled ? "Check cancelled. Save requires a confirmed winning sequence."
                : $"No result within {maxStates:N0} states. Increase the search limit and check again.";
            return new LevelSolvabilityResult(status, message, result.ExploredStates, result.Solution.ToArray());
        }
    }
}

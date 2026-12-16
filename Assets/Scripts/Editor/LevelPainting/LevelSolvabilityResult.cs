using System;
using System.Collections.Generic;
using UnityEngine;

namespace TTT.Editor.LevelPainting
{
    public sealed class LevelSolvabilityResult
    {
        public LevelSolvabilityStatus Status { get; }
        public string Message { get; }
        public int ExploredStates { get; }
        public IReadOnlyList<Vector2Int> Solution { get; }
        public bool IsSolvable => Status == LevelSolvabilityStatus.Solvable;
        internal string DraftSnapshot { get; set; }

        internal LevelSolvabilityResult(LevelSolvabilityStatus status, string message, int explored,
            Vector2Int[] solution = null)
        {
            Status = status;
            Message = message;
            ExploredStates = explored;
            Solution = Array.AsReadOnly(solution ?? Array.Empty<Vector2Int>());
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TTT.Gameplay.Solving
{
    public sealed class BoardSolveResult
    {
        public BoardSolveStatus Status { get; }
        public int ExploredStates { get; }
        public IReadOnlyList<Vector2Int> Solution { get; }
        public bool IsSolvable => Status == BoardSolveStatus.Solvable;
        public BoardSolveResult(BoardSolveStatus status, int explored, Vector2Int[] solution = null)
        { Status = status; ExploredStates = explored; Solution = Array.AsReadOnly(solution ?? Array.Empty<Vector2Int>()); }
    }
}

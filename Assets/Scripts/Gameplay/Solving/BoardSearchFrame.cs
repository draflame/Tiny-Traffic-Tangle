using UnityEngine;

namespace TTT.Gameplay.Solving
{
    internal sealed class BoardSearchFrame
    {
        public readonly BoardState Board;
        public readonly QueueState Queue;
        public readonly string Remaining;
        public readonly BoardSearchFrame Parent;
        public readonly Vector2Int Move;
        public int NextCar;
        public BoardSearchFrame(BoardState board, QueueState queue, string remaining, BoardSearchFrame parent = null, Vector2Int move = default)
        { Board = board; Queue = queue; Remaining = remaining; Parent = parent; Move = move; }
    }
}

using System.Collections.Generic;
using TTT.Data;
using TTT.Gameplay.Boosters;
using UnityEngine;

namespace TTT.Gameplay
{
    public sealed class GameSession
    {
        public string RewardRunId { get; private set; } = System.Guid.NewGuid().ToString("N");
        public BoardState Board { get; private set; }
        public QueueState Queue { get; private set; }
        public MoveHistory History { get; private set; }
        public BoardInteractionState Phase { get; private set; }
        public int Revision { get; private set; }
        public GameSession(LevelData level) { Board = new BoardState(level); Queue = new QueueState(GameRules.QueueCapacity); History = new MoveHistory(); }
        private GameSession() { }
        public GameSession Clone() => new GameSession { RewardRunId = RewardRunId, Board = Board.Clone(), Queue = Queue.Clone(), History = History.Clone(), Phase = Phase, Revision = Revision };
        public void SetPhase(BoardInteractionState phase) => Phase = phase;
        public bool TryMove(Vector2Int cell, IReadOnlyList<Vector2Int> path, out QueueInsertResult result)
        {
            result = null;
            if (path == null || path.Count == 0 || path[0] != cell || !Board.IsExit(path[path.Count - 1])) return false;
            for (var i = 1; i < path.Count; i++)
                if (!Board.IsFloor(path[i]) || Board.IsOccupied(path[i]) || (path[i] - path[i - 1]).sqrMagnitude != 1) return false;
            if (Phase != BoardInteractionState.Ready || !Board.TryGetCar(cell, out var car) || !Queue.TryInsert(car, out result)) return false;
            Board.RemoveCar(cell); History.Record(car, path, result); Revision++; return true;
        }
        public bool Commit(BoosterActionPlan plan)
        {
            if (plan.Source != this || plan.Revision != Revision) return false;
            Board = plan.Next.Board; Queue = plan.Next.Queue; History = plan.Next.History; Revision++; return true;
        }
        public BoardInteractionState Evaluate() => Board.RemainingCarCount == 0 && Queue.Count == 0
            ? BoardInteractionState.Won : Queue.IsFull ? BoardInteractionState.Lost : BoardInteractionState.Ready;
    }
}

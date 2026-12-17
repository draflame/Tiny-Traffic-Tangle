using System;
using System.Diagnostics;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Gameplay.Solving;

namespace TTT.Gameplay.Boosters
{
    public sealed class ShuffleBooster : IBoosterAction
    {
        private readonly Random random;
        public ShuffleBooster(Random random = null) { this.random = random ?? new Random(); }
        public BoosterType Type => BoosterType.Shuffle;
        public bool CanUse(GameSession session, out string reason)
        {
            reason = null;
            if (session.Queue.IsFull) reason = "Khay đầy; dùng Undo hoặc Magnet để cứu khay.";
            else if (session.Board.Cars.Select(c => c.Color).Distinct().Count() < 2) reason = "Cần ít nhất hai màu trên bàn.";
            else if (!session.Board.Cars.Any(c => new BoardPathfinder().TryFindPath(session.Board, c.Cell, out _))) reason = "Không có đường ra để xáo màu hữu ích.";
            return reason == null;
        }
        public bool TryPlan(GameSession session, BoosterRulesConfig rules, out BoosterActionPlan plan, out string reason)
        {
            plan = null;
            if (!CanUse(session, out reason)) return false;
            var watch = Stopwatch.StartNew();
            var cars = session.Board.Cars.OrderBy(c => c.Cell.y).ThenBy(c => c.Cell.x).ToArray();
            for (var attempt = 0; attempt < rules.ShuffleAttempts && watch.ElapsedMilliseconds < rules.ShuffleTimeBudgetMs; attempt++)
            {
                var colors = cars.Select(c => c.Color).ToArray();
                for (var i = colors.Length - 1; i > 0; i--)
                { var j = random.Next(i + 1); var temp = colors[i]; colors[i] = colors[j]; colors[j] = temp; }
                if (cars.Select((c, i) => c.Color == colors[i]).All(same => same)) continue;
                var next = session.Clone();
                for (var i = 0; i < cars.Length; i++) next.Board.TrySetColor(cars[i].Cell, colors[i]);
                var result = new BoardSolver().Solve(next.Board, next.Queue, rules.ShuffleSearchLimit,
                    _ => watch.ElapsedMilliseconds >= rules.ShuffleTimeBudgetMs);
                if (!result.IsSolvable) continue;
                plan = new BoosterActionPlan(Type, session, next, affected: next.Board.Cars.ToArray());
                return true;
            }
            reason = "Chưa tìm được bố cục có lời giải trong giới hạn. Bạn chưa mất lượt.";
            return false;
        }
    }
}

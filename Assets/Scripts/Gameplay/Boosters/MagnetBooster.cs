using System.Collections.Generic;
using System.Linq;
using TTT.Data;
using TTT.Data.Boosters;

namespace TTT.Gameplay.Boosters
{
    public sealed class MagnetBooster : IBoosterAction
    {
        public BoosterType Type => BoosterType.Magnet;
        private CarSpawnData[] Select(GameSession session)
        {
            var all = session.Queue.Cars.Concat(session.Board.Cars.OrderBy(c => c.Cell.y).ThenBy(c => c.Cell.x)).ToArray();
            var color = all.GroupBy(c => c.Color).Where(g => g.Count() >= 3)
                .OrderByDescending(g => session.Queue.Cars.Count(c => c.Color == g.Key)).FirstOrDefault()?.Key;
            return color == null ? new CarSpawnData[0] : all.Where(c => c.Color == color).Take(3).ToArray();
        }
        public bool CanUse(GameSession session, out string reason)
        { reason = Select(session).Length == 3 ? null : "Không có bộ ba cùng màu."; return reason == null; }
        public bool TryPlan(GameSession session, BoosterRulesConfig rules, out BoosterActionPlan plan, out string reason)
        {
            plan = null; var selected = Select(session);
            reason = selected.Length == 3 ? null : "Không có bộ ba cùng màu.";
            if (reason != null) return false;
            var next = session.Clone();
            foreach (var car in selected)
            { next.Board.RemoveCar(car.Cell); next.Queue.RemoveCar(car.Cell); next.History.Remove(car.Cell); }
            next.History.ClearUndo();
            plan = new BoosterActionPlan(Type, session, next, affected: selected); return true;
        }
    }
}

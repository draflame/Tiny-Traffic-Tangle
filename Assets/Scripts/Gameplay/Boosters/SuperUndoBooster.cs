using TTT.Data.Boosters;

namespace TTT.Gameplay.Boosters
{
    public sealed class SuperUndoBooster : IBoosterAction
    {
        public BoosterType Type => BoosterType.SuperUndo;
        public bool CanUse(GameSession session, out string reason)
        { reason = session.Queue.Count == 0 ? "Khay đang trống." : null; return reason == null; }
        public bool TryPlan(GameSession session, BoosterRulesConfig rules, out BoosterActionPlan plan, out string reason)
        {
            plan = null;
            if (!CanUse(session, out reason)) return false;
            var records = session.History.ReturnOrder;
            if (records.Length != session.Queue.Count) { reason = "Thiếu lịch sử trả xe."; return false; }
            return ReturnBoosterPlanner.TryPlan(Type, session, records, out plan, out reason);
        }
    }
}

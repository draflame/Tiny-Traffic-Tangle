using TTT.Data.Boosters;

namespace TTT.Gameplay.Boosters
{
    public sealed class UndoBooster : IBoosterAction
    {
        public BoosterType Type => BoosterType.Undo;
        public bool CanUse(GameSession session, out string reason)
        { reason = session.History.LastUndo == null ? "Không có lượt hợp lệ để hoàn tác." : null; return reason == null; }
        public bool TryPlan(GameSession session, BoosterRulesConfig rules, out BoosterActionPlan plan, out string reason)
        {
            plan = null;
            return CanUse(session, out reason) && ReturnBoosterPlanner.TryPlan(Type, session,
                new[] { session.History.LastUndo }, out plan, out reason);
        }
    }
}

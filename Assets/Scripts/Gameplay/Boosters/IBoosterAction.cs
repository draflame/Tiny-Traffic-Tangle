using TTT.Data.Boosters;

namespace TTT.Gameplay.Boosters
{
    public interface IBoosterAction
    {
        BoosterType Type { get; }
        bool CanUse(GameSession session, out string reason);
        bool TryPlan(GameSession session, BoosterRulesConfig rules, out BoosterActionPlan plan, out string reason);
    }
}

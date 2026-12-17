using System.Collections;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;

namespace TTT.Presentation.Boosters
{
    public interface IBoosterAnimation
    {
        IEnumerator Play(BoosterActionPlan plan, BoardInteractionController controller);
        void Cancel();
    }
}

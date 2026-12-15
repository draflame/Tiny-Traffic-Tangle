using TTT.Gameplay;
using UnityEngine;

namespace TTT.UI
{
    [DisallowMultipleComponent]
    public sealed class LevelResultPresenter : MonoBehaviour
    {
        [SerializeField] private BoardInteractionController controller;
        [SerializeField] private LevelResultView view;

        private void OnEnable()
        {
            if (controller == null || view == null) return;
            controller.RunStateChanged += Refresh;
            view.ReplayRequested += Replay;
            Refresh(controller.RunState);
        }

        private void OnDisable()
        {
            if (controller != null) controller.RunStateChanged -= Refresh;
            if (view != null) view.ReplayRequested -= Replay;
        }

        private void Refresh(BoardInteractionState state)
        {
            switch (state)
            {
                case BoardInteractionState.Won:
                    view.ShowWin();
                    break;
                case BoardInteractionState.Lost:
                    view.ShowLoss();
                    break;
                default:
                    view.Hide();
                    break;
            }
        }

        private void Replay() => controller.RestartBoard();
    }
}

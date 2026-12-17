using TTT.Gameplay;
using TTT.Level;
using UnityEngine;

namespace TTT.UI
{
    [DisallowMultipleComponent]
    public sealed class LevelResultPresenter : MonoBehaviour
    {
        [SerializeField] private BoardInteractionController controller;
        [SerializeField] private LevelResultView view;
        [SerializeField] private LevelCatalogLoader levelLoader;

        private void OnEnable()
        {
            if (controller == null || view == null) return;
            controller.RunStateChanged += Refresh;
            view.ReplayRequested += Replay;
            view.NextLevelRequested += NextLevel;
            Refresh(controller.RunState);
        }

        private void OnDisable()
        {
            if (controller != null) controller.RunStateChanged -= Refresh;
            if (view != null)
            {
                view.ReplayRequested -= Replay;
                view.NextLevelRequested -= NextLevel;
            }
        }

        private void Refresh(BoardInteractionState state)
        {
            switch (state)
            {
                case BoardInteractionState.Won:
                    view.ShowWin(levelLoader != null);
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

        private void NextLevel()
        {
            if (controller == null || controller.RunState != BoardInteractionState.Won || levelLoader == null) return;
            if (levelLoader.IsLastLevel)
            {
                view.ShowAllLevelsCompleted();
                return;
            }
            if (!levelLoader.TryLoadLevel(levelLoader.CurrentLevelIndex + 1, out var error))
            {
                Debug.LogWarning(error, this);
                view.ShowNextLevelError();
            }
        }
    }
}

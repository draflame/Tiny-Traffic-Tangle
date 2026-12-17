using TMPro;
using TTT.Data.Navigation;
using TTT.Gameplay.Economy;
using TTT.Navigation;
using TTT.UI.Lives;
using UnityEngine;
namespace TTT.UI.Menu
{
    public sealed class MenuView : MonoBehaviour
    {
        [SerializeField] private SceneFlowConfig config;
        [SerializeField] private SceneFlowController flow;
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private TMP_Text levelText, messageText;
        [SerializeField] private LivesView livesView;
        private void OnEnable()
        {
            playButton.onClick.AddListener(Play); flow.Changed += Refresh;
            if (EconomyHost.Instance?.Lives != null) EconomyHost.Instance.Lives.Changed += Refresh;
            if (EconomyHost.Instance?.Progress != null) EconomyHost.Instance.Progress.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            playButton.onClick.RemoveListener(Play); flow.Changed -= Refresh;
            if (EconomyHost.Instance?.Lives != null) EconomyHost.Instance.Lives.Changed -= Refresh;
            if (EconomyHost.Instance?.Progress != null) EconomyHost.Instance.Progress.Changed -= Refresh;
        }
        private void Play()
        {
            if (EconomyHost.Instance?.Lives.Current <= 0) { livesView.Open(); return; }
            flow.TryPlayProgress(); Refresh();
        }
        private void Refresh()
        {
            var progress = EconomyHost.Instance?.Progress;
            var index = -1; var allCompleted = false; var reason = "Level progress is unavailable.";
            var available = progress != null && progress.TryGetPlayLevel(config != null ? config.Catalog : null, out index, out allCompleted, out reason);
            levelText.text = available ? (allCompleted ? "REPLAY LEVEL " : "LEVEL ") + (index + 1) : "NO LEVELS";
            playButton.interactable = !flow.IsLoading && available;
            messageText.text = !string.IsNullOrEmpty(flow.Message) ? flow.Message
                : !available ? reason : allCompleted ? "All levels complete!" : "";
        }
    }
}

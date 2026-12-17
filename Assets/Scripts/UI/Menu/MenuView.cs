using TMPro;
using TTT.Data.Navigation;
using TTT.Gameplay.Economy;
using TTT.Navigation;
using TTT.Persistence;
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
            Refresh();
        }
        private void OnDisable()
        {
            playButton.onClick.RemoveListener(Play); flow.Changed -= Refresh;
            if (EconomyHost.Instance?.Lives != null) EconomyHost.Instance.Lives.Changed -= Refresh;
        }
        private void Play()
        {
            if (EconomyHost.Instance?.Lives.Current <= 0) { livesView.Open(); return; }
            flow.TryPlay(LevelProgressStore.Read(config.Catalog)); Refresh();
        }
        private void Refresh()
        {
            levelText.text = "LEVEL " + (LevelProgressStore.Read(config.Catalog) + 1);
            playButton.interactable = !flow.IsLoading && config.Catalog != null && config.Catalog.Count > 0;
            messageText.text = flow.Message;
        }
    }
}

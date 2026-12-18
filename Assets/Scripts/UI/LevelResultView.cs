using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using TTT.Data.UI;
using TTT.UI.Animation;

namespace TTT.UI
{
    [DisallowMultipleComponent]
    public sealed class LevelResultView : MonoBehaviour
    {
        [SerializeField] private GameObject resultRoot;
        [SerializeField] private UIPanelTween popup;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private UnityEngine.UI.Button replayButton;
        [SerializeField] private UnityEngine.UI.Button nextLevelButton;
        [SerializeField] private UnityEngine.UI.Button homeButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private UnityEngine.UI.Image ribbonImage, illustrationImage;
        [SerializeField] private UnityEngine.UI.Image ribbonFill;
        [SerializeField] private ResultVisualConfig visualConfig;
        [SerializeField] private RectTransform panel;
        [SerializeField] private RectTransform panelShadow;
        [Header("Panel Artwork")]
        [SerializeField] private UnityEngine.UI.Image panelBackground;
        [SerializeField] private UnityEngine.UI.Image panelFill;
        [SerializeField] private Color winFillColor = new Color(1f, .94f, .8f);
        [SerializeField] private Color loseFillColor = new Color(.48f, .82f, .96f);
        [SerializeField] private Sprite winPanel;
        [SerializeField] private Sprite losePanel;
        [SerializeField, Min(0f)] private float verticalMargin = 100f;
        [SerializeField, Min(1f)] private float maxPanelWidth = 880f;
        [SerializeField, Min(0f)] private float horizontalMargin = 48f;
        [SerializeField] private Color winColor = new Color(0.45f, 0.95f, 0.65f);
        [SerializeField] private Color loseColor = new Color(1f, 0.64f, 0.5f);

        public bool IsVisible => popup != null ? popup.IsOpen : resultRoot != null && resultRoot.activeSelf;
        public event Action ReplayRequested;
        public event Action NextLevelRequested;
        public event Action HomeRequested;
        private bool won, nextAvailable, navigationBusy;
        private bool progressionAllowed = true;

        private void OnEnable()
        {
            if (replayButton != null) replayButton.onClick.AddListener(RequestReplay);
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(RequestNextLevel);
            if (homeButton != null) homeButton.onClick.AddListener(RequestHome);
        }

        private void OnDisable()
        {
            if (replayButton != null) replayButton.onClick.RemoveListener(RequestReplay);
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(RequestNextLevel);
            if (homeButton != null) homeButton.onClick.RemoveListener(RequestHome);
        }

        private void RequestReplay() { if (!navigationBusy && (!won || progressionAllowed)) ReplayRequested?.Invoke(); }
        private void RequestNextLevel() { if (!navigationBusy && won && nextAvailable && progressionAllowed) NextLevelRequested?.Invoke(); }
        private void RequestHome() { if (!navigationBusy && (!won || progressionAllowed)) HomeRequested?.Invoke(); }
        public void SetProgressionAllowed(bool allowed) { progressionAllowed = allowed; RefreshButtons(); }
        public void SetNavigationBusy(bool busy) { navigationBusy = busy; RefreshButtons(); }
        public void ShowNavigationError(string text) { if (statusText != null) statusText.text = text; }
        private void RefreshButtons()
        {
            SetButtonVisible(replayButton, !navigationBusy && (!won || progressionAllowed));
            SetButtonVisible(homeButton, !navigationBusy && (!won || progressionAllowed));
            SetButtonVisible(nextLevelButton, !navigationBusy && won && nextAvailable && progressionAllowed);
        }

        private static void SetButtonVisible(UnityEngine.UI.Button button, bool visible)
        {
            if (button == null) return;
            if (!visible && EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null && selected.transform.IsChildOf(button.transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }
            button.interactable = true;
            button.gameObject.SetActive(visible);
        }

        private void OnRectTransformDimensionsChange() => UpdatePanelWidth();

        private void UpdatePanelWidth()
        {
            if (panel == null || resultRoot == null) return;
            var available = ((RectTransform)resultRoot.transform).rect.width - horizontalMargin * 2f;
            var width = Mathf.Clamp(available, 1f, maxPanelWidth);
            if (panelBackground != null && panelBackground.sprite != null)
            {
                var sprite = panelBackground.sprite;
                var aspect = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
                var availableHeight = Mathf.Max(1f, ((RectTransform)resultRoot.transform).rect.height - verticalMargin * 2f);
                width = Mathf.Min(width, availableHeight / aspect);
                var size = new Vector2(width, width * aspect);
                if (panel.sizeDelta != size) panel.sizeDelta = size;
            }
            else panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (panelShadow != null) panelShadow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        public void ShowWin(bool showNextLevel = true)
        {
            Show("WIN", "Parking lot cleared!", winColor, showNextLevel);
        }

        public void ShowAllLevelsCompleted()
        {
            Show("WIN", "All levels complete!", winColor);
        }

        public void ShowNextLevelError()
        {
            Show("WIN", "Could not load the next level. Please try again.", winColor, true);
        }

        public void ShowLoss()
        {
            Show("LOSE", "Queue full. Try a booster or revive!", loseColor, isWin: false);
        }

        private void Show(string heading, string description, Color accent, bool showNextLevel = false, bool isWin = true)
        {
            won = isWin; nextAvailable = showNextLevel;
            if (panelBackground != null)
            {
                var artwork = visualConfig != null ? visualConfig.Frame(isWin) : isWin ? winPanel : losePanel;
                if (artwork != null) panelBackground.sprite = artwork;
            }
            if (panelFill != null) panelFill.color = visualConfig != null ? visualConfig.Background(isWin) : isWin ? winFillColor : loseFillColor;
            if (visualConfig != null)
            {
                if (ribbonImage != null) ribbonImage.sprite = visualConfig.Ribbon(isWin);
                if (ribbonFill != null) ribbonFill.color = visualConfig.RibbonBackground(isWin);
                if (illustrationImage != null) illustrationImage.sprite = visualConfig.Illustration(isWin);
                if (visualConfig.Font != null && title.font != visualConfig.Font) title.font = visualConfig.Font;
                if (visualConfig.Font != null && message.font != visualConfig.Font) message.font = visualConfig.Font;
            }
            title.text = heading;
            title.color = accent;
            message.text = description;
            if (statusText != null) statusText.text = "";
            RefreshButtons();
            UpdatePanelWidth();
            if (popup != null) popup.Open(); else resultRoot.SetActive(true);
            var selected = showNextLevel && nextLevelButton != null ? nextLevelButton : replayButton;
            if (EventSystem.current != null && selected != null && selected.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(selected.gameObject);
        }

        public void Hide()
        {
            if (EventSystem.current != null && resultRoot != null
                && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(resultRoot.transform))
                EventSystem.current.SetSelectedGameObject(null);
            if (popup != null) popup.Close(); else if (resultRoot != null) resultRoot.SetActive(false);
        }
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TTT.UI
{
    [DisallowMultipleComponent]
    public sealed class LevelResultView : MonoBehaviour
    {
        [SerializeField] private GameObject resultRoot;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private UnityEngine.UI.Button replayButton;
        [SerializeField] private UnityEngine.UI.Button nextLevelButton;
        [SerializeField] private RectTransform panel;
        [SerializeField] private RectTransform panelShadow;
        [SerializeField, Min(1f)] private float maxPanelWidth = 880f;
        [SerializeField, Min(0f)] private float horizontalMargin = 48f;
        [SerializeField] private Color winColor = new Color(0.45f, 0.95f, 0.65f);
        [SerializeField] private Color loseColor = new Color(1f, 0.64f, 0.5f);

        public bool IsVisible => resultRoot != null && resultRoot.activeSelf;
        public event Action ReplayRequested;
        public event Action NextLevelRequested;

        private void OnEnable()
        {
            if (replayButton != null) replayButton.onClick.AddListener(RequestReplay);
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(RequestNextLevel);
        }

        private void OnDisable()
        {
            if (replayButton != null) replayButton.onClick.RemoveListener(RequestReplay);
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(RequestNextLevel);
        }

        private void RequestReplay() => ReplayRequested?.Invoke();
        private void RequestNextLevel() => NextLevelRequested?.Invoke();

        private void OnRectTransformDimensionsChange() => UpdatePanelWidth();

        private void UpdatePanelWidth()
        {
            if (panel == null || resultRoot == null) return;
            var available = ((RectTransform)resultRoot.transform).rect.width - horizontalMargin * 2f;
            var width = Mathf.Clamp(available, 1f, maxPanelWidth);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (panelShadow != null) panelShadow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        public void ShowWin(bool showNextLevel = true)
        {
            Show("THẮNG RỒI!", "Bạn đã đưa hết xe ra khỏi bãi.", winColor, showNextLevel);
        }

        public void ShowAllLevelsCompleted()
        {
            Show("HOÀN THÀNH!", "Bạn đã hoàn thành tất cả màn chơi.", winColor);
        }

        public void ShowNextLevelError()
        {
            Show("THẮNG RỒI!", "Không thể tải màn tiếp theo. Thử lại nhé.", winColor, true);
        }

        public void ShowLoss()
        {
            Show("KHAY ĐÃ ĐẦY", "Dùng booster bên dưới để cứu khay, hoặc chơi lại.", loseColor);
        }

        private void Show(string heading, string description, Color accent, bool showNextLevel = false)
        {
            title.text = heading;
            title.color = accent;
            message.text = description;
            if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(showNextLevel);
            resultRoot.SetActive(true);
            UpdatePanelWidth();
            var selected = showNextLevel && nextLevelButton != null ? nextLevelButton : replayButton;
            if (EventSystem.current != null && selected != null)
                EventSystem.current.SetSelectedGameObject(selected.gameObject);
        }

        public void Hide()
        {
            if (EventSystem.current != null && resultRoot != null
                && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(resultRoot.transform))
                EventSystem.current.SetSelectedGameObject(null);
            if (resultRoot != null) resultRoot.SetActive(false);
        }
    }
}

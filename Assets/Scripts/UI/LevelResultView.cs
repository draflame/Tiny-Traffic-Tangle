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
        [SerializeField] private RectTransform panel;
        [SerializeField] private RectTransform panelShadow;
        [SerializeField, Min(1f)] private float maxPanelWidth = 880f;
        [SerializeField, Min(0f)] private float horizontalMargin = 48f;
        [SerializeField] private Color winColor = new Color(0.45f, 0.95f, 0.65f);
        [SerializeField] private Color loseColor = new Color(1f, 0.64f, 0.5f);

        public bool IsVisible => resultRoot != null && resultRoot.activeSelf;
        public event Action ReplayRequested;

        private void OnEnable()
        {
            if (replayButton != null) replayButton.onClick.AddListener(RequestReplay);
        }

        private void OnDisable()
        {
            if (replayButton != null) replayButton.onClick.RemoveListener(RequestReplay);
        }

        private void RequestReplay() => ReplayRequested?.Invoke();

        private void OnRectTransformDimensionsChange() => UpdatePanelWidth();

        private void UpdatePanelWidth()
        {
            if (panel == null || resultRoot == null) return;
            var available = ((RectTransform)resultRoot.transform).rect.width - horizontalMargin * 2f;
            var width = Mathf.Clamp(available, 1f, maxPanelWidth);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (panelShadow != null) panelShadow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        public void ShowWin()
        {
            Show("THẮNG RỒI!", "Bạn đã đưa hết xe ra khỏi bãi.", winColor);
        }

        public void ShowLoss()
        {
            Show("KHAY ĐÃ ĐẦY", "Thử một thứ tự chọn xe khác nhé.", loseColor);
        }

        private void Show(string heading, string description, Color accent)
        {
            title.text = heading;
            title.color = accent;
            message.text = description;
            resultRoot.SetActive(true);
            UpdatePanelWidth();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(replayButton.gameObject);
        }

        public void Hide()
        {
            if (resultRoot != null) resultRoot.SetActive(false);
        }
    }
}

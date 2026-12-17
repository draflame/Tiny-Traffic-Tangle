using System;
using TMPro;
using TTT.Data.Boosters;
using TTT.UI.Animation;
using UnityEngine;

namespace TTT.UI.Boosters
{
    [DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class BoosterButtonView : MonoBehaviour
    {
        [SerializeField] private BoosterType type;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private UIPunchTween quantityFeedback;
        private int? displayedQuantity;

        public BoosterType Type => type;
        public UnityEngine.UI.Button Button => button;
        public TMP_Text QuantityText => quantityText;
        public event Action<BoosterType> Clicked;

        private void Awake() { if (button == null) button = GetComponent<UnityEngine.UI.Button>(); }
        private void OnEnable()
        {
            if (button == null) button = GetComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(RequestUse);
        }
        private void OnDisable()
        {
            button.onClick.RemoveListener(RequestUse);
            displayedQuantity = null;
        }
        private void RequestUse()
        {
            if (isActiveAndEnabled && button.IsInteractable()) Clicked?.Invoke(type);
        }
        public void Render(int quantity, bool canUse)
        {
            quantity = Mathf.Max(0, quantity);
            if (quantityText != null) quantityText.SetText("{0}", quantity);
            if (displayedQuantity.HasValue && displayedQuantity.Value != quantity) quantityFeedback?.Play();
            displayedQuantity = quantity;
            button.interactable = canUse;
        }
    }
}

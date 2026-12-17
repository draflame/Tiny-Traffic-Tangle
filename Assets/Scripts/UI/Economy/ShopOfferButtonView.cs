using System;
using TMPro;
using UnityEngine;
namespace TTT.UI.Economy
{
    public sealed class ShopOfferButtonView : MonoBehaviour
    {
        [SerializeField] private string offerId;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private TMP_Text label;
        public string OfferId => offerId;
        public event Action<string> Requested;
        private void OnEnable() { if (button != null) button.onClick.AddListener(Request); }
        private void OnDisable() { if (button != null) button.onClick.RemoveListener(Request); }
        private void Request() { if (button != null && button.IsInteractable()) Requested?.Invoke(offerId); }
        public void Render(string text, bool enabled) { label.text = text; button.interactable = enabled; }
    }
}

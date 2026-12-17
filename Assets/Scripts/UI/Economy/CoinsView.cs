using TMPro;
using TTT.Gameplay.Economy;
using TTT.UI.Animation;
using UnityEngine;
namespace TTT.UI.Economy
{
    [DisallowMultipleComponent]
    public sealed class CoinsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private UIPunchTween feedback;
        private EconomyTransactionService transactions;
        private int? displayed;
        private void OnEnable()
        {
            transactions = EconomyHost.Instance?.Transactions;
            if (transactions != null) transactions.Changed += Refresh;
            Refresh();
        }
        private void OnDisable() { if (transactions != null) transactions.Changed -= Refresh; displayed = null; }
        private void Refresh()
        {
            if (transactions == null || amountText == null) return;
            amountText.text = transactions.Coins.ToString();
            if (displayed.HasValue && displayed.Value != transactions.Coins) feedback?.Play();
            displayed = transactions.Coins;
        }
    }
}

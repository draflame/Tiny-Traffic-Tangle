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
        private int pendingReward, totalReward;
        public int DisplayedCoins => displayed ?? 0;
        public bool IsPresentingReward => pendingReward > 0;
        public void BeginRewardPresentation(int amount)
        {
            FinishRewardPresentation();
            totalReward = pendingReward = Mathf.Max(0, amount);
        }
        public void SetRewardDelivered(int amount)
        { pendingReward = Mathf.Max(0, totalReward - Mathf.Clamp(amount, 0, totalReward)); Refresh(); }
        public void FinishRewardPresentation() { pendingReward = totalReward = 0; Refresh(); }
        private void OnEnable()
        {
            transactions = EconomyHost.Instance?.Transactions;
            if (transactions != null) transactions.Changed += Refresh;
            Refresh();
        }
        private void OnDisable() { if (transactions != null) transactions.Changed -= Refresh; pendingReward = totalReward = 0; displayed = null; }
        private void Refresh()
        {
            if (transactions == null || amountText == null) return;
            var value = Mathf.Max(0, transactions.Coins - pendingReward);
            amountText.text = value.ToString();
            if (displayed.HasValue && displayed.Value != value) feedback?.Play();
            displayed = value;
        }
    }
}

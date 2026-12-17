using System;
using System.Collections;
using System.Collections.Generic;
using TTT.Data.Boosters;
using TTT.Presentation.Boosters;
using UnityEngine;

namespace TTT.Gameplay.Boosters
{
    [DisallowMultipleComponent]
    public sealed class BoosterController : MonoBehaviour
    {
        [Header("Config"), SerializeField] private BoosterRulesConfig rules;
        [SerializeField] private BoosterCatalog catalog;
        [SerializeField] private BoosterInventoryHost inventoryHost;
        [Header("Dependencies"), SerializeField] private BoardInteractionController board;
        [SerializeField] private CarReturnAnimator returnAnimator;
        [SerializeField] private ShuffleAnimator shuffleAnimator;
        [SerializeField] private MagnetAnimator magnetAnimator;
        private Dictionary<BoosterType, IBoosterAction> actions;
        private Dictionary<BoosterType, IBoosterAnimation> animations;
        private GameSession operation;
        public event Action Changed;
        public event Action<BoosterType> BoosterUsed;
        public string Message { get; private set; } = "";
        public BoosterInventory Inventory => (BoosterInventoryHost.Instance != null ? BoosterInventoryHost.Instance : inventoryHost)?.Inventory;
        public BoardInteractionState Phase => board != null ? board.RunState : BoardInteractionState.Ready;
        public string GetTitle(BoosterType type) => catalog != null && catalog.Find(type) != null ? catalog.Find(type).DisplayName : type.ToString();
        private void OnEnable()
        {
            if (board == null) return;
            actions = new Dictionary<BoosterType, IBoosterAction> {
                { BoosterType.Undo, new UndoBooster() }, { BoosterType.SuperUndo, new SuperUndoBooster() },
                { BoosterType.Shuffle, new ShuffleBooster() }, { BoosterType.Magnet, new MagnetBooster() } };
            animations = new Dictionary<BoosterType, IBoosterAnimation> {
                { BoosterType.Undo, returnAnimator }, { BoosterType.SuperUndo, returnAnimator },
                { BoosterType.Shuffle, shuffleAnimator }, { BoosterType.Magnet, magnetAnimator } };
            board.StateChanged += Notify;
            board.SessionReset += ResetOperation;
        }
        private void OnDisable()
        {
            if (board != null) { board.StateChanged -= Notify; board.SessionReset -= ResetOperation; }
            var source = operation; ResetOperation();
            if (source != null && board != null && board.isActiveAndEnabled && board.Session == source)
            { board.RebuildViewsFromSession(); board.CompleteBooster(source); }
        }
        private void Notify() => Changed?.Invoke();
        private void ResetOperation()
        {
            StopAllCoroutines();
            if (animations != null) foreach (var animation in animations.Values) animation?.Cancel();
            operation = null; Message = "";
        }
        public bool CanUse(BoosterType type, out string reason)
        {
            reason = null;
            if (!isActiveAndEnabled || board == null || board.Session == null || rules == null || Inventory == null
                || actions == null || !actions.ContainsKey(type) || animations[type] == null) reason = "Booster chưa sẵn sàng.";
            else if (board.ActionsBlocked || board.RunState == BoardInteractionState.Resolving || board.RunState == BoardInteractionState.Won) reason = "Không dùng được lúc này.";
            else if (Inventory.GetCount(type) <= 0) reason = "Bạn đã hết booster này.";
            else return actions[type].CanUse(board.Session, out reason);
            return false;
        }
        public bool TryUse(BoosterType type)
        {
            if (!CanUse(type, out var reason)) { Message = reason; Notify(); return false; }
            BoosterActionPlan plan;
            try
            {
                if (!actions[type].TryPlan(board.Session, rules, out plan, out reason))
                { Message = reason; Notify(); return false; }
            }
            catch (Exception error) { Debug.LogWarning(error.Message, this); Message = "Không thể lập phương án booster."; Notify(); return false; }
            if (!board.TryAuthorizePlayerAction() || !board.TryBeginBooster(plan.Source, plan.Revision)) return false;
            try
            {
                if (!Inventory.TrySpend(type)) { board.CompleteBooster(plan.Source); return false; }
            }
            catch (Exception error)
            {
                board.CompleteBooster(plan.Source);
                Message = "Không thể lưu số lượng booster. Thử lại nhé.";
                Debug.LogWarning(error.Message, this); Notify(); return false;
            }
            if (board.Session != plan.Source || !plan.Source.Commit(plan))
            { Inventory.Grant(type, 1); board.CompleteBooster(plan.Source); return false; }
            Message = ""; operation = plan.Source; Notify();
            BoosterUsed?.Invoke(type);
            StartCoroutine(RoutineGuard.Run(Execute(plan), error => Recover(plan.Source, error)));
            return true;
        }
        private IEnumerator Execute(BoosterActionPlan plan)
        {
            yield return animations[plan.Type].Play(plan, board);
            if (board.Session != plan.Source) yield break;
            operation = null; Message = ""; board.CompleteBooster(plan.Source); Notify();
        }
        private void Recover(GameSession source, Exception error)
        {
            Debug.LogWarning("Booster view recovered: " + error.Message, this);
            foreach (var animation in animations.Values) animation?.Cancel();
            operation = null;
            if (board.Session == source) { board.RebuildViewsFromSession(); board.CompleteBooster(source); }
            Message = "Đã đồng bộ lại hình ảnh màn chơi."; Notify();
        }
    }
}

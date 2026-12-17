using System;
using System.Collections.Generic;
using TMPro;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using UnityEngine;
using UnityEngine.Events;

namespace TTT.UI.Boosters
{
    [DisallowMultipleComponent]
    public sealed class BoosterBarView : MonoBehaviour
    {
        [SerializeField] private BoosterController controller;
        [SerializeField] private BoosterButtonBinding[] buttons = Array.Empty<BoosterButtonBinding>();
        [SerializeField] private TMP_Text status;
        [SerializeField] private CanvasGroup group;
        private BoosterInventory inventory;
        private readonly List<UnityAction> listeners = new List<UnityAction>();
        private void OnEnable()
        {
            if (controller == null) return;
            controller.Changed += Refresh;
            inventory = controller.Inventory;
            if (inventory != null) inventory.Changed += Refresh;
            foreach (var binding in buttons)
            {
                UnityAction action = () => controller.TryUse(binding.Type);
                listeners.Add(action); binding.Button.onClick.AddListener(action);
            }
            Refresh();
        }
        private void Start() => Refresh();
        private void OnDisable()
        {
            if (controller != null) controller.Changed -= Refresh;
            if (inventory != null) inventory.Changed -= Refresh;
            for (var i = 0; i < listeners.Count; i++) buttons[i].Button.onClick.RemoveListener(listeners[i]);
            listeners.Clear(); inventory = null;
        }
        private void OnRectTransformDimensionsChange()
        {
            var canvas = GetComponentInParent<Canvas>();
            var rect = transform as RectTransform;
            if (canvas == null || rect == null) return;
            var position = rect.anchoredPosition;
            var bottom = Screen.safeArea.yMin / Mathf.Max(0.01f, canvas.scaleFactor) + 24f;
            if (Mathf.Abs(position.y - bottom) > 0.1f) rect.anchoredPosition = new Vector2(position.x, bottom);
        }
        public void Refresh()
        {
            if (controller == null) return;
            var visible = controller.Phase != BoardInteractionState.Won;
            if (group != null) { group.alpha = visible ? 1f : 0f; group.blocksRaycasts = visible; group.interactable = visible; }
            foreach (var binding in buttons)
            {
                binding.Label.text = controller.GetTitle(binding.Type) + "\n" + (controller.Inventory?.GetCount(binding.Type) ?? 0);
                binding.Button.interactable = visible && controller.CanUse(binding.Type, out _);
            }
            if (status != null) status.text = controller.Message;
        }
    }
}

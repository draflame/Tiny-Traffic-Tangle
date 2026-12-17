using TTT.Gameplay;
using TTT.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TTT.Input
{
    [DisallowMultipleComponent]
    public sealed class CarPointerInput : MonoBehaviour
    {
        [Tooltip("Optional. Uses the MainCamera-tagged camera when empty.")]
        [SerializeField] private Camera inputCamera;
        [SerializeField] private BoardInteractionController controller;
        [SerializeField] private LayerMask carLayers = ~0;

        private void Update()
        {
            foreach (var device in InputSystem.devices)
            {
                if (!(device is Touchscreen touchscreen)) continue;
                var touch = touchscreen.primaryTouch;
                if (!touch.press.wasPressedThisFrame) continue;
                if (!IsOverUI(touch.touchId.ReadValue())) SelectAtScreenPosition(touch.position.ReadValue());
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !IsOverUI(-1))
                SelectAtScreenPosition(mouse.position.ReadValue());
        }

        private static bool IsOverUI(int pointerId)
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId);
        }

        public void SelectAtScreenPosition(Vector2 screenPosition)
        {
            var camera = inputCamera != null ? inputCamera : Camera.main;
            if (camera == null || controller == null) return;
            var ray = camera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out var hit, Mathf.Infinity, carLayers, QueryTriggerInteraction.Ignore))
            {
                var car = hit.collider.GetComponentInParent<CarView>();
                if (car != null)
                {
                    controller.SelectCar(car);
                    return;
                }
            }
            controller.ClearSelection();
        }
    }
}

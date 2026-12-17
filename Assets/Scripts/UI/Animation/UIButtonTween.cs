using DG.Tweening;
using TTT.Data.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TTT.UI.Animation
{
    [DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UIButtonTween : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [SerializeField] private Transform visualTarget;
        [SerializeField] private UIButtonTweenConfig config;
        private UnityEngine.UI.Button button;
        private Tween tween;
        private Vector3 restingScale;
        private bool hovered, pressed, selected;

        private void Awake()
        {
            button = GetComponent<UnityEngine.UI.Button>();
            if (visualTarget == null) visualTarget = transform;
            restingScale = visualTarget.localScale;
        }
        private bool CanInteract => button != null && button.IsActive() && button.IsInteractable();
        private void LateUpdate()
        {
            if ((hovered || pressed || selected) && !CanInteract) ResetFeedback();
        }
        public void OnPointerEnter(PointerEventData data) { hovered = true; Refresh(); }
        public void OnPointerExit(PointerEventData data) { hovered = false; pressed = false; Refresh(); }
        public void OnPointerDown(PointerEventData data)
        { if (data.button == PointerEventData.InputButton.Left && CanInteract) { pressed = true; Refresh(); } }
        public void OnPointerUp(PointerEventData data)
        { if (data.button == PointerEventData.InputButton.Left) { pressed = false; Refresh(); } }
        public void OnSelect(BaseEventData data) { selected = !(data is PointerEventData); Refresh(); }
        public void OnDeselect(BaseEventData data) { selected = false; pressed = false; Refresh(); }
        public void OnSubmit(BaseEventData data)
        {
            if (!CanInteract || config == null) return;
            tween?.Kill();
            tween = DOTween.Sequence().Append(visualTarget.DOScale(restingScale * config.PressedScale, config.PressDuration))
                .Append(visualTarget.DOScale(restingScale, config.ReleaseDuration).SetEase(config.ReleaseEase))
                .SetUpdate(true).SetTarget(this);
        }
        private void Refresh()
        {
            if (visualTarget == null || config == null || !isActiveAndEnabled) return;
            var down = CanInteract && pressed;
            var scale = down ? config.PressedScale : CanInteract && (hovered || selected) ? config.HoverScale : 1f;
            tween?.Kill();
            tween = visualTarget.DOScale(restingScale * scale, down ? config.PressDuration : config.ReleaseDuration)
                .SetEase(down ? Ease.OutQuad : config.ReleaseEase).SetUpdate(true).SetTarget(this);
        }
        public void ResetFeedback()
        {
            tween?.Kill(); tween = null;
            hovered = pressed = selected = false;
            if (visualTarget != null) visualTarget.localScale = restingScale;
        }
        private void OnDisable() => ResetFeedback();
        private void OnDestroy() => ResetFeedback();
    }
}

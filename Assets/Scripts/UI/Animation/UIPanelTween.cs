using System;
using DG.Tweening;
using TTT.Data.UI;
using UnityEngine;
namespace TTT.UI.Animation
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class UIPanelTween : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private UIPanelTweenConfig config;
        [SerializeField] private CanvasGroup[] companionGroups = Array.Empty<CanvasGroup>();
        [SerializeField] private RectTransform[] companionPanels = Array.Empty<RectTransform>();
        private Sequence sequence;
        private CanvasGroup group;
        private Vector3 restingScale;
        private Vector3[] companionScales;
        private bool initialized;
        private int version;
        private Action closed;
        public UIPanelState State { get; private set; } = UIPanelState.Hidden;
        public bool IsOpen => State == UIPanelState.Opening || State == UIPanelState.Shown;
        public bool IsTransitioning => State == UIPanelState.Opening || State == UIPanelState.Closing;
        public event Action Hidden;
        private void Awake() => Initialize();
        private void Initialize()
        {
            if (initialized) return;
            group = GetComponent<CanvasGroup>();
            if (panel == null) panel = transform as RectTransform;
            restingScale = panel.localScale;
            companionScales = new Vector3[companionPanels.Length];
            for (var i = 0; i < companionPanels.Length; i++) if (companionPanels[i] != null) companionScales[i] = companionPanels[i].localScale;
            initialized = true;
        }
        public void Open()
        {
            if (IsOpen && gameObject.activeSelf) return;
            Initialize();
            var fresh = State == UIPanelState.Hidden || !gameObject.activeSelf;
            CancelTween(); closed = null;
            State = UIPanelState.Opening;
            if (fresh) { Alpha(0); Scale(config != null ? config.InitialScale : .88f); }
            Interaction(false, true); gameObject.SetActive(true);
            var generation = version;
            var startScale = panel.localScale; var startAlpha = group.alpha;
            sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            sequence.Append(DOVirtual.Float(startAlpha, 1, config != null ? config.OpenDuration : .24f, Alpha).SetEase(Ease.OutQuad));
            sequence.Join(DOVirtual.Float(0, 1, config != null ? config.OpenDuration : .24f,
                t => ScaleVector(Vector3.LerpUnclamped(startScale, restingScale, t))).SetEase(config != null ? config.OpenEase : Ease.OutBack));
            sequence.OnComplete(() => {
                if (generation != version) return;
                sequence = null; State = UIPanelState.Shown; Alpha(1); Scale(1); Interaction(true, true);
            });
        }
        public void Close(Action completed = null)
        {
            Initialize();
            if (!gameObject.activeSelf || State == UIPanelState.Hidden) { HideInstant(); completed?.Invoke(); return; }
            if (State == UIPanelState.Closing) { closed += completed; return; }
            CancelTween(); closed = completed; State = UIPanelState.Closing; Interaction(false, true);
            var generation = version; var startScale = panel.localScale;
            sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this)
                .Append(DOVirtual.Float(group.alpha, 0, config != null ? config.CloseDuration : .15f, Alpha).SetEase(Ease.InQuad))
                .Join(DOVirtual.Float(0, 1, config != null ? config.CloseDuration : .15f,
                    t => ScaleVector(Vector3.LerpUnclamped(startScale, restingScale * (config != null ? config.CloseScale : .94f), t)))
                    .SetEase(config != null ? config.CloseEase : Ease.InQuad))
                .OnComplete(() => {
                    if (generation != version) return;
                    var callback = closed; closed = null; sequence = null;
                    HideInstant(); callback?.Invoke();
                });
        }
        public void HideInstant()
        {
            Initialize(); var notify = State != UIPanelState.Hidden;
            CancelTween(); closed = null; State = UIPanelState.Hidden;
            Scale(1); Alpha(0); Interaction(false, false);
            gameObject.SetActive(false);
            if (notify) Hidden?.Invoke();
        }
        private void CancelTween() { version++; sequence?.Kill(false); sequence = null; }
        private void Alpha(float value)
        {
            group.alpha = value;
            foreach (var companion in companionGroups) if (companion != null) companion.alpha = value;
        }
        private void Interaction(bool interactable, bool blocks)
        {
            group.interactable = interactable; group.blocksRaycasts = blocks;
            foreach (var companion in companionGroups) if (companion != null) { companion.interactable = interactable; companion.blocksRaycasts = blocks; }
        }
        private void Scale(float ratio) => ScaleVector(restingScale * ratio);
        private void ScaleVector(Vector3 value)
        {
            panel.localScale = value;
            var ratio = Mathf.Abs(restingScale.x) > .0001f ? value.x / restingScale.x : 1;
            for (var i = 0; i < companionPanels.Length; i++) if (companionPanels[i] != null) companionPanels[i].localScale = companionScales[i] * ratio;
        }
        private void OnDisable()
        {
            if (!initialized) return;
            var notify = State != UIPanelState.Hidden;
            CancelTween(); closed = null; State = UIPanelState.Hidden;
            Scale(1); Alpha(0); Interaction(false, false);
            if (notify) Hidden?.Invoke();
        }
        private void OnDestroy() => CancelTween();
    }
}

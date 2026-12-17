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
        private Sequence sequence;
        private CanvasGroup group;
        private Vector3 restingScale;
        public bool IsOpen { get; private set; }
        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (panel == null) panel = transform as RectTransform;
            restingScale = panel.localScale;
        }
        public void Open()
        {
            if (IsOpen && gameObject.activeSelf) return;
            if (group == null) Awake();
            sequence?.Kill(); gameObject.SetActive(true); IsOpen = true;
            group.blocksRaycasts = true; group.interactable = true; group.alpha = 0;
            panel.localScale = restingScale * (config != null ? config.InitialScale : .88f);
            sequence = DOTween.Sequence().SetUpdate(true)
                .Append(group.DOFade(1, config != null ? config.OpenDuration : .24f))
                .Join(panel.DOScale(restingScale, config != null ? config.OpenDuration : .24f).SetEase(config != null ? config.OpenEase : Ease.OutBack));
        }
        public void Close(Action completed = null)
        {
            if (!gameObject.activeSelf) { completed?.Invoke(); return; }
            sequence?.Kill(); IsOpen = false; group.interactable = false;
            sequence = DOTween.Sequence().SetUpdate(true)
                .Append(group.DOFade(0, config != null ? config.CloseDuration : .15f))
                .Join(panel.DOScale(restingScale * .95f, config != null ? config.CloseDuration : .15f))
                .OnComplete(() => { gameObject.SetActive(false); completed?.Invoke(); });
        }
        private void OnDisable()
        {
            sequence?.Kill(); sequence = null; IsOpen = false;
            if (panel != null && restingScale != Vector3.zero) panel.localScale = restingScale;
        }
    }
}

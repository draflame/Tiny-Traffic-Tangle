using System;
using DG.Tweening;
using TTT.Data.UI;
using TTT.Pooling;
using UnityEngine;

namespace TTT.UI.Economy
{
    /// <summary>Pure presentation: the reward has already been saved before any coin is flown.</summary>
    [DisallowMultipleComponent]
    public sealed class CoinFlightView : MonoBehaviour
    {
        [SerializeField] private CoinFlightConfig config;
        [SerializeField] private RectTransform flightRoot;
        [SerializeField] private RectTransform source;
        [SerializeField] private RectTransform destination;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private PoolService poolService;
        [SerializeField] private GameObject coinPrefab;
        private PoolScope scope;
        private int playbackVersion;
        private Sequence sequence;
        public bool IsPlaying => sequence != null && sequence.IsActive();
        public int ActiveCoinCount => scope?.ActiveCount ?? 0;
        public event Action Interrupted;
        public event Action CoinArrived;

        public bool Play(int amount, Action<int> delivered, Action completed)
        {
            Stop();
            if (!isActiveAndEnabled || amount <= 0 || config == null || flightRoot == null || source == null || destination == null || coinSprite == null
                || poolService == null || coinPrefab == null || !poolService.IsRegistered(coinPrefab)) return false;
            scope ??= new PoolScope(poolService);
            var version = playbackVersion;
            var count = Mathf.Min(config.CoinCount, amount); var arrived = 0;
            sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this).Pause();
            try
            {
                for (var i = 0; i < count; i++)
                {
                    var lease = scope.Rent(coinPrefab, flightRoot);
                    var go = lease.GameObject;
                    go.layer = flightRoot.gameObject.layer;
                    var rect = (RectTransform)go.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
                    rect.sizeDelta = Vector2.one * config.CoinSize; rect.localScale = Vector3.zero;
                    var icon = go.GetComponent<UnityEngine.UI.Image>(); icon.sprite = coinSprite; icon.preserveAspect = true; icon.raycastTarget = false;
                    lease.Activate();
                    // Golden-angle layout provides an even burst without affecting gameplay random state.
                    var angle = i * 2.399963f; var spread = config.ScatterRadius * Mathf.Sqrt((i + .5f) / count);
                    var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
                    var start = Vector2.zero; var burst = Vector2.zero;
                    var delay = config.StartDelay + i * config.Stagger;
                    var coin = DOTween.Sequence();
                    coin.AppendCallback(() => { if (!IsCurrent(version, lease) || source == null) return; start = ToLocal(source); burst = start + offset; rect.anchoredPosition = start; });
                    coin.Append(DOVirtual.Float(0, 1, config.BurstDuration, t => { if (IsCurrent(version, lease)) rect.localScale = Vector3.one * t; }).SetEase(Ease.OutBack));
                    coin.Join(DOVirtual.Float(0, 1, config.BurstDuration, t => { if (IsCurrent(version, lease)) rect.anchoredPosition = Vector2.LerpUnclamped(start, burst, t); }).SetEase(Ease.OutQuad));
                    coin.Append(DOTween.To(() => 0f, t => {
                        if (!IsCurrent(version, lease) || destination == null) return;
                        var end = ToLocal(destination);
                        var control = (burst + end) * .5f + new Vector2(config.ArcHeight, 0);
                        rect.anchoredPosition = (1 - t) * (1 - t) * burst + 2 * (1 - t) * t * control + t * t * end;
                        rect.localScale = Vector3.one * Mathf.Lerp(1, config.ArrivalScale, t);
                    }, 1f, config.FlightDuration).SetEase(config.FlightEase));
                    coin.AppendCallback(() => {
                        if (!IsCurrent(version, lease)) return;
                        arrived++; scope.Return(lease);
                        delivered?.Invoke((int)((long)amount * arrived / count));
                        CoinArrived?.Invoke();
                    });
                    sequence.Insert(delay, coin);
                }
                sequence.OnComplete(() => { if (version != playbackVersion) return; sequence = null; scope.Clear(); completed?.Invoke(); });
                sequence.Play(); return true;
            }
            catch (Exception error) { Stop(); Debug.LogWarning("Coin flight could not start: " + error.Message, this); return false; }
        }
        private Vector2 ToLocal(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var screen = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var rootCanvas = flightRoot.GetComponentInParent<Canvas>();
            var rootCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(flightRoot, screen, rootCamera, out var point);
            return point;
        }
        private bool IsCurrent(int version, PoolLease lease) => version == playbackVersion && lease.IsValid;
        public void Stop() { playbackVersion++; sequence?.Kill(); sequence = null; scope?.Clear(); }
        private void OnDisable() { Stop(); Interrupted?.Invoke(); }
        private void OnDestroy() { Stop(); scope?.Dispose(); }
    }
}

using System;
using System.Collections.Generic;
using DG.Tweening;
using TTT.Data.UI;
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
        private readonly List<GameObject> coins = new List<GameObject>();
        private Sequence sequence;
        public bool IsPlaying => sequence != null && sequence.IsActive();
        public int ActiveCoinCount => coins.Count;
        public event Action Interrupted;

        public bool Play(int amount, Action<int> delivered, Action completed)
        {
            Stop();
            if (!isActiveAndEnabled || amount <= 0 || config == null || flightRoot == null || source == null || destination == null || coinSprite == null) return false;
            var count = Mathf.Min(config.CoinCount, amount); var arrived = 0;
            sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this).Pause();
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("FlyingCoin", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                go.layer = flightRoot.gameObject.layer;
                var rect = (RectTransform)go.transform; rect.SetParent(flightRoot, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
                rect.sizeDelta = Vector2.one * config.CoinSize; rect.localScale = Vector3.zero;
                var icon = go.GetComponent<UnityEngine.UI.Image>(); icon.sprite = coinSprite; icon.preserveAspect = true; icon.raycastTarget = false;
                coins.Add(go);
                // Golden-angle layout provides an even burst without affecting gameplay random state.
                var angle = i * 2.399963f; var spread = config.ScatterRadius * Mathf.Sqrt((i + .5f) / count);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
                var start = Vector2.zero; var burst = Vector2.zero;
                var delay = config.StartDelay + i * config.Stagger;
                var coin = DOTween.Sequence();
                coin.AppendCallback(() => { start = ToLocal(source); burst = start + offset; rect.anchoredPosition = start; });
                coin.Append(rect.DOScale(1, config.BurstDuration).SetEase(Ease.OutBack));
                coin.Join(DOVirtual.Float(0, 1, config.BurstDuration, t => rect.anchoredPosition = Vector2.LerpUnclamped(start, burst, t)).SetEase(Ease.OutQuad));
                coin.Append(DOTween.To(() => 0f, t => {
                    if (rect == null || destination == null) return;
                    var end = ToLocal(destination);
                    var control = (burst + end) * .5f + new Vector2(config.ArcHeight, 0);
                    rect.anchoredPosition = (1 - t) * (1 - t) * burst + 2 * (1 - t) * t * control + t * t * end;
                    rect.localScale = Vector3.one * Mathf.Lerp(1, config.ArrivalScale, t);
                }, 1f, config.FlightDuration).SetEase(config.FlightEase));
                coin.AppendCallback(() => {
                    arrived++; if (go != null) go.SetActive(false);
                    delivered?.Invoke((int)((long)amount * arrived / count));
                });
                sequence.Insert(delay, coin);
            }
            sequence.OnComplete(() => { sequence = null; ClearCoins(); completed?.Invoke(); });
            sequence.Play(); return true;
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
        public void Stop() { sequence?.Kill(); sequence = null; ClearCoins(); }
        private void ClearCoins() { foreach (var coin in coins) if (coin != null) { coin.SetActive(false); Destroy(coin); } coins.Clear(); }
        private void OnDisable() { Stop(); Interrupted?.Invoke(); }
        private void OnDestroy() => Stop();
    }
}

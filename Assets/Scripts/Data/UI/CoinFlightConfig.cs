using DG.Tweening;
using UnityEngine;

namespace TTT.Data.UI
{
    [CreateAssetMenu(fileName = "CoinFlightConfig", menuName = "TTT/UI/Coin Flight Config")]
    public sealed class CoinFlightConfig : ScriptableObject
    {
        [SerializeField, Range(1, 30)] private int coinCount = 12;
        [SerializeField, Min(0)] private float startDelay = .35f;
        [SerializeField, Min(.01f)] private float burstDuration = .2f;
        [SerializeField, Min(.01f)] private float flightDuration = .65f;
        [SerializeField, Min(0)] private float stagger = .045f;
        [SerializeField, Min(0)] private float scatterRadius = 95;
        [SerializeField, Min(0)] private float arcHeight = 130;
        [SerializeField, Min(1)] private float coinSize = 62;
        [SerializeField, Range(.1f, 2)] private float arrivalScale = .4f;
        [SerializeField] private Ease flightEase = Ease.InQuad;
        public int CoinCount => Mathf.Clamp(coinCount, 1, 30);
        public float StartDelay => Mathf.Max(0, startDelay);
        public float BurstDuration => Mathf.Max(.01f, burstDuration);
        public float FlightDuration => Mathf.Max(.01f, flightDuration);
        public float Stagger => Mathf.Max(0, stagger);
        public float ScatterRadius => Mathf.Max(0, scatterRadius);
        public float ArcHeight => arcHeight;
        public float CoinSize => Mathf.Max(1, coinSize);
        public float ArrivalScale => arrivalScale;
        public Ease FlightEase => flightEase;
    }
}

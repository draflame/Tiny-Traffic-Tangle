using DG.Tweening;
using UnityEngine;
namespace TTT.Data.UI
{
    [CreateAssetMenu(fileName = "UIPanelTweenConfig", menuName = "TTT/UI/Panel Tween Config")]
    public sealed class UIPanelTweenConfig : ScriptableObject
    {
        [SerializeField, Min(.01f)] private float openDuration = .24f, closeDuration = .15f;
        [SerializeField, Range(.5f, 1f)] private float initialScale = .88f;
        [SerializeField] private Ease openEase = Ease.OutBack;
        [SerializeField, Range(.5f, 1f)] private float closeScale = .94f;
        [SerializeField] private Ease closeEase = Ease.InQuad;
        public float OpenDuration => openDuration;
        public float CloseDuration => closeDuration;
        public float InitialScale => initialScale;
        public Ease OpenEase => openEase;
        public float CloseScale => closeScale;
        public Ease CloseEase => closeEase;
    }
}

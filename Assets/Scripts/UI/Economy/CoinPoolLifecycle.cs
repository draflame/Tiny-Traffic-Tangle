using DG.Tweening;
using TTT.Pooling;
using UnityEngine;

namespace TTT.UI.Economy
{
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform), typeof(UnityEngine.UI.Image))]
    public sealed class CoinPoolLifecycle : MonoBehaviour, IPoolable
    {
        private RectTransform rect;
        private UnityEngine.UI.Image icon;
        public void OnPoolRent() => ResetVisual();
        public void OnPoolReturn() => ResetVisual();
        private void ResetVisual()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (icon == null) icon = GetComponent<UnityEngine.UI.Image>();
            rect.DOKill(false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition3D = Vector3.zero; rect.localRotation = Quaternion.identity; rect.localScale = Vector3.one;
            icon.color = Color.white; icon.enabled = true; icon.raycastTarget = false; icon.preserveAspect = true;
        }
    }
}

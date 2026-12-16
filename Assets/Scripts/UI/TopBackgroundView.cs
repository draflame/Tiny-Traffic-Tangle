using UnityEngine;

namespace TTT.UI
{
    [ExecuteAlways, DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.AspectRatioFitter))]
    public sealed class TopBackgroundView : MonoBehaviour
    {
        private UnityEngine.UI.Image image;
        private UnityEngine.UI.AspectRatioFitter fitter;

        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (image == null) image = GetComponent<UnityEngine.UI.Image>();
            if (fitter == null) fitter = GetComponent<UnityEngine.UI.AspectRatioFitter>();
            var hasSprite = image.sprite != null;
            if (image.enabled != hasSprite) image.enabled = hasSprite;
            if (image.raycastTarget) image.raycastTarget = false;
            if (fitter.aspectMode != UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent)
                fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            if (!hasSprite) return;
            var ratio = image.sprite.rect.width / Mathf.Max(1f, image.sprite.rect.height);
            if (!Mathf.Approximately(fitter.aspectRatio, ratio)) fitter.aspectRatio = ratio;
        }
    }
}

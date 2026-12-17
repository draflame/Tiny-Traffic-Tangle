using UnityEngine;

namespace TTT.UI.Layout
{
    // Keeps economy controls aligned to the result panel while retaining their own Canvas and bindings.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ResultActionsLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform target;
        [SerializeField] private RectTransform lostActions;
        [SerializeField] private RectTransform wonActions;
        private readonly Vector3[] corners = new Vector3[4];

        private void LateUpdate()
        {
            if (target == null || !target.gameObject.activeInHierarchy) return;
            target.GetWorldCorners(corners);
            var canvas = target.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var lower = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            Dock(lostActions, lower, upper);
            Dock(wonActions, lower, upper);
        }

        private static void Dock(RectTransform rect, Vector2 lower, Vector2 upper)
        {
            if (rect == null || !(rect.parent is RectTransform parent)) return;
            var canvas = parent.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lower, camera, out var localLower)
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, upper, camera, out var localUpper)) return;
            var center = new Vector2(.5f, .5f);
            if (rect.anchorMin != center) rect.anchorMin = center;
            if (rect.anchorMax != center) rect.anchorMax = center;
            if (rect.pivot != center) rect.pivot = center;
            var position = (localLower + localUpper) * .5f - parent.rect.center;
            var size = new Vector2(Mathf.Abs(localUpper.x - localLower.x), Mathf.Abs(localUpper.y - localLower.y));
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
            if (rect.sizeDelta != size) rect.sizeDelta = size;
        }
    }
}

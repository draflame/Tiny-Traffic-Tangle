using UnityEngine;
namespace TTT.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaView : MonoBehaviour
    {
        private Rect previous;
        private Vector2 screenSize;
        private void OnEnable() => Refresh();
        private void Update() => Refresh();
        private void Refresh()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var safe = Screen.safeArea;
            if (safe == previous && screenSize == new Vector2(Screen.width, Screen.height)) return;
            previous = safe; screenSize = new Vector2(Screen.width, Screen.height);
            var rect = (RectTransform)transform;
            rect.anchorMin = safe.position / screenSize;
            rect.anchorMax = (safe.position + safe.size) / screenSize;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
